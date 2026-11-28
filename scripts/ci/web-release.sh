#!/usr/bin/env bash
# Publie la version du web calculée plus tôt dans le pipeline : tag vX.Y.Z et release, avec les
# fichiers Electron déjà construits dans web/dist/ (exe, blockmap, AppImage, latest*.yml).
#
#   scripts/ci/web-release.sh 2.71.0
#
# Échoue si semantic-release ne pose pas exactement le tag attendu : les images et Electron ont été
# construits avec cette version, une autre rendrait la release incohérente.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

expected="${1:?usage: web-release.sh <version>}"

scripts/ci/web-semantic-release.sh

tag="$(git tag --points-at HEAD --list 'v*' | head -n 1)"
if [ "$tag" != "v$expected" ]; then
  echo "semantic-release n'a pas posé le tag attendu (v$expected, trouvé : ${tag:-aucun})." >&2
  exit 1
fi
echo "Release $tag publiée."
