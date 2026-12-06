using FinanceApp.Data;
using FinanceApp.DTOs;
using FinanceApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExpenseItemsController : ControllerBase
    {
        private readonly FinanceDbContext _context;

        public ExpenseItemsController(FinanceDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ExpenseItem>>> GetExpenseItems()
        {
            return await _context.ExpenseItems.Include(e => e.Category).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ExpenseItem>> GetExpenseItem(int id)
        {
            var item = await _context.ExpenseItems.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == id);
            if (item == null) return NotFound("Статья расходов не найдена.");
            return item;
        }

        [HttpPost]
        public async Task<ActionResult<ExpenseItem>> CreateExpenseItem(ExpenseItemDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Название статьи обязательно.");

            var categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists)
                return BadRequest("Указанная категория не существует.");

            var item = new ExpenseItem
            {
                Name = dto.Name.Trim(),
                CategoryId = dto.CategoryId,
                IsActive = dto.IsActive
            };

            _context.ExpenseItems.Add(item);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetExpenseItem), new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateExpenseItem(int id, ExpenseItemDto dto)
        {
            var item = await _context.ExpenseItems.FindAsync(id);
            if (item == null) return NotFound("Статья расходов не найдена.");

            var categoryExists = await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists)
                return BadRequest("Указанная категория не существует.");

            item.Name = dto.Name.Trim();
            item.CategoryId = dto.CategoryId;
            item.IsActive = dto.IsActive;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteExpenseItem(int id)
        {
            var item = await _context.ExpenseItems.FindAsync(id);
            if (item == null) return NotFound("Статья расходов не найдена.");

            _context.ExpenseItems.Remove(item);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}