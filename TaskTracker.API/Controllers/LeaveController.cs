using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.API.Data;
using TaskTracker.API.Models;

namespace TaskTracker.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LeaveController : ControllerBase
    {
        private readonly TaskTrackerContext _context;

        public LeaveController(TaskTrackerContext context)
        {
            _context = context;
        }

        // GET: api/leave/my-leaves
        [HttpGet("my-leaves")]
        public async Task<IActionResult> GetMyLeaves()
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            var leaves = await _context.LeaveRequests
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.AppliedDate)
                .Select(l => new
                {
                    l.Id,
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

        // POST: api/leave
        [HttpPost]
        public async Task<IActionResult> ApplyLeave([FromBody] LeaveRequest leave)
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            // Validate dates
            if (leave.StartDate > leave.EndDate)
            {
                return BadRequest(new { message = "Start date cannot be after end date." });
            }

            if (leave.StartDate < DateTime.Today)
            {
                return BadRequest(new { message = "Cannot apply for leave in the past." });
            }

            var newLeave = new LeaveRequest
            {
                UserId = userId,
                StartDate = leave.StartDate,
                EndDate = leave.EndDate,
                LeaveType = leave.LeaveType,
                Reason = leave.Reason,
                Status = "Pending",
                AppliedDate = DateTime.Now
            };

            _context.LeaveRequests.Add(newLeave);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Leave request submitted successfully.", leaveId = newLeave.Id });
        }

        // PUT: api/leave/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateLeave(int id, [FromBody] LeaveRequest leave)
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            var existingLeave = await _context.LeaveRequests.FindAsync(id);
            if (existingLeave == null)
            {
                return NotFound("Leave request not found.");
            }

            // Only allow user to edit their own pending leaves
            if (existingLeave.UserId != userId)
            {
                return Forbid();
            }

            if (existingLeave.Status != "Pending")
            {
                return BadRequest(new { message = "Cannot edit leave request that has been reviewed." });
            }

            // Validate dates
            if (leave.StartDate > leave.EndDate)
            {
                return BadRequest(new { message = "Start date cannot be after end date." });
            }

            existingLeave.StartDate = leave.StartDate;
            existingLeave.EndDate = leave.EndDate;
            existingLeave.LeaveType = leave.LeaveType;
            existingLeave.Reason = leave.Reason;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Leave request updated successfully." });
        }

        // DELETE: api/leave/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelLeave(int id)
        {
            var userId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            var leave = await _context.LeaveRequests.FindAsync(id);
            if (leave == null)
            {
                return NotFound("Leave request not found.");
            }

            // Only allow user to cancel their own pending leaves
            if (leave.UserId != userId)
            {
                return Forbid();
            }

            if (leave.Status != "Pending")
            {
                return BadRequest(new { message = "Cannot cancel leave request that has been reviewed." });
            }

            _context.LeaveRequests.Remove(leave);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Leave request cancelled successfully." });
        }
    }
}
