using System.ComponentModel.DataAnnotations;

namespace TaskFlow.API.DTOs
{
    public class CreateTaskDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = "Medium"; // Low, Medium, High

        [Required]
        public DateTime DueDate { get; set; }

        [Required]
        public int AssignedToUserId { get; set; }
    }

    public class UpdateTaskDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Priority { get; set; } = "Medium"; // Low, Medium, High

        [Required]
        public string Status { get; set; } = "Pending"; // Pending, InProgress, Completed

        [Required]
        public DateTime DueDate { get; set; }

        [Required]
        public int AssignedToUserId { get; set; }
    }

    public class UpdateTaskStatusDto
    {
        [Required]
        public string Status { get; set; } = "Pending"; // Pending, InProgress, Completed
    }

    public class TaskResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public int AssignedToUserId { get; set; }
        public string AssignedToName { get; set; } = string.Empty;
    }
}