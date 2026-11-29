CREATE DATABASE BookStoreDb;
GO

USE BookStoreDb;
GO

-- Таблица жанров
CREATE TABLE Genres (
    GenreId INT PRIMARY KEY IDENTITY(1,1),
    GenreName NVARCHAR(100) NOT NULL
);

-- Таблица авторов
CREATE TABLE Authors (
    AuthorId INT PRIMARY KEY IDENTITY(1,1),
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    BirthDate DATE NULL
);

-- Таблица книг (связь 1:N с жанрами)
CREATE TABLE Books (
    BookId INT PRIMARY KEY IDENTITY(1,1),
    Title NVARCHAR(200) NOT NULL,
    GenreId INT NOT NULL FOREIGN KEY REFERENCES Genres(GenreId),
    Price DECIMAL(10, 2) NOT NULL,
    InStock BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
);

-- Промежуточная таблица для связи N:N между книгами и авторами
CREATE TABLE BookAuthors (
    BookId INT NOT NULL FOREIGN KEY REFERENCES Books(BookId),
    AuthorId INT NOT NULL FOREIGN KEY REFERENCES Authors(AuthorId),
    PRIMARY KEY (BookId, AuthorId)
);

-- Таблица покупателей
CREATE TABLE Customers (
    CustomerId INT PRIMARY KEY IDENTITY(1,1),
    FullName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(100) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    RegisteredAt DATETIME NOT NULL DEFAULT GETDATE()
);

-- Таблица заказов
CREATE TABLE Orders (
    OrderId UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CustomerId INT NOT NULL FOREIGN KEY REFERENCES Customers(CustomerId),
    BookId INT NOT NULL FOREIGN KEY REFERENCES Books(BookId),
    Quantity INT NOT NULL,
    TotalAmount DECIMAL(10, 2) NOT NULL,
    OrderDate DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- Уникальный индекс по почте покупателя
CREATE UNIQUE INDEX IX_Customers_Email ON Customers(Email);
GO

-- Заполнение таблиц данными
INSERT INTO Genres (GenreName) VALUES
(N'Фантастика'),
(N'Детектив'),
(N'Программирование'),
(N'Поэзия');

INSERT INTO Authors (FirstName, LastName, BirthDate) VALUES
(N'Айзек', N'Азимов', '1920-01-02'),
(N'Агата', N'Кристи', '1890-09-15'),
(N'Роберт', N'Мартин', '1952-12-05'),
(N'Эндрю', N'Хант', '1964-01-01');

INSERT INTO Books (Title, GenreId, Price, InStock, CreatedAt) VALUES
(N'Основание', 1, 750.00, 1, '2026-01-10 10:00:00'),
(N'Я, робот', 1, 620.50, 1, '2026-01-12 12:30:00'),
(N'Убийство в Восточном экспрессе', 2, 540.00, 1, '2026-01-15 15:00:00'),
(N'Чистый код', 3, 1450.00, 1, '2026-01-20 09:15:00'),
(N'Программист-прагматик', 3, 1600.00, 0, '2026-01-25 18:00:00');

INSERT INTO BookAuthors (BookId, AuthorId) VALUES
(1, 1),
(2, 1),
(3, 2),
(4, 3),
(5, 3),
(5, 4);

INSERT INTO Customers (FullName, Email, IsActive, RegisteredAt) VALUES
(N'Иванов Иван', 'ivanov@mail.ru', 1, '2026-01-05 11:00:00'),
(N'Петрова Анна', 'petrova@yandex.ru', 1, '2026-01-08 14:20:00'),
(N'Сидоров Алексей', 'sidorov@gmail.com', 1, '2026-01-19 16:45:00');

INSERT INTO Orders (OrderId, CustomerId, BookId, Quantity, TotalAmount, OrderDate) VALUES
(NEWID(), 1, 1, 2, 1500.00, '2026-02-01 13:10:00'),
(NEWID(), 1, 4, 1, 1450.00, '2026-02-03 17:00:00'),
(NEWID(), 2, 3, 1, 540.00, '2026-02-05 10:30:00');
GO

-- Выборка с фильтрацией и сортировкой
SELECT BookId, Title, Price, CreatedAt
FROM Books
WHERE InStock = 1 AND Price > 600.00
ORDER BY Price DESC, Title ASC;

-- Обновление данных
UPDATE Books
SET Price = Price * 1.10
WHERE GenreId = 1;

-- Удаление данных
DELETE FROM Customers
WHERE Email = 'sidorov@gmail.com';

-- Выборка с группировкой
SELECT 
    GenreId,
    COUNT(*) AS BooksCount,
    AVG(Price) AS AveragePrice,
    SUM(Price) AS TotalPrice
FROM Books
GROUP BY GenreId;

-- Пересечение таблиц
SELECT 
    o.OrderId,
    c.FullName AS CustomerName,
    b.Title AS BookTitle,
    o.Quantity,
    o.TotalAmount,
    o.OrderDate
FROM Orders o
INNER JOIN Customers c ON o.CustomerId = c.CustomerId
INNER JOIN Books b ON o.BookId = b.BookId;

-- Левое соединение
SELECT 
    c.FullName,
    c.Email,
    o.OrderId,
    o.TotalAmount
FROM Customers c
LEFT JOIN Orders o ON c.CustomerId = o.CustomerId;

-- Правое соединение
SELECT 
    b.Title,
    g.GenreName
FROM Books b
RIGHT JOIN Genres g ON b.GenreId = g.GenreId;
