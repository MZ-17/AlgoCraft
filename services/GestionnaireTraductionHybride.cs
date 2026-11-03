using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Models;
using Compilation;

namespace Services
{
    public class GestionnaireTraductionHybride
    {
        private readonly GestionnaireTraduction _traducteurLocal;
        private readonly CacheTraduction _cache;

        public GestionnaireTraductionHybride(string apiKey = null)
        {
            _traducteurLocal = new GestionnaireTraduction();
            _cache = new CacheTraduction();
        }

        public Task<ResultatTraduction> Traduire(string codeAlgo, string langageCible)
        {
            var chrono = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                // Vérifier le cache d'abord
                var cleCache = GenererCleCache(codeAlgo, langageCible);
                if (_cache.Contient(cleCache))
                {
                    return Task.FromResult(new ResultatTraduction
                    {
                        CodeTraduit = _cache.Obtenir(cleCache),
                        Source = "Cache",
                        Reussi = true,
                        Duree = TimeSpan.Zero
                    });
                }

                // Utiliser le traducteur local
                string codeTraduit;
                try
                {
                    codeTraduit = _traducteurLocal.Traduire(codeAlgo, langageCible);
                }
                catch (Exception ex)
                {
                    throw new Exception("Erreur traduction locale: " + ex.Message);
                }

                // Mettre en cache
                _cache.Ajouter(cleCache, codeTraduit);

                chrono.Stop();

                return Task.FromResult(new ResultatTraduction
                {
                    CodeTraduit = codeTraduit,
                    Source = "Local",
                    Reussi = true,
                    Duree = chrono.Elapsed
                });
            }
            catch (Exception ex)
            {
                chrono.Stop();
                return Task.FromResult(new ResultatTraduction
                {
                    CodeTraduit = "// Erreur de traduction: " + ex.Message,
                    Source = "Local",
                    Reussi = false,
                    Duree = chrono.Elapsed,
                    Avertissements = { "Erreur: " + ex.Message }
                });
            }
        }

        private string GenererCleCache(string codeAlgo, string langageCible)
        {
            // Utiliser SHA256 pour éviter les collisions de GetHashCode()
            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(codeAlgo + "|" + langageCible);
                byte[] hash = sha.ComputeHash(bytes);
                return BitConverter.ToString(hash).Replace("-", "").Substring(0, 16) + "_" + langageCible;
            }
        }

        public bool ModeIAActive => false;
    }
}