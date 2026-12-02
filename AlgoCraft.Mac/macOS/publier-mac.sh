#!/bin/bash
# Crée AlgoCraft.app pour macOS (Apple Silicon et Intel) et une archive .zip prête à distribuer.
# À lancer sur un Mac (ou par le workflow GitHub Actions « AlgoCraft ») :  ./AlgoCraft.Mac/macOS/publier-mac.sh
# Prérequis : SDK .NET 8 (https://dotnet.microsoft.com/download).
set -euo pipefail
cd "$(dirname "$0")/.."
VERSION="5.0.0"
SORTIE="bin/mac"
rm -rf "$SORTIE"; mkdir -p "$SORTIE"

# Icône .icns à partir du PNG 1024 × 1024 (outils fournis avec macOS)
ICNS=""
if command -v iconutil >/dev/null 2>&1 && command -v sips >/dev/null 2>&1; then
    ICONSET="$SORTIE/AlgoCraft.iconset"; mkdir -p "$ICONSET"
    for t in 16 32 128 256 512; do
        sips -z $t $t macOS/AlgoCraft.png --out "$ICONSET/icon_${t}x${t}.png" >/dev/null
        sips -z $((t*2)) $((t*2)) macOS/AlgoCraft.png --out "$ICONSET/icon_${t}x${t}@2x.png" >/dev/null
    done
    iconutil -c icns "$ICONSET" -o "$SORTIE/AlgoCraft.icns"
    ICNS="$SORTIE/AlgoCraft.icns"
fi

for RID in osx-arm64 osx-x64; do
    echo "== $RID =="
    dotnet publish AlgoCraft.Mac.csproj -c Release -r "$RID" --self-contained true -p:UseAppHost=true -o "$SORTIE/publish-$RID"
    APP="$SORTIE/$RID/AlgoCraft.app"
    mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
    cp -R "$SORTIE/publish-$RID/." "$APP/Contents/MacOS/"
    cp macOS/Info.plist "$APP/Contents/Info.plist"
    [ -n "$ICNS" ] && cp "$ICNS" "$APP/Contents/Resources/AlgoCraft.icns"
    chmod +x "$APP/Contents/MacOS/AlgoCraft"
    # Signature « ad hoc » : obligatoire pour lancer un exécutable sur Apple Silicon (pas de compte développeur requis)
    if command -v codesign >/dev/null 2>&1; then codesign --force --deep --sign - "$APP" || true; fi
    if command -v ditto >/dev/null 2>&1; then
        ditto -c -k --keepParent "$APP" "$SORTIE/AlgoCraft-$VERSION-$RID.zip"
    else
        (cd "$SORTIE/$RID" && zip -qr "../AlgoCraft-$VERSION-$RID.zip" AlgoCraft.app)
    fi
done
echo "Terminé : $(ls "$SORTIE"/*.zip)"
