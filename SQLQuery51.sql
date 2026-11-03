-- 1. D'abord, vérifie si tes fonctions mathématiques existent déjà
SELECT Mot, Categorie FROM Suggestions WHERE Categorie = 'Math';

-- 2. Si elles existent déjà, supprime-les pour les réinsérer proprement
DELETE FROM Suggestions WHERE Categorie = 'Math';

-- 3. Insère toutes les fonctions mathématiques complètes
INSERT INTO Suggestions (Mot, Categorie, Description, Syntaxe, SqueletteCode, EstFonction, Parametres) VALUES
-- Fonctions mathématiques de base
('entier', 'Type', 'variable de type entier', ' : entier', 'entier', 0, ' '),
('reel', 'Type', 'variable de type reel', ' : reel', 'reel', 0, ' '),
('chaine', 'Type', 'variable de type chaine', ' : chaine', 'chaine', 0, ' ')
-- 4. Vérifie que tout est bien inséré
SELECT COUNT(*) as TotalFonctionsMath FROM Suggestions WHERE Categorie = 'Math';