using System;
using System.Collections.Generic;

namespace FinanceApp.Models
{
    /// <summary>
    /// Категория расходов (например, Продукты, Транспорт).
    /// </summary>
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal MonthlyBudget { get; set; }
        public bool IsActive { get; set; } = true;

        public List<ExpenseItem> ExpenseItems { get; set; } = new();
    }

    /// <summary>
    /// Статья расходов внутри категории (например, Обед в столовой).
    /// </summary>
    public class ExpenseItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
        public bool IsActive { get; set; } = true;

        public List<Transaction> Transactions { get; set; } = new();
    }

    /// <summary>
    /// Факт совершения траты (транзакция).
    /// </summary>
    public class Transaction
    {
        public int Id { get; set; }
        public DateTime Date { get; set; } // дата без учета времени
        public decimal Amount { get; set; }
        public string Comment { get; set; } = string.Empty;

        public int ExpenseItemId { get; set; }
        public ExpenseItem? ExpenseItem { get; set; }
    }
}