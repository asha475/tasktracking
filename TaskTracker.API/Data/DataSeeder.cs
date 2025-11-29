using TaskTracker.API.Models;

namespace TaskTracker.API.Data
{
    public static class DataSeeder
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var context = serviceProvider.GetRequiredService<TaskTrackerContext>())
            {
                // Seed Admin User if not exists
                if (!context.Users.Any())
                {
                    var adminUser = new AppUser
                    {
                        Username = "admin",
                        PasswordHash = "admin123", // In real app, hash this
                        Role = "Admin"
                    };

                    context.Users.Add(adminUser);
                    context.SaveChanges();
                }
                
                // Seed default task categories
                var categories = new List<TaskCategory>
                {
                    new TaskCategory { Name = "Development", Description = "Software development and coding tasks", IsActive = true },
                    new TaskCategory { Name = "Testing", Description = "Testing and quality assurance", IsActive = true },
                    new TaskCategory { Name = "Documentation", Description = "Writing documentation and guides", IsActive = true },
                    new TaskCategory { Name = "Meeting", Description = "Meetings and discussions", IsActive = true },
                    new TaskCategory { Name = "Research", Description = "Research and learning activities", IsActive = true },
                    new TaskCategory { Name = "Bug Fixing", Description = "Fixing bugs and issues", IsActive = true },
                    new TaskCategory { Name = "Code Review", Description = "Reviewing code and pull requests", IsActive = true },
                    new TaskCategory { Name = "Planning", Description = "Project planning and design", IsActive = true },
                    // New categories requested by user
                    new TaskCategory { Name = "Learning", Description = "Learning new technologies and skills", IsActive = true },
                    new TaskCategory { Name = "Project", Description = "Project related work", IsActive = true },
                    new TaskCategory { Name = "Presentation", Description = "Preparing or giving presentations", IsActive = true }
                };
                
                foreach (var category in categories)
                {
                    if (!context.TaskCategories.Any(c => c.Name == category.Name))
                    {
                        context.TaskCategories.Add(category);
                    }
                }
                
                context.SaveChanges();
            }
        }
    }
}
