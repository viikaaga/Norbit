using FinanceApp.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Data
{
    /// <summary>
    /// Контекст базы данных личных финансов.
    /// </summary>
    public class FinanceDbContext : DbContext
    {
        public FinanceDbContext(DbContextOptions<FinanceDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<ExpenseItem> ExpenseItems => Set<ExpenseItem>();
        public DbSet<Transaction> Transactions => Set<Transaction>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Category>()
                .Property(c => c.MonthlyBudget)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Transaction>()
                .Property(t => t.Amount)
                .HasColumnType("decimal(18,2)");

            // Заполняем начальными данными для быстрого старта
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Продукты", MonthlyBudget = 25000, IsActive = true },
                new Category { Id = 2, Name = "Транспорт", MonthlyBudget = 5000, IsActive = true },
                new Category { Id = 3, Name = "Развлечения", MonthlyBudget = 10000, IsActive = true }
            );

            modelBuilder.Entity<ExpenseItem>().HasData(
                new ExpenseItem { Id = 1, Name = "Супермаркет", CategoryId = 1, IsActive = true },
                new ExpenseItem { Id = 2, Name = "Обед в столовой", CategoryId = 1, IsActive = true },
                new ExpenseItem { Id = 3, Name = "Метро / Автобус", CategoryId = 2, IsActive = true },
                new ExpenseItem { Id = 4, Name = "Такси", CategoryId = 2, IsActive = true },
                new ExpenseItem { Id = 5, Name = "Кинотеатр", CategoryId = 3, IsActive = false } // архивный
            );
        }
    }
}