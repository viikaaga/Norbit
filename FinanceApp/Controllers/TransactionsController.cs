
using FinanceApp.Data;
using FinanceApp.DTOs;
using FinanceApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FinanceApp.Controllers
{
    /// <summary>
    /// контроллер для работы с финансовыми транзакциями
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class TransactionsController : ControllerBase
    {
        private readonly FinanceDbContext _context;
        // дневной лимит расходов
        private const decimal DailyLimit = 1_000_000m;
        /// <summary>
        /// получаем контекст базы данных через конструктор
        /// </summary>
        public TransactionsController(FinanceDbContext context)
        {
            _context = context;
        }
        /// <summary>
        /// возвращает список всех транзакций за всё время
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
        /// возвращает список транзакций за выбранный день и формирует дневной отчёт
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
            // считаем общую сумму расходов за день
            decimal totalSum = transactions.Sum(t => t.Amount);
            string color;
            string description;
            // определяем цвет стикера в зависимости от суммы расходов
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
        /// возвращает список транзакций за выбранный месяц
        /// </summary>
        [HttpGet("by-month")]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetByMonth([FromQuery] int year, [FromQuery] int month)
        {
            // проверяем правильность номера месяца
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
        /// создаёт новую транзакцию с проверкой основных правил
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<TransactionResponseDto>> Create(TransactionCreateDto dto)
        {
            // проверяем, что сумма больше нуля
            if (dto.Amount <= 0)
                return BadRequest("Сумма транзакции должна быть положительным числом.");
            var expenseItem = await _context.ExpenseItems.FindAsync(dto.ExpenseItemId);
            if (expenseItem == null)
                return NotFound("Статья расхода не найдена.");
            // нельзя создавать транзакцию с неактивной статьёй расходов
            if (!expenseItem.IsActive)
                return BadRequest("Выбранная статья расхода неактивна. Выберите активную статью.");
            var targetDate = dto.Date.Date;
            // проверяем общую сумму расходов за выбранный день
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
            // добавляем транзакцию в базу данных
            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();
            // загружаем связанные данные для формирования ответа
            await _context.Entry(transaction).Reference(t => t.ExpenseItem).LoadAsync();
            if (transaction.ExpenseItem != null)
            {
                await _context.Entry(transaction.ExpenseItem).Reference(e => e.Category).LoadAsync();
            }
            return CreatedAtAction(nameof(GetAll), new { id = transaction.Id }, MapToDto(transaction));
        }
        /// <summary>
        /// изменяет данные существующей транзакции
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, TransactionUpdateDto dto)
        {
            // проверяем, что сумма больше нуля
            if (dto.Amount <= 0)
                return BadRequest("Сумма транзакции должна быть больше 0.");
            var transaction = await _context.Transactions
                .Include(t => t.ExpenseItem)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (transaction == null)
                return NotFound("Транзакция не найдена.");
            // если старая статья стала неактивной, менять её нельзя
            if (transaction.ExpenseItem != null && !transaction.ExpenseItem.IsActive)
            {
                if (transaction.ExpenseItemId != dto.ExpenseItemId)
                {
                    return BadRequest("Статья расхода стала неактивной. Изменение статьи расхода для этой транзакции запрещено.");
                }
            }
            var targetDate = dto.Date.Date;
            // проверяем лимит расходов за день без учёта текущей транзакции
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
        /// <summary>
        /// удаляет транзакцию по её идентификатору
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var transaction = await _context.Transactions.FindAsync(id);
            if (transaction == null) return NotFound("Транзакция не найдена.");
            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();
            return NoContent();
        }
        /// <summary>
        /// преобразует данные транзакции в объект для ответа api
        /// </summary>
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
