using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.API.Data;
using TaskTracker.API.Models;

namespace TaskTracker.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly TaskTrackerContext _context;

        public AdminController(TaskTrackerContext context)
        {
            _context = context;
        }

        // Manage Users
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            return Ok(await _context.Users.ToListAsync());
        }

        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] AppUser user)
        {
             if (await _context.Users.AnyAsync(u => u.Username == user.Username))
            {
                return BadRequest("Username already exists");
            }
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return Ok(user);
        }

        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] AppUser user)
        {
            var existingUser = await _context.Users.FindAsync(id);
            if (existingUser == null)
            {
                return NotFound("User not found");
            }

            existingUser.Username = user.Username;
            existingUser.Role = user.Role;
            
            // Only update password if provided and not empty
            if (!string.IsNullOrEmpty(user.PasswordHash))
            {
                existingUser.PasswordHash = user.PasswordHash;
            }

            await _context.SaveChangesAsync();
            return Ok(existingUser);
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound("User not found");
            }

            // Prevent deleting the last admin or self (optional safety check, but good to have)
            // For now, just basic delete
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Ok(new { message = "User deleted successfully" });
        }

        // Manage Holidays
        [HttpGet("holidays")]
        public async Task<IActionResult> GetHolidays()
        {
            return Ok(await _context.Holidays.OrderByDescending(h => h.Date).ToListAsync());
        }

        [HttpPost("holidays")]
        public async Task<IActionResult> AddHoliday([FromBody] Holiday holiday)
        {
            _context.Holidays.Add(holiday);
            await _context.SaveChangesAsync();
            return Ok(holiday);
        }

        // Missing Details Report
        [HttpGet("missing-details")]
        public async Task<IActionResult> GetMissingDetailsReport()
        {
            var today = DateTime.Today;
            var startDate = today.AddDays(-30);

            var users = await _context.Users.Where(u => u.Role == "User").ToListAsync();
            var holidays = await _context.Holidays
                .Where(h => h.Date >= startDate && h.Date <= today)
                .Select(h => h.Date.Date)
                .ToListAsync();

            var report = new List<object>();

            foreach (var user in users)
            {
                var existingDates = await _context.TaskEntries
                    .Where(t => t.UserId == user.Id && t.Date >= startDate && t.Date <= today)
                    .Select(t => t.Date.Date)
                    .ToListAsync();

                var missingDates = new List<DateTime>();
                for (var date = startDate; date < today; date = date.AddDays(1))
                {
                    if (!existingDates.Contains(date) && !holidays.Contains(date))
                    {
                        if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                        {
                            missingDates.Add(date);
                        }
                    }
                }

                if (missingDates.Any())
                {
                    report.Add(new
                    {
                        User = user.Username,
                        MissingDates = missingDates
                    });
                }
            }

            return Ok(report);
        }

        // Get all recent task entries from all users
        [HttpGet("recent-tasks")]
        public async Task<IActionResult> GetAllRecentTasks()
        {
            var tasks = await _context.TaskEntries
                .Include(t => t.User)
                .Include(t => t.Category)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .Take(50)
                .Select(t => new
                {
                    t.Id,
                    t.Date,
                    t.Description,
                    t.Hours,
                    Username = t.User.Username,
                    t.UserId,
                    t.CategoryId,
                    CategoryName = t.Category != null ? t.Category.Name : null
                })
                .ToListAsync();

            return Ok(tasks);
        }

        // Get weekly missing details report
        [HttpGet("weekly-missing-details")]
        public async Task<IActionResult> GetWeeklyMissingDetails()
        {
            var today = DateTime.Today;
            var startDate = today.AddDays(-30);

            var users = await _context.Users.Where(u => u.Role == "User").ToListAsync();
            var holidays = await _context.Holidays
                .Where(h => h.Date >= startDate && h.Date <= today)
                .Select(h => h.Date.Date)
                .ToListAsync();

            var report = new List<object>();

            foreach (var user in users)
            {
                var existingDates = await _context.TaskEntries
                    .Where(t => t.UserId == user.Id && t.Date >= startDate && t.Date <= today)
                    .Select(t => t.Date.Date)
                    .ToListAsync();

                var weeklyMissing = new Dictionary<string, List<DateTime>>();

                for (var date = startDate; date < today; date = date.AddDays(1))
                {
                    if (!existingDates.Contains(date) && !holidays.Contains(date))
                    {
                        if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                        {
                            // Get week start (Monday)
                            var weekStart = date.AddDays(-(int)date.DayOfWeek + (int)DayOfWeek.Monday);
                            if (date.DayOfWeek == DayOfWeek.Sunday)
                            {
                                weekStart = weekStart.AddDays(-7);
                            }
                            var weekKey = $"Week of {weekStart:MMM dd, yyyy}";

                            if (!weeklyMissing.ContainsKey(weekKey))
                            {
                                weeklyMissing[weekKey] = new List<DateTime>();
                            }
                            weeklyMissing[weekKey].Add(date);
                        }
                    }
                }

                if (weeklyMissing.Any())
                {
                    report.Add(new
                    {
                        User = user.Username,
                        WeeklyMissing = weeklyMissing.Select(w => new
                        {
                            Week = w.Key,
                            Dates = w.Value
                        }).ToList()
                    });
                }
            }

            return Ok(report);
        }

        // Get weekly hours summary for all users
        [HttpGet("weekly-hours")]
        public async Task<IActionResult> GetWeeklyHours()
        {
            var today = DateTime.Today;
            var startDate = today.AddDays(-30);

            var users = await _context.Users.Where(u => u.Role == "User").ToListAsync();
            var report = new List<object>();

            foreach (var user in users)
            {
                var tasks = await _context.TaskEntries
                    .Where(t => t.UserId == user.Id && t.Date >= startDate && t.Date <= today)
                    .ToListAsync();

                var weeklyHours = new Dictionary<string, decimal>();

                foreach (var task in tasks)
                {
                    // Get week start (Monday)
                    var weekStart = task.Date.AddDays(-(int)task.Date.DayOfWeek + (int)DayOfWeek.Monday);
                    if (task.Date.DayOfWeek == DayOfWeek.Sunday)
                    {
                        weekStart = weekStart.AddDays(-7);
                    }
                    var weekKey = $"Week of {weekStart:MMM dd, yyyy}";

                    if (!weeklyHours.ContainsKey(weekKey))
                    {
                        weeklyHours[weekKey] = 0;
                    }
                    weeklyHours[weekKey] += task.Hours;
                }

                if (weeklyHours.Any())
                {
                    report.Add(new
                    {
                        User = user.Username,
                        WeeklyHours = weeklyHours.Select(w => new
                        {
                            Week = w.Key,
                            TotalHours = w.Value
                        }).OrderByDescending(w => w.Week).ToList()
                    });
                }
            }

            return Ok(report);
        }

        // Get category-wise hours report for all users
        [HttpGet("category-hours-report")]
        public async Task<IActionResult> GetCategoryHoursReport()
        {
            var today = DateTime.Today;
            var startDate = today.AddDays(-30);

            var users = await _context.Users.Where(u => u.Role == "User").ToListAsync();
            var report = new List<object>();

            foreach (var user in users)
            {
                var tasks = await _context.TaskEntries
                    .Include(t => t.Category)
                    .Where(t => t.UserId == user.Id && t.Date >= startDate && t.Date <= today)
                    .ToListAsync();

                var categoryHours = tasks
                    .GroupBy(t => new { 
                        CategoryId = t.CategoryId ?? 0, 
                        CategoryName = t.Category != null ? t.Category.Name : "Uncategorized" 
                    })
                    .Select(g => new
                    {
                        CategoryId = g.Key.CategoryId,
                        CategoryName = g.Key.CategoryName,
                        TotalHours = g.Sum(t => t.Hours),
                        TaskCount = g.Count()
                    })
                    .OrderByDescending(c => c.TotalHours)
                    .ToList();

                if (categoryHours.Any())
                {
                    report.Add(new
                    {
                        UserId = user.Id,
                        User = user.Username,
                        CategoryHours = categoryHours,
                        TotalHours = categoryHours.Sum(c => c.TotalHours)
                    });
                }
            }

            return Ok(report);
        }

        // Leave Management
        [HttpGet("leaves")]
        public async Task<IActionResult> GetAllLeaves([FromQuery] string? status = null)
        {
            var query = _context.LeaveRequests
                .Include(l => l.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(l => l.Status == status);
            }

            var leaves = await query
                .OrderByDescending(l => l.AppliedDate)
                .Select(l => new
                {
                    l.Id,
                    l.UserId,
                    Username = l.User!.Username,
                    l.StartDate,
                    l.EndDate,
                    l.LeaveType,
                    l.Reason,
                    l.Status,
                    l.AppliedDate,
                    l.ReviewedDate,
                    l.AdminComments
                })
                .ToListAsync();

            return Ok(leaves);
        }

        [HttpPut("leaves/{id}/approve")]
        public async Task<IActionResult> ApproveLeave(int id, [FromBody] ApproveLeaveRequest? request)
        {
            var adminId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            var leave = await _context.LeaveRequests.FindAsync(id);
            if (leave == null)
            {
                return NotFound("Leave request not found.");
            }

            if (leave.Status != "Pending")
            {
                return BadRequest(new { message = "Leave request has already been reviewed." });
            }

            leave.Status = "Approved";
            leave.ReviewedBy = adminId;
            leave.ReviewedDate = DateTime.Now;
            leave.AdminComments = request?.Comments;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Leave request approved successfully." });
        }

        [HttpPut("leaves/{id}/reject")]
        public async Task<IActionResult> RejectLeave(int id, [FromBody] RejectLeaveRequest request)
        {
            var adminId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            var leave = await _context.LeaveRequests.FindAsync(id);
            if (leave == null)
            {
                return NotFound("Leave request not found.");
            }

            if (leave.Status != "Pending")
            {
                return BadRequest(new { message = "Leave request has already been reviewed." });
            }

            if (string.IsNullOrWhiteSpace(request.Comments))
            {
                return BadRequest(new { message = "Comments are required when rejecting a leave request." });
            }

            leave.Status = "Rejected";
            leave.ReviewedBy = adminId;
            leave.ReviewedDate = DateTime.Now;
            leave.AdminComments = request.Comments;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Leave request rejected successfully." });
        }
    }

    public class ApproveLeaveRequest
    {
        public string? Comments { get; set; }
    }

    public class RejectLeaveRequest
    {
        public string Comments { get; set; } = string.Empty;
    }
}
