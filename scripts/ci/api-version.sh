#!/usr/bin/env bash
# Version de l'API C# calculée depuis ses commits (feat/fix/breaking), au format KEY=VALUE :
#
#   scripts/ci/api-version.sh            # commit courant
#   scripts/ci/api-version.sh <commit>
#
# Sortie : version=X.Y.Z et git_sha=<7 caractères>, à ajouter à $GITHUB_OUTPUT ou à sourcer.
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

ref="${1:-HEAD}"
git_sha="$(git rev-parse --short=7 "$ref")"
version="0.0.0"
breaking_pattern='^[[:alnum:]_-]+(\([^)]*\))?!:'
feature_pattern='^feat(\([^)]*\))?:'
fix_pattern='^fix(\([^)]*\))?:'

while IFS= read -r commit; do
  subject="$(git log --format=%s -n 1 "$commit")"
  message="$(git log --format=%B -n 1 "$commit")"
  major="${version%%.*}"
  remainder="${version#*.}"
  minor="${remainder%%.*}"
  patch="${remainder#*.}"

  if [[ "$subject" =~ $breaking_pattern ]] || grep --quiet '^BREAKING CHANGE:' <<< "$message"; then
    version="$((major + 1)).0.0"
  elif [[ "$subject" =~ $feature_pattern ]]; then
    version="$major.$((minor + 1)).0"
  elif [[ "$subject" =~ $fix_pattern ]]; then
    version="$major.$minor.$((patch + 1))"
  fi
# Les chemins sont énumérés un par un, et non réduits à « api » : ce dossier a porté l'API Java
# jusqu'au renommage du 17/08/2026, et un simple « -- api » ferait avaler tout son historique au
# calcul (0.16.0 devenait 2.22.0). « api-core » reste dans la liste pour la même raison, en sens
# inverse : c'est là que vit l'historique d'avant le renommage. Un nouveau dossier de premier
# niveau dans l'API doit être ajouté ici.
done < <(git log --reverse --format=%H "$ref" -- \
  api-core \
  api/Modules api/Composition api/Program.cs api/Properties api/tests api/docs \
  api/Tools.Api.csproj api/Dockerfile \
  api/appsettings.json api/appsettings.QA.json api/appsettings.Production.json)

echo "Version de l'API : $version ($git_sha)" >&2
echo "version=$version"
echo "git_sha=$git_sha"
