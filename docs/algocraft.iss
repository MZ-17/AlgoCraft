; ═══════════════════════════════════════════════════════════════════════════
;  Installateur AlgoCraft 5.0 — Inno Setup 6.3 ou plus récent
;
;  Fabrication (depuis le dossier de la solution) :
;    1. powershell -ExecutionPolicy Bypass -File .\publier-application.ps1
;         → publie l'application dans  publication\AlgoCraft-5.0\
;         → puis lance ce script tout seul si Inno Setup est installé
;    2. ou à la main :  iscc algocraft.iss      (version : iscc /DMyAppVersion=5.0.1 algocraft.iss)
;  Résultat : Setup\Setup_AlgoCraft.exe (nom fixe : le site et la mise à jour automatique le cherchent sous ce nom)
;
;  Contenu :
;   • application autonome .NET 8 (aucun prérequis), PC 64 bits, Windows 10 ou 11 ;
;   • icônes dédiées pour .agc (algorithme), .agcexo (exercice) et .agcproj (projet),
;     double-clic, « Ouvrir avec », nettoyage complet à la désinstallation ;
;   • exemples, exercices, manuel hors ligne, extension VS Code (facultative) ;
;   • installation pour moi (sans droits administrateur) ou pour tous ;
;   • mise à jour par-dessus une version précédente (AlgoCraft est fermé automatiquement).
; ═══════════════════════════════════════════════════════════════════════════

#ifndef MyAppVersion
  #define MyAppVersion "5.2"
#endif
#define MyAppName      "AlgoCraft"
#define MyAppExe       "AlgoCraft.exe"
#define MyAppPublisher "AlgoCraft (CDWFS et TIPDA)"
#define MyAppURL       "https://algocraft-wheat.vercel.app/"
#define MyRepoURL      "https://github.com/Zut17/AlgoCraft"

; Dossier de la solution = dossier de ce script (plus de chemin « D:\… » écrit en dur)
#define Racine         RemoveBackslash(SourcePath)
#define Projet         Racine + "\AlgoCraft version 2.0"

; Dossier publié : celui de publier-application.ps1, sinon l'ancien « publish_out »
#if DirExists(Racine + "\publication\AlgoCraft-" + MyAppVersion)
  #define Publie Racine + "\publication\AlgoCraft-" + MyAppVersion
#elif DirExists(Racine + "\publish_out")
  #define Publie Racine + "\publish_out"
  #pragma message "ATTENTION : publication\AlgoCraft-<version> introuvable, utilisation de publish_out (peut etre ancien). Lancez publier-application.ps1."
#else
  #error Aucune application publiée. Lancez d'abord : powershell -ExecutionPolicy Bypass -File .\publier-application.ps1
#endif

#if !FileExists(Publie + "\" + MyAppExe)
  #error AlgoCraft.exe est absent du dossier publié : la publication a échoué.
#endif

[Setup]
; Même AppId que les versions précédentes : l'installateur met à jour au lieu d'installer en double
AppId={{6E1E3B2A-5C1F-4F57-9A51-A1C0C4AF0500}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyRepoURL}/issues
AppUpdatesURL={#MyAppURL}
AppCopyright=© 2026 {#MyAppPublisher}
VersionInfoVersion={#MyAppVersion}
VersionInfoProductName={#MyAppName}
VersionInfoDescription=Installateur d'AlgoCraft {#MyAppVersion}

DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
UsePreviousAppDir=yes
UsePreviousTasks=yes
UsePreviousLanguage=yes

OutputDir={#Racine}\Setup
OutputBaseFilename=Setup_AlgoCraft
SetupIconFile={#Projet}\telechargement.ico
UninstallDisplayIcon={app}\{#MyAppExe}
UninstallDisplayName={#MyAppName} {#MyAppVersion}

WizardStyle=modern
WizardSizePercent=110
; Images de l'assistant (plusieurs tailles : nettes à 100, 150 et 200 % de zoom Windows)
WizardImageFile=installateur\assistant-grand.bmp,installateur\assistant-grand-150.bmp,installateur\assistant-grand-200.bmp
WizardSmallImageFile=installateur\assistant-petit.bmp,installateur\assistant-petit-150.bmp,installateur\assistant-petit-200.bmp

Compression=lzma2/ultra64
SolidCompression=yes
LZMAUseSeparateProcess=yes

; Application publiée en win-x64 : PC 64 bits, Windows 10 ou plus récent
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

; « Pour moi » (sans droits administrateur) par défaut, ou « pour tous » au choix
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline

; AlgoCraft ouvert pendant une mise à jour : fermé proprement puis relancé
CloseApplications=yes
CloseApplicationsFilter=*.exe,*.dll
RestartApplications=no

; L'Explorateur rafraîchit les icônes des fichiers sans redémarrer
ChangesAssociations=yes
ChangesEnvironment=no

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
french.GroupeAssoc=Fichiers AlgoCraft :
english.GroupeAssoc=AlgoCraft files:
french.TaskAssoc=Ouvrir les fichiers .agc, .agcexo et .agcproj avec AlgoCraft (icônes dédiées)
english.TaskAssoc=Open .agc, .agcexo and .agcproj files with AlgoCraft (dedicated icons)
french.GroupeRaccourcis=Raccourcis :
english.GroupeRaccourcis=Shortcuts:
french.TaskDesktop=Créer un raccourci sur le bureau
english.TaskDesktop=Create a desktop shortcut
french.GroupeOutils=Outils :
english.GroupeOutils=Tools:
french.TaskVSCode=Installer l'extension VS Code (coloration et icônes des fichiers AlgoCraft)
english.TaskVSCode=Install the VS Code extension (highlighting and icons for AlgoCraft files)
french.ShortcutExamples=Exemples AlgoCraft
english.ShortcutExamples=AlgoCraft examples
french.ShortcutExercises=Exercices AlgoCraft
english.ShortcutExercises=AlgoCraft exercises
french.ShortcutManual=Manuel d'AlgoCraft
english.ShortcutManual=AlgoCraft manual
french.TypeAlgo=Algorithme AlgoCraft
english.TypeAlgo=AlgoCraft algorithm
french.TypeExo=Exercice AlgoCraft
english.TypeExo=AlgoCraft exercise
french.TypeProjet=Projet AlgoCraft
english.TypeProjet=AlgoCraft project
french.InstallVSCode=Installation de l'extension VS Code…
english.InstallVSCode=Installing the VS Code extension…
french.ManuelEnLigne=Voir le site d'AlgoCraft
english.ManuelEnLigne=Visit the AlgoCraft website

[Tasks]
Name: "assoc";       Description: "{cm:TaskAssoc}";    GroupDescription: "{cm:GroupeAssoc}"
Name: "desktopicon"; Description: "{cm:TaskDesktop}";  GroupDescription: "{cm:GroupeRaccourcis}"; Flags: unchecked
; Proposée seulement si VS Code est installé sur ce PC
Name: "vscode";      Description: "{cm:TaskVSCode}";   GroupDescription: "{cm:GroupeOutils}"; Check: VSCodePresent

[InstallDelete]
; Restes d'anciennes versions qui ne doivent pas survivre à une mise à jour
Type: files;          Name: "{app}\*.pdb"
Type: filesandordirs; Name: "{app}\Docs\site"

[Files]
; Application publiée (sans les fichiers de débogage)
Source: "{#Publie}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.vshost.*"; Flags: recursesubdirs createallsubdirs ignoreversion

; Garanties : icônes des fichiers, exemples et exercices, même si la publication les a oubliés
Source: "{#Projet}\Resources\FileIcons\agc.ico";    DestDir: "{app}\Resources\FileIcons"; Flags: ignoreversion
Source: "{#Projet}\Resources\FileIcons\agcexo.ico"; DestDir: "{app}\Resources\FileIcons"; Flags: ignoreversion
Source: "{#Projet}\Examples\*.agc";      DestDir: "{app}\Examples";  Flags: ignoreversion
Source: "{#Projet}\Exercices\*.agcexo";  DestDir: "{app}\Exercices"; Flags: ignoreversion

; Extension VS Code (copiée seulement si la tâche est cochée)
#if FileExists(Racine + "\vscode-algocraft\algocraft-" + MyAppVersion + ".0.vsix")
Source: "{#Racine}\vscode-algocraft\algocraft-{#MyAppVersion}.0.vsix"; DestDir: "{app}\Outils"; DestName: "algocraft.vsix"; Tasks: vscode; Flags: ignoreversion
  #define AvecVsix
#endif

[Dirs]
; Dossier des exemples modifiables de l'élève (les exemples y sont copiés à l'ouverture)
Name: "{userdocs}\AlgoCraft\Exemples"; Flags: uninsneveruninstall

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; AppUserModelID: "AlgoCraft.AlgoCraft"; Comment: "Éditeur d'algorithmes en pseudo-code"
Name: "{autoprograms}\{#MyAppName} — {cm:ShortcutExamples}";  Filename: "{app}\Examples"
Name: "{autoprograms}\{#MyAppName} — {cm:ShortcutExercises}"; Filename: "{app}\Exercices"
Name: "{autoprograms}\{#MyAppName} — {cm:ShortcutManual}";    Filename: "{app}\Docs\manuel.html"; Check: FichierExiste('{app}\Docs\manuel.html')
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Registry]
; ── .agc : algorithme ──
Root: HKA; Subkey: "Software\Classes\.agc";                    ValueType: string; ValueName: "";             ValueData: "AlgoCraft.Algorithme"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agc";                    ValueType: string; ValueName: "Content Type"; ValueData: "text/plain";            Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agc";                    ValueType: string; ValueName: "PerceivedType"; ValueData: "text";                 Flags: uninsdeletevalue uninsdeletekeyifempty; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agc\OpenWithProgids";    ValueType: string; ValueName: "AlgoCraft.Algorithme"; ValueData: "";             Flags: uninsdeletevalue uninsdeletekeyifempty; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Algorithme";    ValueType: string; ValueName: "";             ValueData: "{cm:TypeAlgo}";         Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Algorithme\DefaultIcon";        ValueType: string; ValueName: ""; ValueData: """{app}\Resources\FileIcons\agc.ico"""; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Algorithme\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExe}"" ""%1"""; Tasks: assoc

; ── .agcexo : exercice corrigé automatiquement ──
Root: HKA; Subkey: "Software\Classes\.agcexo";                 ValueType: string; ValueName: "";             ValueData: "AlgoCraft.Exercice";    Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agcexo";                 ValueType: string; ValueName: "PerceivedType"; ValueData: "text";                 Flags: uninsdeletevalue uninsdeletekeyifempty; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agcexo\OpenWithProgids"; ValueType: string; ValueName: "AlgoCraft.Exercice"; ValueData: "";               Flags: uninsdeletevalue uninsdeletekeyifempty; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Exercice";      ValueType: string; ValueName: "";             ValueData: "{cm:TypeExo}";          Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Exercice\DefaultIcon";        ValueType: string; ValueName: ""; ValueData: """{app}\Resources\FileIcons\agcexo.ico"""; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Exercice\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExe}"" ""%1"""; Tasks: assoc

; ── .agcproj : projet (plusieurs fichiers) — même icône que les algorithmes ──
Root: HKA; Subkey: "Software\Classes\.agcproj";                 ValueType: string; ValueName: "";            ValueData: "AlgoCraft.Projet";      Flags: uninsdeletevalue uninsdeletekeyifempty; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\.agcproj\OpenWithProgids"; ValueType: string; ValueName: "AlgoCraft.Projet"; ValueData: "";               Flags: uninsdeletevalue uninsdeletekeyifempty; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Projet";         ValueType: string; ValueName: "";            ValueData: "{cm:TypeProjet}";       Flags: uninsdeletekey; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Projet\DefaultIcon";        ValueType: string; ValueName: ""; ValueData: """{app}\Resources\FileIcons\agc.ico"""; Tasks: assoc
Root: HKA; Subkey: "Software\Classes\AlgoCraft.Projet\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExe}"" ""%1"""; Tasks: assoc

; ── « Ouvrir avec » : AlgoCraft proposé pour ces types, même sans l'association par défaut ──
Root: HKA; Subkey: "Software\Classes\Applications\{#MyAppExe}"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "{#MyAppName}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\{#MyAppExe}\SupportedTypes"; ValueType: string; ValueName: ".agc";     ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\{#MyAppExe}\SupportedTypes"; ValueType: string; ValueName: ".agcexo";  ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\{#MyAppExe}\SupportedTypes"; ValueType: string; ValueName: ".agcproj"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\{#MyAppExe}\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExe}"" ""%1"""

; ── Chemin de l'application (« Exécuter : AlgoCraft ») ──
Root: HKA; Subkey: "Software\Microsoft\Windows\CurrentVersion\App Paths\{#MyAppExe}"; ValueType: string; ValueName: ""; ValueData: "{app}\{#MyAppExe}"; Flags: uninsdeletekey

[Run]
#ifdef AvecVsix
Filename: "{code:CheminVSCode}"; Parameters: "--install-extension ""{app}\Outils\algocraft.vsix"" --force"; StatusMsg: "{cm:InstallVSCode}"; Flags: runhidden waituntilterminated; Tasks: vscode
#endif
Filename: "{app}\{#MyAppExe}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
; Mise à jour lancée depuis AlgoCraft (bouton « Mettre à jour ») : l'application se rouvre toute seule
Filename: "{app}\{#MyAppExe}"; Flags: nowait runasoriginaluser skipifnotsilent; Check: Relancer
Filename: "{#MyAppURL}"; Description: "{cm:ManuelEnLigne}"; Flags: shellexec postinstall skipifsilent unchecked

[UninstallDelete]
Type: filesandordirs; Name: "{app}\Outils"

[Code]
{ ── VS Code : l'extension n'est proposée que si VS Code est installé ─────────── }
function CheminVSCode(Param: String): String;
begin
  Result := ExpandConstant('{localappdata}\Programs\Microsoft VS Code\bin\code.cmd');
  if not FileExists(Result) then
    Result := ExpandConstant('{commonpf64}\Microsoft VS Code\bin\code.cmd');
  if not FileExists(Result) then
    Result := ExpandConstant('{commonpf32}\Microsoft VS Code\bin\code.cmd');
  if not FileExists(Result) then
    Result := '';
end;

function VSCodePresent: Boolean;
begin
  Result := CheminVSCode('') <> '';
end;

function Relancer: Boolean;
begin
  Result := ExpandConstant('{param:RELANCER|0}') = '1';
end;

function FichierExiste(Chemin: String): Boolean;
begin
  Result := FileExists(ExpandConstant(Chemin));
end;

{ ── Désinstallation : AlgoCraft lui-même peut avoir écrit l'association dans le profil
     de l'utilisateur (FileAssociationHelper, version portable). On retire ces clés seulement
     si elles désignent encore AlgoCraft, pour ne jamais casser l'association d'un autre logiciel. ── }
procedure RetirerAssociation(const Extension, Identifiant: String);
var
  Valeur: String;
begin
  if RegQueryStringValue(HKCU, 'Software\Classes\' + Extension, '', Valeur) and (Valeur = Identifiant) then
    RegDeleteValue(HKCU, 'Software\Classes\' + Extension, '');
  RegDeleteValue(HKCU, 'Software\Classes\' + Extension + '\OpenWithProgids', Identifiant);
  RegDeleteKeyIfEmpty(HKCU, 'Software\Classes\' + Extension + '\OpenWithProgids');
  RegDeleteKeyIncludingSubkeys(HKCU, 'Software\Classes\' + Identifiant);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    RetirerAssociation('.agc', 'AlgoCraft.Algorithme');
    RetirerAssociation('.agcexo', 'AlgoCraft.Exercice');
    RetirerAssociation('.agcproj', 'AlgoCraft.Projet');
  end;
end;
