namespace AlgoCraft_version_2._0
{
    /// <summary>
    /// Langue de l'interface, lue par le fichier partagé ExemplesIntegres.cs (projet Windows).
    /// La version Windows a sa propre classe Libelles, bien plus complète ; ici seul ce réglage est nécessaire.
    /// </summary>
    public static class Libelles
    {
        public static bool Anglais { get; set; }
        public static string Tr(string fr, string en) => Anglais ? en : fr;
    }
}
