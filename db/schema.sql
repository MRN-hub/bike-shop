/* =====================================================================
   УП.02.01. Продажа велосипедов (КОД 09.02.07-2-2026, вариант 2)
   СУБД: Microsoft SQL Server 2019+
   Скрипт создаёт базу данных BikeShopDb, таблицы (3НФ, ссылочная
   целостность) и заполняет их тестовыми данными.
   ===================================================================== */

IF DB_ID(N'BikeShopDb') IS NULL
    CREATE DATABASE BikeShopDb;
GO

USE BikeShopDb;
GO

/* ---------- Удаление таблиц (для повторного запуска скрипта) ---------- */
IF OBJECT_ID(N'dbo.OrderItems',    N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders',        N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Products',      N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Users',         N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Roles',         N'U') IS NOT NULL DROP TABLE dbo.Roles;
IF OBJECT_ID(N'dbo.Categories',    N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Manufacturers', N'U') IS NOT NULL DROP TABLE dbo.Manufacturers;
IF OBJECT_ID(N'dbo.Suppliers',     N'U') IS NOT NULL DROP TABLE dbo.Suppliers;
IF OBJECT_ID(N'dbo.Units',         N'U') IS NOT NULL DROP TABLE dbo.Units;
IF OBJECT_ID(N'dbo.OrderStatuses', N'U') IS NOT NULL DROP TABLE dbo.OrderStatuses;
IF OBJECT_ID(N'dbo.PickupPoints',  N'U') IS NOT NULL DROP TABLE dbo.PickupPoints;
GO

/* ---------- Справочники ---------- */
CREATE TABLE dbo.Roles
(
    RoleId   INT IDENTITY(1,1) CONSTRAINT PK_Roles PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL CONSTRAINT UQ_Roles_RoleName UNIQUE
);

CREATE TABLE dbo.Categories
(
    CategoryId   INT IDENTITY(1,1) CONSTRAINT PK_Categories PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Categories_CategoryName UNIQUE
);

CREATE TABLE dbo.Manufacturers
(
    ManufacturerId   INT IDENTITY(1,1) CONSTRAINT PK_Manufacturers PRIMARY KEY,
    ManufacturerName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Manufacturers_ManufacturerName UNIQUE
);

CREATE TABLE dbo.Suppliers
(
    SupplierId   INT IDENTITY(1,1) CONSTRAINT PK_Suppliers PRIMARY KEY,
    SupplierName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Suppliers_SupplierName UNIQUE
);

CREATE TABLE dbo.Units
(
    UnitId   INT IDENTITY(1,1) CONSTRAINT PK_Units PRIMARY KEY,
    UnitName NVARCHAR(20) NOT NULL CONSTRAINT UQ_Units_UnitName UNIQUE
);

CREATE TABLE dbo.OrderStatuses
(
    StatusId   INT IDENTITY(1,1) CONSTRAINT PK_OrderStatuses PRIMARY KEY,
    StatusName NVARCHAR(50) NOT NULL CONSTRAINT UQ_OrderStatuses_StatusName UNIQUE
);

CREATE TABLE dbo.PickupPoints
(
    PickupPointId INT IDENTITY(1,1) CONSTRAINT PK_PickupPoints PRIMARY KEY,
    Address       NVARCHAR(200) NOT NULL CONSTRAINT UQ_PickupPoints_Address UNIQUE
);

/* ---------- Пользователи ---------- */
CREATE TABLE dbo.Users
(
    UserId     INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    Surname    NVARCHAR(50)  NOT NULL,
    FirstName  NVARCHAR(50)  NOT NULL,
    Patronymic NVARCHAR(50)  NULL,
    Login      NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
    Password   NVARCHAR(100) NOT NULL,
    RoleId     INT           NOT NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (RoleId)
);

/* ---------- Товары ---------- */
/* ProductId не IDENTITY: по заданию приложение вычисляет «максимальный ID + 1». */
CREATE TABLE dbo.Products
(
    ProductId       INT           NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Article         NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Products_Article UNIQUE,
    ProductName     NVARCHAR(150) NOT NULL,
    CategoryId      INT           NOT NULL,
    ManufacturerId  INT           NOT NULL,
    SupplierId      INT           NOT NULL,
    UnitId          INT           NOT NULL,
    Price           DECIMAL(10,2) NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    DiscountPercent INT           NOT NULL CONSTRAINT DF_Products_Discount DEFAULT (0),
    StockQuantity   INT           NOT NULL CONSTRAINT DF_Products_Stock DEFAULT (0),
    Description     NVARCHAR(1000) NULL,
    ImagePath       NVARCHAR(260) NULL,
    CONSTRAINT CK_Products_Discount CHECK (DiscountPercent BETWEEN 0 AND 100),
    CONSTRAINT CK_Products_Stock    CHECK (StockQuantity >= 0),
    CONSTRAINT FK_Products_Categories    FOREIGN KEY (CategoryId)     REFERENCES dbo.Categories (CategoryId),
    CONSTRAINT FK_Products_Manufacturers FOREIGN KEY (ManufacturerId) REFERENCES dbo.Manufacturers (ManufacturerId),
    CONSTRAINT FK_Products_Suppliers     FOREIGN KEY (SupplierId)     REFERENCES dbo.Suppliers (SupplierId),
    CONSTRAINT FK_Products_Units         FOREIGN KEY (UnitId)         REFERENCES dbo.Units (UnitId)
);

/* ---------- Заказы ---------- */
CREATE TABLE dbo.Orders
(
    OrderId       INT IDENTITY(1,1) CONSTRAINT PK_Orders PRIMARY KEY,
    OrderDate     DATE NOT NULL,
    DeliveryDate  DATE NULL,
    StatusId      INT  NOT NULL,
    PickupPointId INT  NOT NULL,
    UserId        INT  NULL,
    CONSTRAINT CK_Orders_Dates CHECK (DeliveryDate IS NULL OR DeliveryDate >= OrderDate),
    CONSTRAINT FK_Orders_OrderStatuses FOREIGN KEY (StatusId)      REFERENCES dbo.OrderStatuses (StatusId),
    CONSTRAINT FK_Orders_PickupPoints  FOREIGN KEY (PickupPointId) REFERENCES dbo.PickupPoints (PickupPointId),
    CONSTRAINT FK_Orders_Users         FOREIGN KEY (UserId)        REFERENCES dbo.Users (UserId)
);

/* Состав заказа: связь «многие ко многим» между заказами и товарами. */
CREATE TABLE dbo.OrderItems
(
    OrderId   INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity  INT NOT NULL CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId),
    CONSTRAINT FK_OrderItems_Orders   FOREIGN KEY (OrderId)   REFERENCES dbo.Orders (OrderId) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products (ProductId)
);
GO

/* =====================  ТЕСТОВЫЕ ДАННЫЕ  ===================== */

INSERT INTO dbo.Roles (RoleName) VALUES
    (N'Администратор'),
    (N'Менеджер'),
    (N'Авторизированный клиент');

INSERT INTO dbo.Users (Surname, FirstName, Patronymic, Login, Password, RoleId) VALUES
    (N'Иванов',   N'Пётр',    N'Сергеевич',    N'admin',    N'admin123',   1),
    (N'Смирнова', N'Анна',    N'Викторовна',   N'manager',  N'manager123', 2),
    (N'Кузнецов', N'Дмитрий', N'Олегович',     N'client1',  N'client123',  3),
    (N'Попова',   N'Елена',   N'Андреевна',    N'client2',  N'client123',  3);

INSERT INTO dbo.Categories (CategoryName) VALUES
    (N'Горные велосипеды'),
    (N'Шоссейные велосипеды'),
    (N'Городские велосипеды'),
    (N'Детские велосипеды'),
    (N'Электровелосипеды'),
    (N'Аксессуары'),
    (N'Запчасти');

INSERT INTO dbo.Manufacturers (ManufacturerName) VALUES
    (N'Stels'), (N'Forward'), (N'Format'), (N'Merida'), (N'Shimano'), (N'Cyclone');

INSERT INTO dbo.Suppliers (SupplierName) VALUES
    (N'ООО «ВелоОпт»'),
    (N'ООО «Спорт-Снаб»'),
    (N'ИП Орлов А. Н.'),
    (N'ООО «ТрекДистрибьюшн»');

INSERT INTO dbo.Units (UnitName) VALUES (N'шт.'), (N'пара'), (N'компл.');

INSERT INTO dbo.OrderStatuses (StatusName) VALUES
    (N'Новый'), (N'В обработке'), (N'Готов к выдаче'), (N'Выдан'), (N'Отменён');

INSERT INTO dbo.PickupPoints (Address) VALUES
    (N'г. Москва, ул. Ленина, д. 12'),
    (N'г. Москва, пр-т Мира, д. 45'),
    (N'г. Москва, ул. Садовая, д. 7'),
    (N'г. Москва, ул. Новая, д. 3, стр. 1'),
    (N'г. Москва, Каширское шоссе, д. 90');

/* Изображения не заданы (ImagePath = NULL): приложение покажет picture.png. */
INSERT INTO dbo.Products
    (ProductId, Article, ProductName, CategoryId, ManufacturerId, SupplierId, UnitId,
     Price, DiscountPercent, StockQuantity, Description)
VALUES
    (1,  N'BK-0001', N'Горный велосипед Stels Navigator 700',   1, 1, 1, 1, 24990.00,  5, 12, N'Алюминиевая рама, 21 скорость, дисковые тормоза, колёса 27,5".'),
    (2,  N'BK-0002', N'Горный велосипед Format 1413',           1, 3, 2, 1, 41500.00, 16,  6, N'Рама 29", вилка с блокировкой, 24 скорости, гидравлические тормоза.'),
    (3,  N'BK-0003', N'Шоссейный велосипед Merida Scultura',    2, 4, 4, 1, 98900.00, 20,  3, N'Карбоновая рама, 22 скорости, облегчённые колёса для скоростных трасс.'),
    (4,  N'BK-0004', N'Шоссейный велосипед Forward Sporting',   2, 2, 1, 1, 36700.00,  0,  0, N'Стальная рама, 14 скоростей, дропы, подходит для тренировок.'),
    (5,  N'BK-0005', N'Городской велосипед Stels Pilot 710',    3, 1, 2, 1, 18400.00, 12, 15, N'Комфортная посадка, багажник и крылья в комплекте, 7 скоростей.'),
    (6,  N'BK-0006', N'Городской велосипед Forward Valencia',   3, 2, 3, 1, 21200.00,  0,  9, N'Низкая рама, корзина, динамо-втулка, 3 скорости.'),
    (7,  N'BK-0007', N'Детский велосипед Cyclone Kid 16',       4, 6, 3, 1,  8900.00, 10, 20, N'Для детей 4–6 лет, страховочные колёса и защита цепи.'),
    (8,  N'BK-0008', N'Детский велосипед Format Kids 20',       4, 3, 1, 1, 12300.00, 25,  7, N'Для детей 6–9 лет, 6 скоростей, ручной и ножной тормоз.'),
    (9,  N'BK-0009', N'Электровелосипед Forward Transit E',     5, 2, 4, 1, 87500.00, 15,  4, N'Мотор-колесо 350 Вт, запас хода до 60 км, съёмный аккумулятор.'),
    (10, N'BK-0010', N'Шлем велосипедный Cyclone Safe',         6, 6, 3, 1,  2400.00,  0, 40, N'Регулируемая посадка, вентиляционные отверстия, размер M.'),
    (11, N'BK-0011', N'Комплект велозамка и фонарей',           6, 6, 2, 3,  1850.00, 19, 25, N'Тросовый замок с кодом и комплект передний/задний фонарь.'),
    (12, N'BK-0012', N'Педали Shimano PD-M520',                 7, 5, 4, 2,  3900.00,  0,  0, N'Контактные педали SPD, алюминиевый корпус, пара.'),
    (13, N'BK-0013', N'Цепь Shimano CN-HG40',                   7, 5, 4, 1,   950.00, 11, 32, N'Цепь на 6–8 скоростей, длина 116 звеньев.'),
    (14, N'BK-0014', N'Покрышка Merida Commuter 26"',           7, 4, 1, 1,  1450.00, 30, 18, N'Универсальная покрышка с защитой от проколов.');

INSERT INTO dbo.Orders (OrderDate, DeliveryDate, StatusId, PickupPointId, UserId) VALUES
    ('2026-11-02', '2026-11-05', 4, 1, 3),
    ('2026-11-10', NULL,         2, 2, 4),
    ('2026-11-18', NULL,         3, 3, 3),
    ('2026-11-25', NULL,         1, 4, 4),
    ('2026-12-01', '2026-12-04', 4, 5, 3),
    ('2026-12-05', NULL,         5, 1, 4);

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity) VALUES
    (1, 1, 1), (1, 10, 1),
    (2, 5, 1),
    (3, 2, 1), (3, 11, 2),
    (4, 7, 1),
    (5, 9, 1), (5, 13, 2),
    (6, 8, 1);
GO
