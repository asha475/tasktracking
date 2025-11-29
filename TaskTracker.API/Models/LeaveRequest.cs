namespace TaskTracker.API.Models
{
    public class LeaveRequest
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string LeaveType { get; set; } = string.Empty; // "Sick Leave", "Casual Leave", "Vacation", etc.
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // "Pending", "Approved", "Rejected"
        public DateTime AppliedDate { get; set; }
        public int? ReviewedBy { get; set; } // Admin user ID who approved/rejected
        public DateTime? ReviewedDate { get; set; }
        public string? AdminComments { get; set; }

        // Navigation properties
        public AppUser? User { get; set; }
        public AppUser? Reviewer { get; set; }
    }
}
