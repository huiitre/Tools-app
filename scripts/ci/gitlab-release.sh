#!/usr/bin/env bash
# Job release de GitLab (master) : publie la version du web calculée par version:web (tag, release GitLab
# avec les fichiers Electron) et exporte le tag dans release.env pour la recopie sur GitHub (vide sinon).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

echo "RELEASE_TAG=" > release.env
if [ -z "${WEB_release:-}" ]; then
  echo "Aucune nouvelle version du web à publier."
  exit 0
fi

scripts/ci/web-release.sh "$WEB_release"
echo "RELEASE_TAG=v$WEB_release" > release.env
