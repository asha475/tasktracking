using System.ComponentModel.DataAnnotations;

namespace TaskTracker.API.Models
{
    public class TaskCategory
    {
        public int Id { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        // Navigation property
        public ICollection<TaskEntry>? TaskEntries { get; set; }
    }
}
