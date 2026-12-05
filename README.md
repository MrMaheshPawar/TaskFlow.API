# TaskFlow — Role-Based Task & Team Management System

A full-stack Role-Based Task & Team Management application built with **.NET 9 Web API**, **Entity Framework Core (Code-First)**, **SQL Server**, **JWT Authentication**, and a responsive **Bootstrap 5 + JavaScript** dashboard.

---
## Live Demo

- **Live Application:** [https://taskflow-mahesh.runasp.net/](https://taskflow-mahesh.runasp.net/)
- **Swagger API Docs:** [https://taskflow-mahesh.runasp.net/swagger](https://taskflow-mahesh.runasp.net/swagger)

> *Note: Hosted on a free tier — initial load may take 5–10 seconds if the server is waking up.*

### Demo Accounts
| Role | Email | Password |
| :--- | :--- | :--- |
| **Admin** | `mahesh@taskflow.com` | `Password@123` |
| **Employee** | `rahul@taskflow.com` | `Password@123` |

## Key Features

- **JWT Authentication & Security:** User registration and login with salted one-way password hashing (`PasswordHasher<T>`) and stateless Bearer JWT tokens.
- **Role-Based Access Control (RBAC):**
  - **Admin:** View all team tasks, create/edit/delete tasks, assign tasks to team members, and filter by assignee.
  - **Employee:** View only assigned tasks and update task progress (`Pending` → `InProgress` → `Completed`).
- **Server-Side Search, Filter & Pagination:** Filter tasks by keyword, status, priority, and assignee with real-time dashboard summary counts.
- **Interactive Dashboard UI:** Responsive single-page dashboard served directly via ASP.NET Core static files (`wwwroot`) with live stat cards, modals, and role-based UI controls.
- **API Documentation:** Interactive Swagger / OpenAPI UI with Bearer token authorization support.

---

## Tech Stack

- **Backend:** C#, .NET 9, ASP.NET Core Web API
- **Database & ORM:** Microsoft SQL Server, Entity Framework Core (Code-First Migrations)
- **Security:** JWT Bearer Authentication, Role-Based Authorization (`[Authorize]`), ASP.NET Core Identity `PasswordHasher`
- **Frontend:** HTML5, CSS3, Bootstrap 5, Vanilla JavaScript (`Fetch API`)
- **Tools:** Visual Studio, SSMS, Swagger / OpenAPI, Git & GitHub

---

## Screenshots

### Admin Dashboard
<!-- ITHE TUZA ADMIN DASHBOARD SCREENSHOT DRAG & DROP KAR -->

### Employee View
<!-- ITHE TUZA EMPLOYEE VIEW SCREENSHOT DRAG & DROP KAR -->

### Swagger API Documentation
<!-- ITHE TUZA SWAGGER UI SCREENSHOT DRAG & DROP KAR -->

---

## API Endpoints

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/Auth/register` | Public | Register a new user and return JWT token |
| `POST` | `/api/Auth/login` | Public | Authenticate user and return JWT token |
| `GET` | `/api/Auth/me` | Authenticated | Verify JWT token and get logged-in user claims |
| `GET` | `/api/Tasks` | Authenticated | Get tasks with search, filters, pagination & summary counts |
| `GET` | `/api/Tasks/{id}` | Authenticated | Get single task details by ID |
| `POST` | `/api/Tasks` | Admin Only | Create and assign a new task |
| `PUT` | `/api/Tasks/{id}` | Admin Only | Update task details |
| `PATCH` | `/api/Tasks/{id}/status` | Admin / Assigned User | Update task status (`Pending`, `InProgress`, `Completed`) |
| `DELETE` | `/api/Tasks/{id}` | Admin Only | Delete a task |
| `GET` | `/api/Tasks/users` | Admin Only | Fetch list of team members for task assignment |
| `PATCH` | `/api/Tasks/users/{id}/role` | Admin Only | Promote or demote a team member (`Admin` / `Employee`) |<img width="1920" height="2670" alt="TaskFlow API Swagger UI View" src="https://github.com/user-attachments/assets/7b8a1ef6-684f-4343-95a4-7ea36e00e08c" />
<img width="1920" height="2670" alt="TaskFlow API Swagger UI View" src="https://github.com/user-attachments/assets/828468e1-2043-4a6c-9e84-d6205b4f9868" />
<img width="1920" height="868" alt="TaskFlow API Employee Page" src="https://github.com/user-attachments/assets/03c4208c-9d8c-4160-8d95-f8182aa7afc8" />
<img width="1920" height="1062" alt="TaskFlow API Admin Dashboard Page" src="https://github.com/user-attachments/assets/5d8c1133-b15a-4620-9c36-5935b91a73c9" />


---

## Project Structure

```text
TaskFlow.API/
├── Controllers/       # AuthController, TasksController, HealthController
├── Data/              # AppDbContext (EF Core + SQL Server)
├── DTOs/              # Request & Response Data Transfer Objects
├── Migrations/        # EF Core Code-First SQL Migrations
├── Models/            # User & TaskItem Entities (One-to-Many)
├── Services/          # JwtService (Token Generation)
├── wwwroot/           # Frontend UI (index.html, style.css, app.js)
└── Program.cs         # DI, JWT Auth, Swagger & Middleware Pipeline
```

---

## How to Run Locally

1. **Clone the repository**
   ```bash
   git clone [https://github.com/MrMaheshPawar/TaskFlow.API.git](https://github.com/MrMaheshPawar/TaskFlow.API.git)
   cd TaskFlow.API
   ```
2. **Configure SQL Server**
   Update `DefaultConnection` inside `TaskFlow.API/appsettings.json` with your local SQL Server instance name.
3. **Apply EF Core Migrations**
   Open **Package Manager Console** in Visual Studio and run:
   ```powershell
   Update-Database
   ```
4. **Run the Application**
   Press `F5` in Visual Studio.
   - **Dashboard UI:** `https://localhost:7277/`
   - **Swagger API Docs:** `https://localhost:7277/swagger`

---

## Author

**Mahesh Pawar**  
[LinkedIn](https://www.linkedin.com/in/mahesh-pawar-dotnet) | [GitHub](https://github.com/MrMaheshPawar)
