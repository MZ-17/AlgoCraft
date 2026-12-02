// Les projets « net8.0-windows » d'AlgoCraft ne fonctionnent que sous Windows (WinForms, Scintilla).
// Le SDK ajoute normalement cet attribut tout seul, mais Directory.Build.props désactive la génération
// automatique (GenerateAssemblyInfo=false, chaque projet garde son AssemblyInfo.cs). Sans lui, l'analyseur
// CA1416 signale chaque appel WinForms comme « accessible sur toutes les plateformes ».
// Ce fichier est ajouté à ces projets par Directory.Build.targets.
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows7.0")]
