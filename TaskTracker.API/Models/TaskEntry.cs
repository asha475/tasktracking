using System.ComponentModel.DataAnnotations;

namespace TaskTracker.API.Models
{
    public class TaskEntry
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public AppUser? User { get; set; }
        public DateTime Date { get; set; }
        [Required]
        public string Description { get; set; } = string.Empty;
        public decimal Hours { get; set; }
        
        // Category relationship
        public int? CategoryId { get; set; }
        public TaskCategory? Category { get; set; }
    }
}
