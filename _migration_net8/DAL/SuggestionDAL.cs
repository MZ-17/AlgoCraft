using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient; // .NET 8 : remplace System.Data.SqlClient (même API)
using System.Configuration;
using Models;
using System.Linq;

namespace DAL
{
    public class SuggestionDAL : ISuggestionDAL
    {
        private string _connectionString;

        public SuggestionDAL()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["AlgoCraftDB"].ConnectionString;
            InitialiserBaseDeDonnees();
        }

        private void InitialiserBaseDeDonnees()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Vérifier si la table existe et la créer avec les données initiales
                    var checkTableQuery = @"
                        IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Suggestions' AND xtype='U')
                        BEGIN
                            CREATE TABLE Suggestions (
                                Id INT PRIMARY KEY IDENTITY(1,1),
                                Mot NVARCHAR(50) NOT NULL,
                                Categorie NVARCHAR(50) NOT NULL,
                                Description NVARCHAR(255) NOT NULL,
                                Syntaxe NVARCHAR(500) NOT NULL,
                                SqueletteCode NVARCHAR(1000) NULL,
                                EstFonction BIT DEFAULT 0,
                                Parametres NVARCHAR(500) NULL
                            );

                            INSERT INTO Suggestions (Mot, Categorie, Description, Syntaxe, SqueletteCode, EstFonction, Parametres) VALUES
                            ('Algorithme', 'Structure', 'Début d''un algorithme', 'Algorithme NomAlgo', 'Algorithme {0}\nVariables\n\nDebut\n\nFin', 0, NULL),
                            ('Variables', 'Structure', 'Section des variables', 'Variables', 'Variables\n    ', 0, NULL),
                            ('Debut', 'Structure', 'Début du programme', 'Debut', 'Debut\n    ', 0, NULL),
                            ('Fin', 'Structure', 'Fin du programme', 'Fin', 'Fin', 0, NULL),
                            ('Structure', 'Structure', 'Déclarer une structure', 'Structure NomStructure', 'Structure {0}\n    champ1 : type1\nFinStructure', 0, NULL),
                            ('FinStructure', 'Structure', 'Fin de structure', 'FinStructure', 'FinStructure', 0, NULL),

                            ('Ecrire', 'ES', 'Afficher un message', 'Ecrire(message)', 'Ecrire({0})', 1, 'message'),
                            ('Lire', 'ES', 'Lire une variable', 'Lire(variable)', 'Lire({0})', 1, 'variable'),

                            ('Si', 'Contrôle', 'Condition SI', 'Si condition Alors', 'Si {0} Alors\n    \nFinSi', 1, 'condition'),
                            ('Alors', 'Contrôle', 'Bloc alors', 'Alors', '', 0, NULL),
                            ('Sinon', 'Contrôle', 'Bloc sinon', 'Sinon', 'Sinon\n    ', 0, NULL),
                            ('FinSi', 'Contrôle', 'Fin condition', 'FinSi', 'FinSi', 0, NULL),

                            ('Pour', 'Boucle', 'Boucle POUR', 'Pour i allant de 1 à N Faire', 'Pour {0} allant de {1} à {2} Faire\n    \nFinPour', 1, 'variable,début,fin'),
                            ('FinPour', 'Boucle', 'Fin boucle POUR', 'FinPour', 'FinPour', 0, NULL),

                            ('Tant', 'Boucle', 'Boucle TANT QUE', 'Tant que condition Faire', 'Tant que {0} Faire\n    \nFinTantQue', 1, 'condition'),
                            ('Faire', 'Boucle', 'Début boucle', 'Faire', '', 0, NULL),
                            ('FinTantQue', 'Boucle', 'Fin boucle TANT QUE', 'FinTantQue', 'FinTantQue', 0, NULL),

                            ('Repeter', 'Boucle', 'Boucle REPETER', 'Repeter', 'Repeter\n    \nJusqua {0}', 1, 'condition'),
                            ('Jusqua', 'Boucle', 'Condition JUSQU''À', 'Jusqua condition', 'Jusqua {0}', 1, 'condition'),

                            ('Procedure', 'Fonction', 'Déclarer une procédure', 'Procedure Nom(param : type)', 'Procedure {0}({1})\nDebutProcedure\n    \nFinProcedure', 1, 'nom,paramètres'),
                            ('Fonction', 'Fonction', 'Déclarer une fonction', 'Fonction Nom(param : type) : type_retour', 'Fonction {0}({1}) : {2}\nDebutFonction\n    \nFinFonction', 1, 'nom,paramètres,type_retour'),
                            ('DebutProcedure', 'Fonction', 'Début procédure', 'DebutProcedure', 'DebutProcedure\n    ', 0, NULL),
                            ('FinProcedure', 'Fonction', 'Fin procédure', 'FinProcedure', 'FinProcedure', 0, NULL),
                            ('DebutFonction', 'Fonction', 'Début fonction', 'DebutFonction', 'DebutFonction\n    ', 0, NULL),
                            ('FinFonction', 'Fonction', 'Fin fonction', 'FinFonction', 'FinFonction', 0, NULL),
                            ('Retourne', 'Fonction', 'Retourner valeur', 'Retourne valeur', 'Retourne {0}', 1, 'valeur'),

                            ('Absolu', 'Math', 'Valeur absolue', 'Absolu(x)', 'Absolu({0})', 1, 'x'),
                            ('Racine', 'Math', 'Racine carrée', 'Racine(x)', 'Racine({0})', 1, 'x'),
                            ('Cos', 'Math', 'Cosinus', 'Cos(x)', 'Cos({0})', 1, 'x'),
                            ('Sin', 'Math', 'Sinus', 'Sin(x)', 'Sin({0})', 1, 'x'),
                            ('Tan', 'Math', 'Tangente', 'Tan(x)', 'Tan({0})', 1, 'x'),
                            ('Maximum', 'Math', 'Maximum de deux valeurs', 'Maximum(a, b)', 'Maximum({0}, {1})', 1, 'a,b'),
                            ('Minimum', 'Math', 'Minimum de deux valeurs', 'Minimum(a, b)', 'Minimum({0}, {1})', 1, 'a,b'),
                            ('Puissance', 'Math', 'Puissance', 'Puissance(x, y)', 'Puissance({0}, {1})', 1, 'x,y'),
                            ('Modulo', 'Math', 'Reste de la division', 'Modulo(a, b)', 'Modulo({0}, {1})', 1, 'a,b'),
                            ('Signe', 'Math', 'Signe d''un nombre', 'Signe(x)', 'Signe({0})', 1, 'x'),

                            ('entier', 'Type', 'Type entier', 'variable : entier', ' : entier', 0, NULL),
                            ('reel', 'Type', 'Type réel', 'variable : reel', ' : reel', 0, NULL),
                            ('chaine', 'Type', 'Type chaîne', 'variable : chaine', ' : chaine', 0, NULL),
                            ('booleen', 'Type', 'Type booléen', 'variable : booleen', ' : booleen', 0, NULL),
                            ('Tableau', 'Type', 'Type Tableau', 'nom : tableau [taille] de type', ' : tableau [{0}] de {1}', 0, NULL),
                            ('<-', 'Opérateur', 'Affectation', 'variable <- valeur', '{0} <- {1}', 0, NULL);
                        END";

                    using (var command = new SqlCommand(checkTableQuery, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                // Fallback vers une base en mémoire si la DB échoue
                System.Diagnostics.Debug.WriteLine($"Erreur initialisation DB: {ex.Message}");
            }
        }

        public List<Suggestion> GetSuggestionsByPrefix(string prefix)
        {
            var suggestions = new List<Suggestion>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var query = @"SELECT Id, Mot, Categorie, Description, Syntaxe, 
                                         SqueletteCode, EstFonction, Parametres 
                                  FROM Suggestions 
                                  WHERE Mot LIKE @Prefix + '%' 
                                  ORDER BY 
                                    CASE 
                                        WHEN Categorie = 'Structure' THEN 1
                                        WHEN Categorie = 'ES' THEN 2
                                        WHEN Categorie = 'Contrôle' THEN 3
                                        WHEN Categorie = 'Boucle' THEN 4
                                        WHEN Categorie = 'Fonction' THEN 5
                                        WHEN Categorie = 'Math' THEN 6
                                        ELSE 7
                                    END, Mot";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Prefix", prefix ?? "");

                        connection.Open();
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                suggestions.Add(new Suggestion
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Mot = reader.GetString(reader.GetOrdinal("Mot")),
                                    Categorie = reader.GetString(reader.GetOrdinal("Categorie")),
                                    Description = reader.GetString(reader.GetOrdinal("Description")),
                                    Syntaxe = reader.GetString(reader.GetOrdinal("Syntaxe")),
                                    SqueletteCode = reader.IsDBNull(reader.GetOrdinal("SqueletteCode")) ? "" : reader.GetString(reader.GetOrdinal("SqueletteCode")),
                                    EstFonction = reader.GetBoolean(reader.GetOrdinal("EstFonction")),
                                    Parametres = reader.IsDBNull(reader.GetOrdinal("Parametres")) ? "" : reader.GetString(reader.GetOrdinal("Parametres"))
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Fallback vers données en mémoire si DB inaccessible
                suggestions = GetSuggestionsEnMemoire(prefix);
                System.Diagnostics.Debug.WriteLine($"Erreur DB: {ex.Message} - Utilisation données mémoire");
            }

            return suggestions;
        }

        public List<Suggestion> GetAllSuggestions()
        {
            var suggestions = new List<Suggestion>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var query = "SELECT * FROM Suggestions ORDER BY Categorie, Mot";

                    using (var command = new SqlCommand(query, connection))
                    {
                        connection.Open();
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                suggestions.Add(new Suggestion
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Mot = reader.GetString(reader.GetOrdinal("Mot")),
                                    Categorie = reader.GetString(reader.GetOrdinal("Categorie")),
                                    Description = reader.GetString(reader.GetOrdinal("Description")),
                                    Syntaxe = reader.GetString(reader.GetOrdinal("Syntaxe")),
                                    SqueletteCode = reader.IsDBNull(reader.GetOrdinal("SqueletteCode")) ? "" : reader.GetString(reader.GetOrdinal("SqueletteCode")),
                                    EstFonction = reader.GetBoolean(reader.GetOrdinal("EstFonction")),
                                    Parametres = reader.IsDBNull(reader.GetOrdinal("Parametres")) ? "" : reader.GetString(reader.GetOrdinal("Parametres"))
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Fallback vers données en mémoire
                suggestions = GetSuggestionsEnMemoire("");
                System.Diagnostics.Debug.WriteLine($"Erreur DB: {ex.Message}");
            }

            return suggestions;
        }

        public void AddSuggestion(Suggestion suggestion)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var query = @"INSERT INTO Suggestions (Mot, Categorie, Description, Syntaxe, SqueletteCode, EstFonction, Parametres)
                                  VALUES (@Mot, @Categorie, @Description, @Syntaxe, @SqueletteCode, @EstFonction, @Parametres)";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Mot", suggestion.Mot);
                        command.Parameters.AddWithValue("@Categorie", suggestion.Categorie);
                        command.Parameters.AddWithValue("@Description", suggestion.Description);
                        command.Parameters.AddWithValue("@Syntaxe", suggestion.Syntaxe);
                        command.Parameters.AddWithValue("@SqueletteCode", (object)suggestion.SqueletteCode ?? DBNull.Value);
                        command.Parameters.AddWithValue("@EstFonction", suggestion.EstFonction);
                        command.Parameters.AddWithValue("@Parametres", (object)suggestion.Parametres ?? DBNull.Value);

                        connection.Open();
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erreur ajout suggestion: {ex.Message}");
            }
        }

        // Méthode de fallback avec données en mémoire
        private List<Suggestion> GetSuggestionsEnMemoire(string prefix)
        {
            var toutesSuggestions = new List<Suggestion>
    {
        new Suggestion("Algorithme", "Structure", "Début d'un algorithme", "Algorithme NomAlgo", "Algorithme {0}\nVariables\n\nDebut\n\nFin", false, ""),
        new Suggestion("Variables", "Structure", "Section des variables", "Variables", "Variables\n    ", false, ""),
        new Suggestion("Debut", "Structure", "Début du programme", "Debut", "Debut\n    ", false, ""),
        new Suggestion("Fin", "Structure", "Fin du programme", "Fin", "Fin", false, ""),
        new Suggestion("Ecrire", "ES", "Afficher un message", "Ecrire(\"message\")", "Ecrire({0})", true, "message"),
        new Suggestion("Lire", "ES", "Lire une variable", "Lire(variable)", "Lire({0})", true, "variable"),
        new Suggestion("Si", "Contrôle", "Condition SI", "Si condition Alors", "Si {0} Alors\n    \nFinSi", true, "condition"),
        new Suggestion("Pour", "Boucle", "Boucle POUR", "Pour i allant de 1 à N Faire", "Pour {0} allant de {1} à {2} Faire\n    \nFinPour", true, "variable,début,fin"),
        new Suggestion("Tant", "Boucle", "Boucle TANT QUE", "Tant que condition Faire", "Tant que {0} Faire\n    \nFinTantQue", true, "condition"),
        new Suggestion("Repeter", "Boucle", "Boucle REPETER", "Repeter", "Repeter\n    \nJusqu'a {0}", true, "condition"),
        new Suggestion("Procedure", "Fonction", "Déclarer une procédure", "Procedure Nom(param : type)", "Procedure {0}({1})\nDebutProcedure\n    \nFinProcedure", true, "nom,paramètres"),
        new Suggestion("Fonction", "Fonction", "Déclarer une fonction", "Fonction Nom(param : type) Retourne type", "Fonction {0}({1}) Retourne {2}\nDebutFonction\n    \nFinFonction", true, "nom,paramètres,type_retour"),
        new Suggestion("Absolu", "Math", "Valeur absolue", "Absolu(x)", "Absolu({0})", true, "x"),
        new Suggestion("Racine", "Math", "Racine carrée", "Racine(x)", "Racine({0})", true, "x"),
        new Suggestion("Cos", "Math", "Cosinus", "Cos(x)", "Cos({0})", true, "x"),
        new Suggestion("Sin", "Math", "Sinus", "Sin(x)", "Sin({0})", true, "x"),
        new Suggestion("Tan", "Math", "Tangente", "Tan(x)", "Tan({0})", true, "x"),
        // 🔥 FONCTIONS MATHÉMATIQUES COMPLÈTES
        new Suggestion("Maximum", "Math", "Maximum de deux valeurs", "Maximum(a, b)", "Maximum({0}, {1})", true, "a,b"),
        new Suggestion("Minimum", "Math", "Minimum de deux valeurs", "Minimum(a, b)", "Minimum({0}, {1})", true, "a,b"),
        new Suggestion("Puissance", "Math", "Puissance", "Puissance(x, y)", "Puissance({0}, {1})", true, "x,y"),
        
        // Nouvelles fonctions
        
        new Suggestion("Modulo", "Math", "Reste de la division", "Modulo(a, b)", "Modulo({0}, {1})", true, "a,b"),

        new Suggestion("entier", "Type", "Variable de type entier", ": entier", " : entier", false, " "),
        new Suggestion("reel", "Type", "Variable de type reel", ": reel", " : reel", false, " "),
        new Suggestion("chaine", "Type", "Variable de type chaine", ": chaine", " : chaine", false, " "),
        new Suggestion("Tableau", "Type", "Variables de type tableau", "Nom tableau: tableau [tailletableau] de typetableau)", " : tableau [tailletableau] de typetableau", false, " "),

        // Dans la méthode GetSuggestionsEnMemoire, ajoutez :
        new Suggestion("Structure", "Structure", "Déclarer une structure", "Structure NomStructure", "Structure {0}\n    champ1 : type1\n    champ2 : type2\nFinStructure", false, "nom"),
        new Suggestion("FinStructure", "Structure", "Fin de structure", "FinStructure", "FinStructure", false, "")
    };

            if (string.IsNullOrEmpty(prefix))
                return toutesSuggestions;

            return toutesSuggestions
                .Where(s => s.Mot.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }
}