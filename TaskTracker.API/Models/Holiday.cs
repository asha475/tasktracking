using System.ComponentModel.DataAnnotations;

namespace TaskTracker.API.Models
{
    public class Holiday
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
    }
}
