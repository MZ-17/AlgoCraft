INSERT INTO Suggestions (Mot, Categorie, Description, Syntaxe, SqueletteCode, EstFonction, Parametres) VALUES
-- Structures
('Algorithme', 'Structure', 'Début d''un algorithme', 'Algorithme NomAlgo', 'Algorithme {0}\nVariables\n\nDebut\n\nFin', 0, NULL),
('Variables', 'Structure', 'Section des variables', 'Variables', 'Variables\n    ', 0, NULL),
('Debut', 'Structure', 'Début du programme', 'Debut', 'Debut\n    ', 0, NULL),

-- Entrée/Sortie
('Ecrire;', 'ES', 'Afficher un message', 'Ecrire("message");', 'Ecrire({0});', 1, 'message'),
('Lire', 'ES', 'Lire une variable', 'Lire(variable)', 'Lire({0})', 1, 'variable'),

-- Structures de contrôle
('Si', 'Contrôle', 'Condition SI', 'Si condition Alors', 'Si {0} Alors\n    \nFinSi', 1, 'condition'),
('Pour', 'Boucle', 'Boucle POUR', 'Pour i allant de  1 à N Faire', 'Pour {0} allant de  {1} à {2} Faire\n    \nFinPour', 1, 'variable,début,fin'),
('Tant', 'Boucle', 'Boucle TANT QUE', 'Tant que condition Faire', 'Tant que {0} Faire\n    \nFinTantQue', 1, 'condition'),
('Repeter', 'Boucle', 'Boucle REPETER', 'Repeter', 'Repeter\n    \nJusqu''a {0}', 1, 'condition'),

-- Fonctions/Procédures
('Procedure', 'Fonction', 'Déclarer une procédure', 'Procedure Nom(param : type)', 'Procedure {0}({1})\nDebutProcedure\n    \nFinProcedure', 1, 'nom,paramètres'),
('Fonction', 'Fonction', 'Déclarer une fonction', 'Fonction Nom(param : type) Retourne type', 'Fonction {0}({1}) Retourne {2}\nDebutFonction\n    \nFinFonction', 1, 'nom,paramètres,type_retour'),

-- Fonctions mathématiques
('Absolu', 'Math', 'Valeur absolue', 'Absolu(x)', 'Absolu({0})', 1, 'x'),
('Racine', 'Math', 'Racine carrée', 'Racine(x)', 'Racine({0})', 1, 'x');