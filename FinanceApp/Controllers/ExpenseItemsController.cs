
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
        public async Task<ActionResult<IEnumerable<ExpenseItemResponseDto>>> GetExpenseItems()
        {
            var items = await _context.ExpenseItems
                .Select(e => new ExpenseItemResponseDto
                {
                    Id = e.Id,
                    Name = e.Name,
                    CategoryId = e.CategoryId,
                    CategoryName = e.Category != null ? e.Category.Name : string.Empty,
                    IsActive = e.IsActive
                })
                .ToListAsync();

            return Ok(items);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ExpenseItemResponseDto>> GetExpenseItem(int id)
        {
            var item = await _context.ExpenseItems
                .Where(e => e.Id == id)
                .Select(e => new ExpenseItemResponseDto
                {
                    Id = e.Id,
                    Name = e.Name,
                    CategoryId = e.CategoryId,
                    CategoryName = e.Category != null ? e.Category.Name : string.Empty,
                    IsActive = e.IsActive
                })
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound("Статья расходов не найдена.");

            return Ok(item);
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
            if (item == null)
                return NotFound("Статья расходов не найдена.");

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
            if (item == null)
                return NotFound("Статья расходов не найдена.");

            _context.ExpenseItems.Remove(item);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
