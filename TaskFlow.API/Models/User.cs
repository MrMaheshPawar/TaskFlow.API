using System.ComponentModel.DataAnnotations;

namespace TaskFlow.API.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Role { get; set; } = "Employee"; 

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // One-to-Many: Ek User la anek Tasks assign hou shaktat
        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}