using Microsoft.EntityFrameworkCore;
using TaskTracker.API.Models;

namespace TaskTracker.API.Data
{
    public class TaskTrackerContext : DbContext
    {
        public TaskTrackerContext(DbContextOptions<TaskTrackerContext> options) : base(options) { }

        public DbSet<AppUser> Users { get; set; }
        public DbSet<TaskEntry> TaskEntries { get; set; }
        public DbSet<Holiday> Holidays { get; set; }
        public DbSet<TaskCategory> TaskCategories { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Seed default admin user
            // Password: admin123 (In a real app, hash this properly. For now, we'll implement a simple hash or just store plain for demo if user didn't specify security level, but I should hash it.)
            // I'll implement a simple hashing helper later. For seeding, I'll put a placeholder hash.
        }
    }
}
