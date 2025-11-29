using System.ComponentModel.DataAnnotations;

namespace TaskTracker.API.Models
{
    public class AppUser
    {
        public int Id { get; set; }
        [Required]
        public string Username { get; set; } = string.Empty;
        [Required]
        public string PasswordHash { get; set; } = string.Empty;
        [Required]
        public string Role { get; set; } = "User"; // "Admin" or "User"
    }
}
