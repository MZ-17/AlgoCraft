CREATE TABLE Suggestions (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Mot NVARCHAR(50),
    Type NVARCHAR(20) -- Exemple : 'MotCle', 'Variable', 'Fonction', 'Procedure'
);
