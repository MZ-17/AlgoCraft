-- Creation des tables pour AlgoCraft

-- Table des utilisateurs
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Users' AND xtype='U')
BEGIN
    CREATE TABLE Users (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Username NVARCHAR(50) NOT NULL UNIQUE,
        Email NVARCHAR(100) NOT NULL,
        PasswordHash NVARCHAR(255) NOT NULL,
        CreatedDate DATETIME2 DEFAULT GETDATE(),
        IsActive BIT DEFAULT 1
    );
    PRINT 'Table Users creee avec succes';
END
ELSE
    PRINT 'Table Users existe deja';

-- Table des projets
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Projects' AND xtype='U')
BEGIN
    CREATE TABLE Projects (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500),
        Code NVARCHAR(MAX),
        CreatedDate DATETIME2 DEFAULT GETDATE(),
        ModifiedDate DATETIME2 DEFAULT GETDATE(),
        UserId INT FOREIGN KEY REFERENCES Users(Id),
        IsPublic BIT DEFAULT 0
    );
    PRINT 'Table Projects creee avec succes';
END
ELSE
    PRINT 'Table Projects existe deja';

-- Table des algorithmes
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Algorithms' AND xtype='U')
BEGIN
    CREATE TABLE Algorithms (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(100) NOT NULL,
        Category NVARCHAR(50),
        Complexity NVARCHAR(20),
        ImplementationCode NVARCHAR(MAX),
        ProjectId INT FOREIGN KEY REFERENCES Projects(Id) ON DELETE CASCADE
    );
    PRINT 'Table Algorithms creee avec succes';
END
ELSE
    PRINT 'Table Algorithms existe deja';
GO
