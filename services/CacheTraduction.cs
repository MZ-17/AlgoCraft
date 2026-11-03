using System;
using System.Collections.Generic;
using System.Linq;

namespace Services
{
    public class CacheTraduction
    {
        private readonly Dictionary<string, CacheItem> _cache = new Dictionary<string, CacheItem>();
        private readonly int _tailleMax = 100;
        private readonly TimeSpan _dureeExpiration = TimeSpan.FromHours(1);

        public bool Contient(string cle)
        {
            NettoyerCache();
            return _cache.ContainsKey(cle) && _cache[cle].EstValide;
        }

        public string Obtenir(string cle)
        {
            if (_cache.TryGetValue(cle, out var item) && item.EstValide)
                return item.Valeur;
            return null;
        }

        public void Ajouter(string cle, string valeur)
        {
            NettoyerCache();

            if (_cache.Count >= _tailleMax)
            {
                var plusAncien = _cache.OrderBy(x => x.Value.DateCreation).First();
                _cache.Remove(plusAncien.Key);
            }

            _cache[cle] = new CacheItem(valeur, _dureeExpiration);
        }

        public void Vider()
        {
            _cache.Clear();
        }

        public int GetNombreEntrees()
        {
            NettoyerCache();
            return _cache.Count;
        }

        private void NettoyerCache()
        {
            var aSupprimer = _cache.Where(x => !x.Value.EstValide).Select(x => x.Key).ToList();
            foreach (var cle in aSupprimer)
            {
                _cache.Remove(cle);
            }
        }

        private class CacheItem
        {
            public string Valeur { get; }
            public DateTime DateCreation { get; }
            public TimeSpan DureeExpiration { get; }

            public bool EstValide => DateTime.Now - DateCreation < DureeExpiration;

            public CacheItem(string valeur, TimeSpan dureeExpiration)
            {
                Valeur = valeur;
                DateCreation = DateTime.Now;
                DureeExpiration = dureeExpiration;
            }
        }
    }
}