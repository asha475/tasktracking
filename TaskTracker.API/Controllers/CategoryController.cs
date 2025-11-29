using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.API.Data;
using TaskTracker.API.Models;

namespace TaskTracker.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CategoryController : ControllerBase
    {
        private readonly TaskTrackerContext _context;

        public CategoryController(TaskTrackerContext context)
        {
            _context = context;
        }

        // GET: api/category
        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _context.TaskCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();
            return Ok(categories);
        }

        // GET: api/category/all (Admin only - includes inactive)
        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllCategories()
        {
            var categories = await _context.TaskCategories
                .OrderBy(c => c.Name)
                .ToListAsync();
            return Ok(categories);
        }

        // POST: api/category
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateCategory([FromBody] TaskCategory category)
        {
            if (await _context.TaskCategories.AnyAsync(c => c.Name == category.Name))
            {
                return BadRequest("Category with this name already exists.");
            }

            _context.TaskCategories.Add(category);
            await _context.SaveChangesAsync();
            return Ok(category);
        }

        // PUT: api/category/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] TaskCategory category)
        {
            var existingCategory = await _context.TaskCategories.FindAsync(id);
            if (existingCategory == null)
            {
                return NotFound("Category not found.");
            }

            // Check if name is being changed and if it conflicts
            if (existingCategory.Name != category.Name)
            {
                if (await _context.TaskCategories.AnyAsync(c => c.Name == category.Name && c.Id != id))
                {
                    return BadRequest("Category with this name already exists.");
                }
            }

            existingCategory.Name = category.Name;
            existingCategory.Description = category.Description;
            existingCategory.IsActive = category.IsActive;

            await _context.SaveChangesAsync();
            return Ok(existingCategory);
        }

        // DELETE: api/category/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.TaskCategories.FindAsync(id);
            if (category == null)
            {
                return NotFound("Category not found.");
            }

            // Check if category is being used
            var isUsed = await _context.TaskEntries.AnyAsync(t => t.CategoryId == id);
            if (isUsed)
            {
                // Soft delete - just mark as inactive
                category.IsActive = false;
                await _context.SaveChangesAsync();
                return Ok(new { message = "Category marked as inactive (it has associated tasks)." });
            }

            // Hard delete if not used
            _context.TaskCategories.Remove(category);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Category deleted successfully." });
        }
    }
}
