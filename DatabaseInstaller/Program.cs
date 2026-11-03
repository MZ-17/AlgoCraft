using System;
using Microsoft.Data.SqlClient; // .NET 8 : remplace System.Data.SqlClient (même API)
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Configuration;

namespace DatabaseInstaller
{
    class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                Console.WriteLine("Début de l'installation de la base de données AlgoCraft...");

                // Récupérer les paramètres d'installation
                string server = args.Length > 0 ? args[0] : "(local)\\SQLEXPRESS";
                string database = args.Length > 1 ? args[1] : "AlgoCraftDB";
                string username = args.Length > 2 ? args[2] : "sa";
                string password = args.Length > 3 ? args[3] : "";

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string connectionString = string.IsNullOrEmpty(password)
                    ? $"Server={server};Integrated Security=true;Connection Timeout=30;"
                    : $"Server={server};User Id={username};Password={password};Connection Timeout=30;";

                // Créer la base de données
                if (CreateDatabase(connectionString, database))
                {
                    // Exécuter les scripts SQL
                    ExecuteScripts(connectionString, database);

                    MessageBox.Show($"Base de données '{database}' installée avec succès sur le serveur '{server}'!",
                                  "Installation réussie",
                                  MessageBoxButtons.OK,
                                  MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ERREUR lors de l'installation de la base de données:\n{ex.Message}",
                              "Erreur d'installation",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Error);
                Environment.Exit(1);
            }
        }

        private static bool CreateDatabase(string connectionString, string databaseName)
        {
            // Valider le nom de la base pour éviter toute injection SQL dans le DDL
            if (string.IsNullOrWhiteSpace(databaseName) || !Regex.IsMatch(databaseName, @"^[\w\-]+$"))
                throw new ArgumentException("Nom de base de données invalide. Utilisez uniquement lettres, chiffres, tirets et underscores.");

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Requête paramétrée pour vérifier l'existence de la base
                    string checkDb = "SELECT COUNT(*) FROM sys.databases WHERE name = @DatabaseName";
                    using (var checkCmd = new SqlCommand(checkDb, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@DatabaseName", databaseName);
                        int exists = (int)checkCmd.ExecuteScalar();

                        if (exists == 0)
                        {
                            // Nom validé par regex — usage sûr entre crochets
                            string createDb = $"CREATE DATABASE [{databaseName}]";
                            using (var createCmd = new SqlCommand(createDb, connection))
                            {
                                createCmd.ExecuteNonQuery();
                            }
                            Console.WriteLine($"Base de données '{databaseName}' créée avec succès.");
                        }
                        else
                        {
                            Console.WriteLine($"La base de données '{databaseName}' existe déjà.");
                        }
                    }
                    return true;
                }
            }
            catch (SqlException sqlEx)
            {
                if (sqlEx.Message.Contains("already exists"))
                {
                    Console.WriteLine($"La base de données '{databaseName}' existe déjà.");
                    return true;
                }
                throw;
            }
        }

        private static void ExecuteScripts(string connectionString, string databaseName)
        {
            string appPath = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            string scriptPath = Path.Combine(appPath, "Scripts");

            if (!Directory.Exists(scriptPath))
            {
                Console.WriteLine($"Dossier de scripts non trouvé: {scriptPath}");
                return;
            }

            string dbConnectionString = connectionString + $";Database={databaseName};";

            // Exécuter les scripts dans l'ordre
            string[] scriptFiles = Directory.GetFiles(scriptPath, "*.sql");
            Array.Sort(scriptFiles); // Pour l'ordre alphabétique

            foreach (string scriptFile in scriptFiles)
            {
                Console.WriteLine($"Exécution du script: {Path.GetFileName(scriptFile)}");
                ExecuteScriptFile(dbConnectionString, scriptFile);
            }
        }

        private static void ExecuteScriptFile(string connectionString, string scriptFile)
        {
            try
            {
                string script = File.ReadAllText(scriptFile);

                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // Séparer les commandes par "GO"
                    string[] commands = script.Split(new[] { "GO", "go" }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (string command in commands)
                    {
                        string trimmedCommand = command.Trim();
                        if (!string.IsNullOrWhiteSpace(trimmedCommand))
                        {
                            using (var sqlCommand = new SqlCommand(trimmedCommand, connection))
                            {
                                sqlCommand.CommandTimeout = 60; // 60 secondes timeout
                                sqlCommand.ExecuteNonQuery();
                            }
                        }
                    }
                }

                Console.WriteLine($"Script exécuté avec succès: {Path.GetFileName(scriptFile)}");
            }
            catch (Exception ex)
            {
                throw new Exception($"Erreur dans le script {Path.GetFileName(scriptFile)}: {ex.Message}", ex);
            }
        }
    }
}