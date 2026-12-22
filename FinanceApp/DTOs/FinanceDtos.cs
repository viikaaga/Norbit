using System;
using System.Collections.Generic;

namespace FinanceApp.DTOs
{
    public class CategoryDto
    {
        public string Name { get; set; } = string.Empty;
        public decimal MonthlyBudget { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class ExpenseItemDto
    {
        public string Name { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public bool IsActive { get; set; } = true;
    }
public class ExpenseItemResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
    public class TransactionCreateDto
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Comment { get; set; } = string.Empty;
        public int ExpenseItemId { get; set; }
    }

    public class TransactionUpdateDto
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Comment { get; set; } = string.Empty;
        public int ExpenseItemId { get; set; }
    }

    public class DailyReportDto
    {
        public DateTime Date { get; set; }
        public decimal TotalAmount { get; set; }
        public string StickerColor { get; set; } = string.Empty; // Green, Yellow, Red
        public string StickerDescription { get; set; } = string.Empty;
        public List<TransactionResponseDto> Transactions { get; set; } = new();
    }

    public class TransactionResponseDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Comment { get; set; } = string.Empty;
        public int ExpenseItemId { get; set; }
        public string ExpenseItemName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
    }
}