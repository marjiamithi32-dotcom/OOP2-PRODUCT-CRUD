CREATE DATABASE ProductCRUDDB;
GO

USE ProductCRUDDB;
GO

CREATE TABLE Products
(
    ProductID INT IDENTITY(1,1) PRIMARY KEY,
    ProductName NVARCHAR(100) NOT NULL,
    Category NVARCHAR(60) NOT NULL,
    Price DECIMAL(10,2) NOT NULL,
    Quantity INT NOT NULL
);
GO

INSERT INTO Products (ProductName, Category, Price, Quantity)
VALUES
(N'Notebook', N'Stationery', 80.00, 25),
(N'Pen', N'Stationery', 15.00, 100),
(N'USB Drive', N'Electronics', 650.00, 12);
GO

SELECT * FROM Products;
