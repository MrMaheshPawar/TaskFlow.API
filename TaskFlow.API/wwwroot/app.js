const API_BASE = "/api";
let currentPage = 1;
const pageSize = 5;
let totalPages = 1;
let currentTasks = [];
let taskModal;
let teamModal;
let teamUsers = [];

// Page load zalyavar check kar: user aadhi pasun logged-in aahe ka?
document.addEventListener("DOMContentLoaded", () => {
    taskModal = new bootstrap.Modal(document.getElementById("taskModal"));
    teamModal = new bootstrap.Modal(document.getElementById("teamModal"));

    document.getElementById("loginForm").addEventListener("submit", handleLogin);
    document.getElementById("registerForm").addEventListener("submit", handleRegister);
    document.getElementById("taskForm").addEventListener("submit", handleSaveTask);

    // Enter key dabun search karnyasathi
    document.getElementById("filterSearch").addEventListener("keyup", (e) => {
        if (e.key === "Enter") applyFilters();
    });

    if (getToken()) {
        showDashboard();
    } else {
        showAuth();
    }
});

// ================= HELPER FUNCTIONS =================

function getToken() {
    return localStorage.getItem("tf_token");
}

function getUser() {
    const raw = localStorage.getItem("tf_user");
    return raw ? JSON.parse(raw) : null;
}

function saveSession(data) {
    localStorage.setItem("tf_token", data.token);
    localStorage.setItem("tf_user", JSON.stringify({
        userId: data.userId,
        fullName: data.fullName,
        email: data.email,
        role: data.role
    }));
}

function logout() {
    localStorage.removeItem("tf_token");
    localStorage.removeItem("tf_user");
    currentPage = 1;
    resetFilters(false);
    showAuth();
    showAlert("Logged out successfully.", "info");
}

function showAlert(message, type = "success") {
    const container = document.getElementById("alertContainer");
    const alertDiv = document.createElement("div");
    alertDiv.className = `alert alert-${type} alert-dismissible fade show shadow-sm`;
    alertDiv.innerHTML = `
        ${escapeHtml(message)}
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    `;
    container.appendChild(alertDiv);
    setTimeout(() => alertDiv.remove(), 3500);
}

function escapeHtml(text) {
    if (!text) return "";
    return text.toString()
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;");
}

// Common API Fetch Wrapper (JWT Token automatic attach karto)
async function apiFetch(endpoint, options = {}) {
    const headers = {
        "Content-Type": "application/json",
        ...(options.headers || {})
    };

    const token = getToken();
    if (token) {
        headers["Authorization"] = `Bearer ${token}`;
    }

    const response = await fetch(`${API_BASE}${endpoint}`, {
        ...options,
        headers
    });

    if (response.status === 401 && endpoint !== "/Auth/login") {
        logout();
        throw new Error("Session expired. Please login again.");
    }

    const text = await response.text();
    const data = text ? JSON.parse(text) : {};

    if (!response.ok) {
        let errorMsg = data.message || "Something went wrong.";
        if (data.errors) {
            errorMsg = Object.values(data.errors).flat().join(" ");
        }
        throw new Error(errorMsg);
    }

    return data;
}

// ================= AUTH LOGIC =================

function switchAuthTab(tab) {
    const isLogin = tab === "login";
    document.getElementById("loginForm").classList.toggle("d-none", !isLogin);
    document.getElementById("registerForm").classList.toggle("d-none", isLogin);
    document.getElementById("tabLogin").classList.toggle("active", isLogin);
    document.getElementById("tabRegister").classList.toggle("active", !isLogin);
}

async function handleLogin(e) {
    e.preventDefault();
    try {
        const payload = {
            email: document.getElementById("loginEmail").value,
            password: document.getElementById("loginPassword").value
        };
        const data = await apiFetch("/Auth/login", {
            method: "POST",
            body: JSON.stringify(payload)
        });
        saveSession(data);
        document.getElementById("loginForm").reset();
        showDashboard();
        showAlert(`Welcome back, ${data.fullName}!`);
    } catch (err) {
        showAlert(err.message, "danger");
    }
}

async function handleRegister(e) {
    e.preventDefault();
    try {
        const payload = {
            fullName: document.getElementById("regFullName").value,
            email: document.getElementById("regEmail").value,
            password: document.getElementById("regPassword").value,
            
        };
        const data = await apiFetch("/Auth/register", {
            method: "POST",
            body: JSON.stringify(payload)
        });
        saveSession(data);
        document.getElementById("registerForm").reset();
        showDashboard();
        showAlert("Account created successfully!");
    } catch (err) {
        showAlert(err.message, "danger");
    }
}

// ================= VIEW SWITCHING =================

function showAuth() {
    document.getElementById("authSection").classList.remove("d-none");
    document.getElementById("dashboardSection").classList.add("d-none");
}

async function showDashboard() {
    const user = getUser();
    if (!user) return showAuth();

    document.getElementById("authSection").classList.add("d-none");
    document.getElementById("dashboardSection").classList.remove("d-none");

    const isAdmin = user.role === "Admin";
    document.getElementById("navUserInfo").textContent = `${user.fullName} (${user.email})`;
    document.getElementById("navRoleBadge").textContent = user.role;
    document.getElementById("navRoleBadge").className = isAdmin
        ? "badge bg-warning text-dark"
        : "badge bg-info text-dark";

    document.getElementById("dashboardSubtitle").textContent = isAdmin
        ? "Admin View — Manage all team tasks and assignments"
        : "Employee View — Update status of your assigned tasks";

    // Admin-only UI elements toggle
    document.getElementById("btnNewTask").classList.toggle("d-none", !isAdmin);
    document.getElementById("btnManageTeam").classList.toggle("d-none", !isAdmin);
    document.getElementById("filterUserCol").classList.toggle("d-none", !isAdmin);

    if (isAdmin) {
        await loadTeamUsers();
    }
    await loadTasks();
}

// ================= TEAM USERS (ADMIN DROPDOWNS) =================

async function loadTeamUsers() {
    try {
        const users = await apiFetch("/Tasks/users");
        teamUsers = users;

        const filterSelect = document.getElementById("filterUser");
        filterSelect.innerHTML = `<option value="">All Members</option>`;

        const assignSelect = document.getElementById("taskAssignedUser");
        assignSelect.innerHTML = "";

        users.forEach(u => {
            const label = `${escapeHtml(u.fullName)} (${escapeHtml(u.role)})`;
            filterSelect.innerHTML += `<option value="${u.id}">${label}</option>`;
            assignSelect.innerHTML += `<option value="${u.id}">${label}</option>`;
        });
    } catch (err) {
        showAlert(err.message, "danger");
    }
}

// ================= LOAD TASKS + STATS + PAGINATION =================

async function loadTasks() {
    const user = getUser();
    const isAdmin = user?.role === "Admin";

    const params = new URLSearchParams({
        page: currentPage,
        pageSize: pageSize
    });

    const search = document.getElementById("filterSearch").value.trim();
    const status = document.getElementById("filterStatus").value;
    const priority = document.getElementById("filterPriority").value;
    const assignedUser = document.getElementById("filterUser").value;

    if (search) params.append("search", search);
    if (status) params.append("status", status);
    if (priority) params.append("priority", priority);
    if (isAdmin && assignedUser) params.append("assignedToUserId", assignedUser);

    try {
        const data = await apiFetch(`/Tasks?${params.toString()}`);

        // Update 4 Stat Cards
        document.getElementById("statTotal").textContent = data.summary.totalTasks;
        document.getElementById("statPending").textContent = data.summary.pendingTasks;
        document.getElementById("statInProgress").textContent = data.summary.inProgressTasks;
        document.getElementById("statCompleted").textContent = data.summary.completedTasks;

        // Update Pagination
        totalPages = data.pagination.totalPages || 1;
        document.getElementById("paginationInfo").textContent =
            `Page ${data.pagination.currentPage} of ${totalPages} (${data.pagination.filteredCount} matching tasks)`;
        document.getElementById("btnPrevPage").disabled = currentPage <= 1;
        document.getElementById("btnNextPage").disabled = currentPage >= totalPages;

        // Render Table
        currentTasks = data.tasks;
        renderTasksTable(currentTasks, isAdmin);
    } catch (err) {
        showAlert(err.message, "danger");
    }
}

function renderTasksTable(tasks, isAdmin) {
    const tbody = document.getElementById("tasksTableBody");

    if (!tasks || tasks.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="6" class="text-center py-4 text-muted">No tasks found.</td>
            </tr>`;
        return;
    }

    tbody.innerHTML = tasks.map(t => {
        const dueDateFormatted = new Date(t.dueDate).toLocaleDateString("en-IN", {
            day: "2-digit",
            month: "short",
            year: "numeric"
        });

        // Employee la quick status dropdown, Admin la Edit + Delete + Status change
        const actionsHtml = isAdmin
            ? `
                <button class="btn btn-outline-primary btn-sm me-1" onclick="openEditModal(${t.id})">Edit</button>
                <button class="btn btn-outline-danger btn-sm" onclick="deleteTask(${t.id})">Delete</button>
              `
            : `
                <select class="form-select form-select-sm d-inline-block w-auto" onchange="updateTaskStatus(${t.id}, this.value)">
                    <option value="Pending" ${t.status === "Pending" ? "selected" : ""}>Pending</option>
                    <option value="InProgress" ${t.status === "InProgress" ? "selected" : ""}>InProgress</option>
                    <option value="Completed" ${t.status === "Completed" ? "selected" : ""}>Completed</option>
                </select>
              `;

        return `
            <tr>
                <td>
                    <div class="fw-semibold">${escapeHtml(t.title)}</div>
                    <small class="text-muted">${escapeHtml(t.description)}</small>
                </td>
                <td>${escapeHtml(t.assignedToName)}</td>
                <td><span class="badge badge-priority-${t.priority}">${escapeHtml(t.priority)}</span></td>
                <td><span class="badge badge-status-${t.status}">${escapeHtml(t.status)}</span></td>
                <td>${dueDateFormatted}</td>
                <td class="text-end">${actionsHtml}</td>
            </tr>
        `;
    }).join("");
}

function applyFilters() {
    currentPage = 1;
    loadTasks();
}

function resetFilters(shouldReload = true) {
    document.getElementById("filterSearch").value = "";
    document.getElementById("filterStatus").value = "";
    document.getElementById("filterPriority").value = "";
    document.getElementById("filterUser").value = "";
    currentPage = 1;
    if (shouldReload) loadTasks();
}

function changePage(delta) {
    const next = currentPage + delta;
    if (next >= 1 && next <= totalPages) {
        currentPage = next;
        loadTasks();
    }
}

// ================= TASK CRUD ACTIONS =================

function openCreateModal() {
    document.getElementById("taskForm").reset();
    document.getElementById("taskId").value = "";
    document.getElementById("taskModalTitle").textContent = "Create New Task";
    document.getElementById("taskStatusGroup").classList.add("d-none");
    document.getElementById("btnSaveTask").textContent = "Create Task";
    taskModal.show();
}

function openEditModal(taskId) {
    const task = currentTasks.find(t => t.id === taskId);
    if (!task) return;

    document.getElementById("taskId").value = task.id;
    document.getElementById("taskTitle").value = task.title;
    document.getElementById("taskDescription").value = task.description;
    document.getElementById("taskPriority").value = task.priority;
    document.getElementById("taskStatus").value = task.status;
    document.getElementById("taskDueDate").value = task.dueDate.split("T")[0];
    document.getElementById("taskAssignedUser").value = task.assignedToUserId;

    document.getElementById("taskModalTitle").textContent = "Edit Task";
    document.getElementById("taskStatusGroup").classList.remove("d-none");
    document.getElementById("btnSaveTask").textContent = "Update Task";
    taskModal.show();
}

async function handleSaveTask(e) {
    e.preventDefault();
    const id = document.getElementById("taskId").value;

    const payload = {
        title: document.getElementById("taskTitle").value,
        description: document.getElementById("taskDescription").value,
        priority: document.getElementById("taskPriority").value,
        dueDate: document.getElementById("taskDueDate").value,
        assignedToUserId: parseInt(document.getElementById("taskAssignedUser").value)
    };

    try {
        if (id) {
            payload.status = document.getElementById("taskStatus").value;
            await apiFetch(`/Tasks/${id}`, {
                method: "PUT",
                body: JSON.stringify(payload)
            });
            showAlert("Task updated successfully!");
        } else {
            await apiFetch("/Tasks", {
                method: "POST",
                body: JSON.stringify(payload)
            });
            showAlert("Task created successfully!");
        }

        taskModal.hide();
        await loadTasks();
    } catch (err) {
        showAlert(err.message, "danger");
    }
}

async function updateTaskStatus(taskId, newStatus) {
    try {
        await apiFetch(`/Tasks/${taskId}/status`, {
            method: "PATCH",
            body: JSON.stringify({ status: newStatus })
        });
        showAlert(`Status changed to ${newStatus}`);
        await loadTasks();
    } catch (err) {
        showAlert(err.message, "danger");
        await loadTasks();
    }
}

async function deleteTask(taskId) {
    if (!confirm("Are you sure you want to delete this task?")) return;

    try {
        await apiFetch(`/Tasks/${taskId}`, { method: "DELETE" });
        showAlert("Task deleted successfully!");
        await loadTasks();
    } catch (err) {
        showAlert(err.message, "danger");
    }
}
// ================= MANAGE TEAM ROLES (ADMIN) =================

async function openTeamModal() {
    await loadTeamUsers();
    renderTeamTable();
    teamModal.show();
}

function renderTeamTable() {
    const currentUser = getUser();
    const tbody = document.getElementById("teamTableBody");

    tbody.innerHTML = teamUsers.map(u => {
        const isSelf = u.id === currentUser.userId;
        const nextRole = u.role === "Admin" ? "Employee" : "Admin";
        const badgeClass = u.role === "Admin" ? "bg-warning text-dark" : "bg-info text-dark";

        const actionBtn = isSelf
            ? `<span class="text-muted small">You (Current Admin)</span>`
            : `<button class="btn btn-sm ${u.role === "Admin" ? "btn-outline-secondary" : "btn-outline-success"}"
                       onclick="changeUserRole(${u.id}, '${nextRole}')">
                   Make ${nextRole}
               </button>`;

        return `
            <tr>
                <td class="fw-semibold">${escapeHtml(u.fullName)}</td>
                <td>${escapeHtml(u.email)}</td>
                <td><span class="badge ${badgeClass}">${escapeHtml(u.role)}</span></td>
                <td class="text-end">${actionBtn}</td>
            </tr>
        `;
    }).join("");
}

async function changeUserRole(userId, newRole) {
    try {
        const res = await apiFetch(`/Tasks/users/${userId}/role`, {
            method: "PATCH",
            body: JSON.stringify({ role: newRole })
        });
        showAlert(res.message);
        await loadTeamUsers();
        renderTeamTable();
    } catch (err) {
        showAlert(err.message, "danger");
    }
}