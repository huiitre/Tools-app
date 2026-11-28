#!/usr/bin/env bash
# Lance semantic-release sur le web (commits de web/ seulement, tags vX.Y.Z), arguments transmis :
#
#   scripts/ci/web-semantic-release.sh --dry-run   # calcule la prochaine version sans rien publier
#   scripts/ci/web-semantic-release.sh             # crée le tag et la release (fichiers Electron joints)
#
# semantic-release remplace par « [secure] », jusque dans les notes, la valeur de toute variable dont
# le nom contient key, token, password… : il ne reçoit donc pas les variables de build du web.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)/web"

npm ci --no-audit --no-fund
env -u VITE_GOOGLE_CLIENT_ID_WEB -u VITE_GOOGLE_API_KEY \
    -u VITE_GOOGLE_CLIENT_ID_ANDROID -u VITE_GITHUB_CLIENT_ID \
  npx semantic-release --extends semantic-release-monorepo --tag-format 'v${version}' "$@"
