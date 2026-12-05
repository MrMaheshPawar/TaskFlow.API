using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskFlow.API.Data;
using TaskFlow.API.DTOs;
using TaskFlow.API.Models;
using static TaskFlow.API.DTOs.RegisterDto;

namespace TaskFlow.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TasksController : ControllerBase
    {
        private readonly AppDbContext _context;
        private static readonly string[] AllowedPriorities = { "Low", "Medium", "High" };
        private static readonly string[] AllowedStatuses = { "Pending", "InProgress", "Completed" };

        public TasksController(AppDbContext context)
        {
            _context = context;
        }

        // Helper methods: JWT Token madhun logged-in User cha ID ani Role kadhnyasathi
        private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private string GetCurrentUserRole() => User.FindFirstValue(ClaimTypes.Role) ?? "Employee";

        // 1. GET: api/Tasks (Search + Filter + Pagination + Dashboard Stats + Role Filtering)
        [HttpGet]
        public async Task<IActionResult> GetTasks(
            [FromQuery] string? search,
            [FromQuery] string? status,
            [FromQuery] string? priority,
            [FromQuery] int? assignedToUserId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 5)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 50) pageSize = 5;

            var currentUserId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();

            // Base query: Admin la sagle tasks, Employee la fakta svatahche tasks
            var baseQuery = _context.TaskItems
                .Include(t => t.AssignedToUser)
                .AsQueryable();

            if (currentUserRole != "Admin")
            {
                baseQuery = baseQuery.Where(t => t.AssignedToUserId == currentUserId);
            }

            // Dashboard Cards sathi Live Counts
            var totalTasks = await baseQuery.CountAsync();
            var pendingTasks = await baseQuery.CountAsync(t => t.Status == "Pending");
            var inProgressTasks = await baseQuery.CountAsync(t => t.Status == "InProgress");
            var completedTasks = await baseQuery.CountAsync(t => t.Status == "Completed");

            // Search & Filters apply karne
            var query = baseQuery;

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(t =>
                    t.Title.ToLower().Contains(term) ||
                    t.Description.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(priority))
            {
                query = query.Where(t => t.Priority == priority);
            }

            if (currentUserRole == "Admin" && assignedToUserId.HasValue)
            {
                query = query.Where(t => t.AssignedToUserId == assignedToUserId.Value);
            }

            // Pagination calculations
            var filteredCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(filteredCount / (double)pageSize);

            var tasks = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TaskResponseDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Priority = t.Priority,
                    Status = t.Status,
                    DueDate = t.DueDate,
                    CreatedAt = t.CreatedAt,
                    AssignedToUserId = t.AssignedToUserId,
                    AssignedToName = t.AssignedToUser != null ? t.AssignedToUser.FullName : "Unknown"
                })
                .ToListAsync();

            return Ok(new
            {
                summary = new
                {
                    totalTasks,
                    pendingTasks,
                    inProgressTasks,
                    completedTasks
                },
                pagination = new
                {
                    currentPage = page,
                    pageSize,
                    filteredCount,
                    totalPages
                },
                tasks
            });
        }

        // 2. GET: api/Tasks/5 (Single Task Details)
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTaskById(int id)
        {
            var task = await _context.TaskItems
                .Include(t => t.AssignedToUser)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
            {
                return NotFound(new { message = "Task not found." });
            }

            // Employee dusryacha task baghu shakat nahi
            if (GetCurrentUserRole() != "Admin" && task.AssignedToUserId != GetCurrentUserId())
            {
                return Forbid();
            }

            return Ok(new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Priority = task.Priority,
                Status = task.Status,
                DueDate = task.DueDate,
                CreatedAt = task.CreatedAt,
                AssignedToUserId = task.AssignedToUserId,
                AssignedToName = task.AssignedToUser?.FullName ?? "Unknown"
            });
        }

        // 3. POST: api/Tasks (Fakta Admin Nava Task Banavu Shakto)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateTask(CreateTaskDto dto)
        {
            if (!AllowedPriorities.Contains(dto.Priority))
            {
                return BadRequest(new { message = "Priority must be Low, Medium, or High." });
            }

            var assignedUser = await _context.Users.FindAsync(dto.AssignedToUserId);
            if (assignedUser == null)
            {
                return BadRequest(new { message = "Assigned user does not exist." });
            }

            var task = new TaskItem
            {
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                Priority = dto.Priority,
                Status = "Pending",
                DueDate = dto.DueDate,
                AssignedToUserId = dto.AssignedToUserId
            };

            _context.TaskItems.Add(task);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTaskById), new { id = task.Id }, new TaskResponseDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Priority = task.Priority,
                Status = task.Status,
                DueDate = task.DueDate,
                CreatedAt = task.CreatedAt,
                AssignedToUserId = task.AssignedToUserId,
                AssignedToName = assignedUser.FullName
            });
        }

        // 4. PUT: api/Tasks/5 (Fakta Admin Full Task Edit Karu Shakto)
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, UpdateTaskDto dto)
        {
            if (!AllowedPriorities.Contains(dto.Priority))
            {
                return BadRequest(new { message = "Priority must be Low, Medium, or High." });
            }

            if (!AllowedStatuses.Contains(dto.Status))
            {
                return BadRequest(new { message = "Status must be Pending, InProgress, or Completed." });
            }

            var task = await _context.TaskItems.FindAsync(id);
            if (task == null)
            {
                return NotFound(new { message = "Task not found." });
            }

            var assignedUser = await _context.Users.FindAsync(dto.AssignedToUserId);
            if (assignedUser == null)
            {
                return BadRequest(new { message = "Assigned user does not exist." });
            }

            task.Title = dto.Title.Trim();
            task.Description = dto.Description.Trim();
            task.Priority = dto.Priority;
            task.Status = dto.Status;
            task.DueDate = dto.DueDate;
            task.AssignedToUserId = dto.AssignedToUserId;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Task updated successfully." });
        }

        // 5. PATCH: api/Tasks/5/status (Admin + Assigned Employee Status Update Karu Shaktat)
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateTaskStatus(int id, UpdateTaskStatusDto dto)
        {
            if (!AllowedStatuses.Contains(dto.Status))
            {
                return BadRequest(new { message = "Status must be Pending, InProgress, or Completed." });
            }

            var task = await _context.TaskItems.FindAsync(id);
            if (task == null)
            {
                return NotFound(new { message = "Task not found." });
            }

            if (GetCurrentUserRole() != "Admin" && task.AssignedToUserId != GetCurrentUserId())
            {
                return Forbid();
            }

            task.Status = dto.Status;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Task status updated to {task.Status}." });
        }

        // 6. DELETE: api/Tasks/5 (Fakta Admin Task Delete Karu Shakto)
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var task = await _context.TaskItems.FindAsync(id);
            if (task == null)
            {
                return NotFound(new { message = "Task not found." });
            }

            _context.TaskItems.Remove(task);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Task deleted successfully." });
        }

        // 7. GET: api/Tasks/users (Admin la Dropdown madhe Team Members Dakhavnyasathi)
        [Authorize(Roles = "Admin")]
        [HttpGet("users")]
        public async Task<IActionResult> GetTeamUsers()
        {
            var users = await _context.Users
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.Role
                })
                .ToListAsync();

            return Ok(users);
        }

        // 8. PATCH: api/Tasks/users/3/role (Fakta Admin dusryacha Role badlu shakto)
        [Authorize(Roles = "Admin")]
        [HttpPatch("users/{id}/role")]
        public async Task<IActionResult> UpdateUserRole(int id, UpdateUserRoleDto dto)
        {
            if (dto.Role != "Admin" && dto.Role != "Employee")
            {
                return BadRequest(new { message = "Role must be Admin or Employee." });
            }

            if (id == GetCurrentUserId())
            {
                return BadRequest(new { message = "You cannot change your own role." });
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound(new { message = "User not found." });
            }

            user.Role = dto.Role;
            await _context.SaveChangesAsync();

            return Ok(new { message = $"{user.FullName} is now {user.Role}." });
        }
    }
}