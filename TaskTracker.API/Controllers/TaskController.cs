using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskTracker.API.Data;
using TaskTracker.API.Models;

namespace TaskTracker.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TaskController : ControllerBase
    {
        private readonly TaskTrackerContext _context;

        public TaskController(TaskTrackerContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetMyTasks()
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var tasks = await _context.TaskEntries
                .Include(t => t.Category)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .Select(t => new
                {
                    t.Id,
                    t.UserId,
                    t.Date,
                    t.Description,
                    t.Hours,
                    t.CategoryId,
                    CategoryName = t.Category != null ? t.Category.Name : null
                })
                .ToListAsync();
            return Ok(tasks);
        }

        [HttpPost]
        public async Task<IActionResult> AddTask([FromBody] TaskEntry task)
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            task.UserId = userId;
            
            // Check if it's a holiday
            if (await _context.Holidays.AnyAsync(h => h.Date.Date == task.Date.Date))
            {
                return BadRequest("Cannot add task on a holiday.");
            }

            // Check total hours for the date (allow multiple entries up to 24 hours)
            var existingHours = await _context.TaskEntries
                .Where(t => t.UserId == userId && t.Date.Date == task.Date.Date)
                .SumAsync(t => t.Hours);

            if (existingHours + task.Hours > 24)
            {
                return BadRequest($"Total hours for this date would exceed 24 hours. Current: {existingHours} hrs, Adding: {task.Hours} hrs");
            }

            _context.TaskEntries.Add(task);
            await _context.SaveChangesAsync();
            return Ok(task);
        }

        [HttpGet("missing-dates")]
        public async Task<IActionResult> GetMissingDates()
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var today = DateTime.Today;
            var startDate = today.AddDays(-30); // Check last 30 days for example
            
            var existingDates = await _context.TaskEntries
                .Where(t => t.UserId == userId && t.Date >= startDate && t.Date <= today)
                .Select(t => t.Date.Date)
                .ToListAsync();

            var holidays = await _context.Holidays
                .Where(h => h.Date >= startDate && h.Date <= today)
                .Select(h => h.Date.Date)
                .ToListAsync();

            var missingDates = new List<DateTime>();
            for (var date = startDate; date < today; date = date.AddDays(1))
            {
                if (!existingDates.Contains(date) && !holidays.Contains(date))
                {
                    // Assuming weekends are excluded? User said "daily bases", usually implies work days.
                    // Let's exclude weekends for now to be safe, or make it configurable. 
                    // Given "daily bases", I'll assume 7 days unless user specified "work days".
                    // But usually task trackers are for work days. 
                    // I'll exclude weekends to be user-friendly.
                    if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                    {
                        missingDates.Add(date);
                    }
                }
            }

            return Ok(missingDates);
        }

        // PUT: api/task/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] TaskEntry task)
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var userRole = User.FindFirst("Role")?.Value;
            
            var existingTask = await _context.TaskEntries.FindAsync(id);
            if (existingTask == null)
            {
                return NotFound("Task not found.");
            }

            // Users can only edit their own tasks, admins can edit any task
            if (userRole != "Admin" && existingTask.UserId != userId)
            {
                return Forbid();
            }

            // Check if it's a holiday
            if (await _context.Holidays.AnyAsync(h => h.Date.Date == task.Date.Date))
            {
                return BadRequest("Cannot set task date to a holiday.");
            }

            // Check total hours for the date (excluding current task)
            var existingHours = await _context.TaskEntries
                .Where(t => t.UserId == existingTask.UserId && t.Date.Date == task.Date.Date && t.Id != id)
                .SumAsync(t => t.Hours);

            if (existingHours + task.Hours > 24)
            {
                return BadRequest($"Total hours for this date would exceed 24 hours. Current: {existingHours} hrs, Adding: {task.Hours} hrs");
            }

            existingTask.Date = task.Date;
            existingTask.Description = task.Description;
            existingTask.Hours = task.Hours;
            existingTask.CategoryId = task.CategoryId;

            await _context.SaveChangesAsync();
            return Ok(existingTask);
        }

        // DELETE: api/task/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var userRole = User.FindFirst("Role")?.Value;
            
            var task = await _context.TaskEntries.FindAsync(id);
            if (task == null)
            {
                return NotFound("Task not found.");
            }

            // Users can only delete their own tasks, admins can delete any task
            if (userRole != "Admin" && task.UserId != userId)
            {
                return Forbid();
            }

            _context.TaskEntries.Remove(task);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Task deleted successfully." });
        }
    }
}
