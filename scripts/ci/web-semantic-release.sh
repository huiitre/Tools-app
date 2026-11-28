#!/usr/bin/env bash
# Lance semantic-release sur le web (commits de web/ seulement, tags vX.Y.Z), arguments transmis :
#
#   scripts/ci/web-semantic-release.sh --dry-run   # calcule la prochaine version sans rien publier
#   scripts/ci/web-semantic-release.sh             # crée le tag et la release (fichiers Electron joints)
#
# Piège : semantic-release remplace par « [secure] », jusque dans les notes, la valeur de toute
# variable dont le nom contient key, token, password… Ne pas lui passer de variable de ce genre
# dont la valeur est un mot ordinaire.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)/web"

npm ci --no-audit --no-fund
npx semantic-release --extends semantic-release-monorepo --tag-format 'v${version}' "$@"
