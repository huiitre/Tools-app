#!/usr/bin/env bash
# Version du web à construire, au format KEY=VALUE (à ajouter à $GITHUB_OUTPUT ou à sourcer) :
#
#   scripts/ci/web-version.sh qa     # dernière version publiée + -qa+<sha>, ex. 2.70.1-qa+1a2b3c4 (test : idem)
#   scripts/ci/web-version.sh prod   # prochaine version si les commits de web/ en justifient une
#
# Sortie : version (toujours renseignée : celle affichée par le site et Electron), release
# (prod seulement : la version que la release va publier, vide s'il n'y en a pas) et git_sha.
# Rien n'est écrit dans le dépôt : la version est injectée au build (APP_VERSION).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

env_name="${1:?usage: web-version.sh <qa|test|prod>}"

# Le tag v* le plus élevé du dépôt, et non le dernier accessible depuis la branche : sur qa, le tag
# est posé sur un commit de master que qa ne contient pas forcément.
last="$(git tag --list 'v*' --sort=-v:refname | head -n 1)"
last="${last#v}"
last="${last:-0.0.0}"

case "$env_name" in
  qa|test)
    version="${last}-qa+$(git rev-parse --short=7 HEAD)"
    release=""
    ;;
  prod)
    # Le job échoue si semantic-release plante : « aucune version » ne doit vouloir dire que
    # « aucun commit à livrer », jamais une erreur avalée.
    log="$(mktemp)"
    trap 'rm -f "$log"' EXIT
    scripts/ci/web-semantic-release.sh --dry-run 2>&1 | tee "$log" >&2
    release="$(sed -nE 's/.*The next release version is ([0-9A-Za-z.+-]+).*/\1/p' "$log" | tail -n 1)"
    version="${release:-$last}"
    ;;
  *)
    echo "Environnement inconnu : $env_name (qa ou prod)" >&2
    exit 1
    ;;
esac

echo "Version du web : $version (release : ${release:-aucune})" >&2
echo "version=$version"
echo "release=$release"
echo "git_sha=$(git rev-parse --short=7 HEAD)"
