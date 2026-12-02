# AlgoCraft — extension VS Code

Coloration syntaxique, extraits (snippets) et **icônes de fichiers** pour les algorithmes AlgoCraft :

| Fichier   | Icône | Contenu |
|-----------|-------|---------|
| `.agc`    | feuille marine « AC » dorée | algorithme en pseudo-code (français ou anglais) |
| `.agcexo` | feuille marine « AC » verte | exercice corrigé automatiquement |

Les icônes s'affichent dans l'explorateur et les onglets de VS Code (comme les extensions d'icônes
pour les fichiers `.html` ou `.css`), même avec le thème d'icônes par défaut.

## Installation

```
code --install-extension algocraft-5.0.0.vsix
```

## Extraits

`algo`, `si`, `sisinon`, `pour`, `pourchaque`, `tantque`, `repeter`, `fonction`, `procedure`,
`structure`, `liste`, `pile`, `file`, `importer`, `lignesfichier`.

## Construire le paquet

```
npx @vscode/vsce package
```
