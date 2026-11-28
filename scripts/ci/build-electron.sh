#!/usr/bin/env bash
# Construit l'appli Electron (Linux AppImage + Windows NSIS) à la version donnée, sans rien publier :
#
#   APP_VERSION=2.71.0 VITE_TOOLS_API_BASE_URL=… VITE_GOOGLE_CLIENT_ID_WEB=… VITE_GOOGLE_API_KEY=… \
#   scripts/ci/build-electron.sh
#
# Les fichiers (exe, blockmap, AppImage, latest.yml, latest-linux.yml) restent dans web/dist/ :
# la release les joint ensuite. Windows est construit sous Wine.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)/web"

: "${APP_VERSION:?APP_VERSION manquant}"
export APP_VERSION

npm ci
npm install node-gyp
ELECTRON=true npx vite build
# La version vient de la release, pas de package.json (figé) : electron-builder la reçoit en métadonnée.
npx electron-builder --linux --publish never -c.extraMetadata.version="$APP_VERSION"
npx electron-builder --win --publish never -c.extraMetadata.version="$APP_VERSION"

ls -l dist/*.exe dist/*.exe.blockmap dist/*.AppImage dist/latest.yml dist/latest-linux.yml
