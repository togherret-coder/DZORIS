IF DB_ID(N'OrisDb') IS NULL
    CREATE DATABASE OrisDb;
GO
USE OrisDb;
GO
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Email NVARCHAR(255) NOT NULL,
        Age INT NOT NULL
    );
    INSERT INTO dbo.Users (Name, Email, Age)
    VALUES (N'Alex', N'alex@example.com', 20),
           (N'Maria', N'maria@example.com', 21),
           (N'Ivan', N'ivan@example.com', 19);
END;
GO
IF COL_LENGTH(N'dbo.Users', N'Age') IS NULL
    ALTER TABLE dbo.Users ADD Age INT NOT NULL CONSTRAINT DF_Users_Age DEFAULT (0) WITH VALUES;
GO
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Price DECIMAL(10,2) NOT NULL
    );
    INSERT INTO dbo.Products (Name, Price)
    VALUES (N'Notebook', 150.00), (N'Pencil', 25.50);
END;
GO
SELECT Id, Name, Email, Age FROM dbo.Users;
SELECT Id, Name, Price FROM dbo.Products;
