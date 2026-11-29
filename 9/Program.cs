using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace Norbit.Tasks.DatabaseAccess
{
    /// <summary>
    /// Модель книги, соответствующая таблице Books в БД.
    /// </summary>
    public class Book
    {
        /// <summary>
        /// Идентификатор книги.
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Название книги.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Идентификатор жанра.
        /// </summary>
        public int GenreId { get; set; }

        /// <summary>
        /// Цена книги.
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Наличие на складе.
        /// </summary>
        public bool InStock { get; set; }

        /// <summary>
        /// Дата добавления записи.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Класс для выполнения CRUD запросов к таблице книг через ADO.NET.
    /// </summary>
    public class AdoNetBookRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Конструктор репозитория ADO.NET.
        /// </summary>
        /// <param name="connectionString">строка подключения к БД.</param>
        public AdoNetBookRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Строка подключения не может быть пустой.", "connectionString");
            }
            _connectionString = connectionString;
        }

        /// <summary>
        /// Добавляет новую книгу в БД и возвращает ее Id.
        /// </summary>
        /// <param name="book">данные новой книги.</param>
        /// <returns>созданный идентификатор книги.</returns>
        public int Create(Book book)
        {
            if (book == null) throw new ArgumentNullException("book");

            const string sql = @"
                INSERT INTO Books (Title, GenreId, Price, InStock, CreatedAt)
                VALUES (@Title, @GenreId, @Price, @InStock, @CreatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@Title", SqlDbType.NVarChar, 200).Value = book.Title;
                command.Parameters.Add("@GenreId", SqlDbType.Int).Value = book.GenreId;
                command.Parameters.Add("@Price", SqlDbType.Decimal).Value = book.Price;
                command.Parameters.Add("@InStock", SqlDbType.Bit).Value = book.InStock;
                command.Parameters.Add("@CreatedAt", SqlDbType.DateTime).Value = book.CreatedAt;

                connection.Open();
                return (int)command.ExecuteScalar();
            }
        }

        /// <summary>
        /// Получает список всех книг из БД.
        /// </summary>
        /// <returns>список книг.</returns>
        public List<Book> GetAll()
        {
            const string sql = "SELECT BookId, Title, GenreId, Price, InStock, CreatedAt FROM Books";
            List<Book> books = new List<Book>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        books.Add(new Book
                        {
                            BookId = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            GenreId = reader.GetInt32(2),
                            Price = reader.GetDecimal(3),
                            InStock = reader.GetBoolean(4),
                            CreatedAt = reader.GetDateTime(5)
                        });
                    }
                }
            }

            return books;
        }

        /// <summary>
        /// Обновляет цену и наличие книги по ее идентификатору.
        /// </summary>
        /// <param name="bookId">ид книги.</param>
        /// <param name="newPrice">новая цена.</param>
        /// <param name="inStock">наличие.</param>
        public void Update(int bookId, decimal newPrice, bool inStock)
        {
            const string sql = "UPDATE Books SET Price = @Price, InStock = @InStock WHERE BookId = @BookId";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;
                command.Parameters.Add("@Price", SqlDbType.Decimal).Value = newPrice;
                command.Parameters.Add("@InStock", SqlDbType.Bit).Value = inStock;

                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Удаляет книгу по идентификатору.
        /// </summary>
        /// <param name="bookId">ид удаляемой книги.</param>
        public void Delete(int bookId)
        {
            const string sql = "DELETE FROM Books WHERE BookId = @BookId";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;

                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// Контекст базы данных для работы через Entity Framework.
    /// </summary>
    public class BookStoreContext : DbContext
    {
        private readonly string _connectionString;

        /// <summary>
        /// Конструктор контекста БД.
        /// </summary>
        /// <param name="connectionString">строка подключения из конфига.</param>
        public BookStoreContext(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Таблица книг.
        /// </summary>
        public DbSet<Book> Books { get; set; }

        /// <summary>
        /// Настройка подключения к SQL Server.
        /// </summary>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(_connectionString);
            }
        }

        /// <summary>
        /// Настройка сопоставления таблицы и полей через Fluent API.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Book>(entity =>
            {
                entity.ToTable("Books");
                entity.HasKey(b => b.BookId);
                entity.Property(b => b.Title).IsRequired().HasMaxLength(200);
                entity.Property(b => b.Price).HasColumnType("decimal(10,2)");
            });
        }
    }

    /// <summary>
    /// Класс для выполнения CRUD операций через Entity Framework.
    /// </summary>
    public class EfBookRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Конструктор репозитория Entity Framework.
        /// </summary>
        /// <param name="connectionString">строка подключения к БД.</param>
        public EfBookRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new ArgumentException("Строка подключения не может быть пустой.", "connectionString");
            }
            _connectionString = connectionString;
        }

        /// <summary>
        /// Добавляет новую книгу через Entity Framework.
        /// </summary>
        /// <param name="book">объект книги.</param>
        /// <returns>ид добавленной книги.</returns>
        public int Create(Book book)
        {
            if (book == null) throw new ArgumentNullException("book");

            using (BookStoreContext db = new BookStoreContext(_connectionString))
            {
                db.Books.Add(book);
                db.SaveChanges();
                return book.BookId;
            }
        }

        /// <summary>
        /// Возвращает список всех книг.
        /// </summary>
        /// <returns>список книг из таблицы.</returns>
        public List<Book> GetAll()
        {
            using (BookStoreContext db = new BookStoreContext(_connectionString))
            {
                return db.Books.AsNoTracking().ToList();
            }
        }

        /// <summary>
        /// Обновляет цену и наличие книги.
        /// </summary>
        /// <param name="bookId">ид книги.</param>
        /// <param name="newPrice">новая цена.</param>
        /// <param name="inStock">наличие.</param>
        public void Update(int bookId, decimal newPrice, bool inStock)
        {
            using (BookStoreContext db = new BookStoreContext(_connectionString))
            {
                Book book = db.Books.FirstOrDefault(b => b.BookId == bookId);
                if (book != null)
                {
                    book.Price = newPrice;
                    book.InStock = inStock;
                    db.SaveChanges();
                }
            }
        }

        /// <summary>
        /// Удаляет книгу из БД по ее ид.
        /// </summary>
        /// <param name="bookId">ид книги.</param>
        public void Delete(int bookId)
        {
            using (BookStoreContext db = new BookStoreContext(_connectionString))
            {
                Book book = db.Books.FirstOrDefault(b => b.BookId == bookId);
                if (book != null)
                {
                    db.Books.Remove(book);
                    db.SaveChanges();
                }
            }
        }
    }

    /// <summary>
    /// Основной класс консольной утилиты.
    /// </summary>
    public class Program
    {
        /// <summary>
        /// Точка входа в программу.
        /// </summary>
        public static void Main()
        {
            // Получаем строку подключения из конфигурационного файла App.config
            string connectionString = ConfigurationManager.ConnectionStrings["BookStoreConnection"].ConnectionString;

            Console.WriteLine("Работа через ADO.NET:");
            AdoNetBookRepository adoRepo = new AdoNetBookRepository(connectionString);

            int adoBookId = adoRepo.Create(new Book
            {
                Title = "CLR via C#",
                GenreId = 3,
                Price = 2100.00m,
                InStock = true,
                CreatedAt = DateTime.Now
            });
            Console.WriteLine("Добавлена книга с Id: " + adoBookId);

            adoRepo.Update(adoBookId, 1950.00m, true);
            Console.WriteLine("Цена книги обновлена.");

            List<Book> adoBooks = adoRepo.GetAll();
            Console.WriteLine("Всего книг в базе: " + adoBooks.Count);

            adoRepo.Delete(adoBookId);
            Console.WriteLine("Тестовая книга удалена.\n");

            Console.WriteLine("Работа через Entity Framework:");
            EfBookRepository efRepo = new EfBookRepository(connectionString);

            int efBookId = efRepo.Create(new Book
            {
                Title = "Паттерны проектирования",
                GenreId = 3,
                Price = 1800.00m,
                InStock = true,
                CreatedAt = DateTime.Now
            });
            Console.WriteLine("Добавлена книга через EF с Id: " + efBookId);

            efRepo.Update(efBookId, 1700.00m, false);
            Console.WriteLine("Данные книги обновлены через EF.");

            List<Book> efBooks = efRepo.GetAll();
            foreach (Book b in efBooks)
            {
                Console.WriteLine(string.Format("{0}. {1} - {2} руб.", b.BookId, b.Title, b.Price));
            }

            efRepo.Delete(efBookId);
            Console.WriteLine("Тестовая книга удалена через EF.");
        }
    }
}
