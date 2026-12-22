
using FinanceApp.Data;
using FinanceApp.DTOs;
using FinanceApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FinanceApp.Controllers
{
    /// <summary>
    /// контроллер для работы с категориями расходов
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly FinanceDbContext _context;
        /// <summary>
        /// получаем контекст базы данных через конструктор
        /// </summary>
        public CategoriesController(FinanceDbContext context)
        {
            _context = context;
        }
        /// <summary>
        /// возвращает список всех категорий
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
        {
            return await _context.Categories.ToListAsync();
        }
        /// <summary>
        /// возвращает категорию по её идентификатору
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<Category>> GetCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound("Категория не найдена.");
            return category;
        }
        /// <summary>
        /// создаёт новую категорию
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<Category>> CreateCategory(CategoryDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Название категории обязательно.");
            var category = new Category
            {
                Name = dto.Name.Trim(),
                MonthlyBudget = dto.MonthlyBudget,
                IsActive = dto.IsActive
            };
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, category);
        }
        /// <summary>
        /// изменяет данные существующей категории
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, CategoryDto dto)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound("Категория не найдена.");
            category.Name = dto.Name.Trim();
            category.MonthlyBudget = dto.MonthlyBudget;
            category.IsActive = dto.IsActive;
            await _context.SaveChangesAsync();
            return NoContent();
        }
        /// <summary>
        /// удаляет категорию по её идентификатору
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound("Категория не найдена.");
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
