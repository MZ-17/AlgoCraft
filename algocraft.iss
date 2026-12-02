; ═══════════════════════════════════════════════════════════════════════
;  Installateur AlgoCraft (Inno Setup 6) — version 5.0
;  Compiler avec : iscc algocraft.iss   (après publier-application.ps1)
;  Nouveautés 5.0 : icônes dédiées pour les fichiers .agc et .agcexo,
;  association des fichiers (double-clic), exemples et exercices livrés.
; ═══════════════════════════════════════════════════════════════════════
#define MyAppVersion "5.0"
#define Racine "D:\AlgoCraft version 2.19"

[Setup]
AppId={{6E1E3B2A-5C1F-4F57-9A51-A1C0C4AF0500}
AppName=AlgoCraft
AppVersion={#MyAppVersion}
AppVerName=AlgoCraft {#MyAppVersion}
AppPublisher=AlgoCraft
DefaultDirName={autopf}\AlgoCraft
DefaultGroupName=AlgoCraft
OutputDir={#Racine}\Setup
OutputBaseFilename=Setup_AlgoCraft_{#MyAppVersion}
Compression=lzma
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile={#Racine}\AlgoCraft version 2.0\telechargement.ico
UninstallDisplayIcon={app}\AlgoCraft.exe
; Prévenir l'Explorateur que les associations ont changé (icônes à jour sans redémarrer)
ChangesAssociations=yes
; Installation possible sans droits administrateur (dans le profil de l'utilisateur)
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le bureau"; Flags: unchecked
Name: "assoc"; Description: "Ouvrir les fichiers .agc et .agcexo avec AlgoCraft (icônes dédiées)"

[Files]
; Dossier produit par publier-application.ps1 (publication\AlgoCraft-<version>)
Source: "{#Racine}\publication\AlgoCraft-{#MyAppVersion}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\AlgoCraft"; Filename: "{app}\AlgoCraft.exe"
Name: "{group}\Exemples AlgoCraft"; Filename: "{app}\Examples"
Name: "{autodesktop}\AlgoCraft"; Filename: "{app}\AlgoCraft.exe"; Tasks: desktopicon

[Registry]
; .agc : algorithme AlgoCraft
Root: HKA; Subkey: "Software\Classes\.agc"; ValueType: string; ValueName: ""; ValueData: "AlgoCraft.Algorithme"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agc\OpenWithProgids"; ValueType: string; ValueName: "AlgoCraft.Algorithme"; ValueData: ""; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Algorithme"; ValueType: string; ValueName: ""; ValueData: "Algorithme AlgoCraft"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Algorithme\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\Resources\FileIcons\agc.ico"""; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Algorithme\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\AlgoCraft.exe"" ""%1"""; Tasks: assoc
; .agcexo : exercice corrigé automatiquement
Root: HKA; Subkey: "Software\Classes\.agcexo"; ValueType: string; ValueName: ""; ValueData: "AlgoCraft.Exercice"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Exercice"; ValueType: string; ValueName: ""; ValueData: "Exercice AlgoCraft"; Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Exercice\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\Resources\FileIcons\agcexo.ico"""; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Exercice\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\AlgoCraft.exe"" ""%1"""; Tasks: assoc

[Run]
Filename: "{app}\AlgoCraft.exe"; Description: "Lancer AlgoCraft"; Flags: nowait postinstall skipifsilent
