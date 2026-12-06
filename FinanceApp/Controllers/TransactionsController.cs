using FinanceApp.Data;
using FinanceApp.DTOs;
using FinanceApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TransactionsController : ControllerBase
    {
        private readonly FinanceDbContext _context;
        private const decimal DailyLimit = 1_000_000m;

        public TransactionsController(FinanceDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Список всех транзакций за всё время.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetAll()
        {
            return await _context.Transactions
                .Include(t => t.ExpenseItem)
                .ThenInclude(e => e!.Category)
                .OrderByDescending(t => t.Date)
                .Select(t => MapToDto(t))
                .ToListAsync();
        }

        /// <summary>
        /// Список транзакций за конкретный день с цветовым стикером.
        /// </summary>
        [HttpGet("by-date")]
        public async Task<ActionResult<DailyReportDto>> GetByDate([FromQuery] DateTime date)
        {
            var targetDate = date.Date;

            var transactions = await _context.Transactions
                .Include(t => t.ExpenseItem)
                .ThenInclude(e => e!.Category)
                .Where(t => t.Date.Date == targetDate)
                .Select(t => MapToDto(t))
                .ToListAsync();

            decimal totalSum = transactions.Sum(t => t.Amount);

            string color;
            string description;

            if (totalSum < 500m)
            {
                color = "Green";
                description = "День прошел экономно";
            }
            else if (totalSum <= 2000m)
            {
                color = "Yellow";
                description = "Траты в пределах обычного";
            }
            else
            {
                color = "Red";
                description = "День был затратным";
            }

            return new DailyReportDto
            {
                Date = targetDate,
                TotalAmount = totalSum,
                StickerColor = color,
                StickerDescription = description,
                Transactions = transactions
            };
        }

        /// <summary>
        /// Список транзакций за конкретный месяц.
        /// </summary>
        [HttpGet("by-month")]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetByMonth([FromQuery] int year, [FromQuery] int month)
        {
            if (month < 1 || month > 12)
                return BadRequest("Номер месяца должен быть от 1 до 12.");

            return await _context.Transactions
                .Include(t => t.ExpenseItem)
                .ThenInclude(e => e!.Category)
                .Where(t => t.Date.Year == year && t.Date.Month == month)
                .OrderByDescending(t => t.Date)
                .Select(t => MapToDto(t))
                .ToListAsync();
        }

        /// <summary>
        /// Добавление новой транзакции с соблюдением бизнес-правил.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<TransactionResponseDto>> Create(TransactionCreateDto dto)
        {
            if (dto.Amount <= 0)
                return BadRequest("Сумма транзакции должна быть положительным числом.");

            var expenseItem = await _context.ExpenseItems.FindAsync(dto.ExpenseItemId);
            if (expenseItem == null)
                return NotFound("Статья расхода не найдена.");

            // Правило: неактивные статьи нельзя выбрать при создании
            if (!expenseItem.IsActive)
                return BadRequest("Выбранная статья расхода неактивна. Выберите активную статью.");

            var targetDate = dto.Date.Date;

            // Правило: лимит в день не более 1 000 000 руб.
            decimal existingDaySum = await _context.Transactions
                .Where(t => t.Date.Date == targetDate)
                .SumAsync(t => t.Amount);

            if (existingDaySum + dto.Amount > DailyLimit)
            {
                return BadRequest($"Сумма трат за день не может превышать {DailyLimit:N0} руб. Уже потрачено: {existingDaySum:N2} руб.");
            }

            var transaction = new Transaction
            {
                Date = targetDate,
                Amount = dto.Amount,
                Comment = dto.Comment?.Trim() ?? string.Empty,
                ExpenseItemId = dto.ExpenseItemId
            };

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            // Подгружаем навигационные свойства для ответа
            await _context.Entry(transaction).Reference(t => t.ExpenseItem).LoadAsync();
            if (transaction.ExpenseItem != null)
            {
                await _context.Entry(transaction.ExpenseItem).Reference(e => e.Category).LoadAsync();
            }

            return CreatedAtAction(nameof(GetAll), new { id = transaction.Id }, MapToDto(transaction));
        }

        /// <summary>
        /// Обновление существующей транзакции.
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, TransactionUpdateDto dto)
        {
            if (dto.Amount <= 0)
                return BadRequest("Сумма транзакции должна быть больше 0.");

            var transaction = await _context.Transactions
                .Include(t => t.ExpenseItem)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (transaction == null)
                return NotFound("Транзакция не найдена.");

            // Правило: Если текущая статья расхода стала неактивной, запретить ее изменение
            if (transaction.ExpenseItem != null && !transaction.ExpenseItem.IsActive)
            {
                if (transaction.ExpenseItemId != dto.ExpenseItemId)
                {
                    return BadRequest("Статья расхода стала неактивной. Изменение статьи расхода для этой транзакции запрещено.");
                }
            }

            var targetDate = dto.Date.Date;

            // Проверка лимита с учетом изменяемой транзакции
            decimal otherDaySum = await _context.Transactions
                .Where(t => t.Date.Date == targetDate && t.Id != id)
                .SumAsync(t => t.Amount);

            if (otherDaySum + dto.Amount > DailyLimit)
            {
                return BadRequest($"Сумма трат за день превышает {DailyLimit:N0} руб.");
            }

            transaction.Date = targetDate;
            transaction.Amount = dto.Amount;
            transaction.Comment = dto.Comment?.Trim() ?? string.Empty;
            transaction.ExpenseItemId = dto.ExpenseItemId;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var transaction = await _context.Transactions.FindAsync(id);
            if (transaction == null) return NotFound("Транзакция не найдена.");

            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static TransactionResponseDto MapToDto(Transaction t)
        {
            return new TransactionResponseDto
            {
                Id = t.Id,
                Date = t.Date,
                Amount = t.Amount,
                Comment = t.Comment,
                ExpenseItemId = t.ExpenseItemId,
                ExpenseItemName = t.ExpenseItem != null ? t.ExpenseItem.Name : string.Empty,
                CategoryName = t.ExpenseItem?.Category != null ? t.ExpenseItem.Category.Name : string.Empty
            };
        }
    }
}