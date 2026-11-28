#!/usr/bin/env bash
# Contrôles lancés avant chaque build d'image :
#
#   scripts/ci/check.sh api    # tests unitaires de l'API C# (intégration exclue : en échec, non analysés)
#   scripts/ci/check.sh java   # tests de l'API Java (le Dockerfile les saute)
#   scripts/ci/check.sh web    # types (vue-tsc) puis tests (vitest)
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

case "${1:?usage: check.sh <api|java|web>}" in
  api)
    dotnet test api/tests/Tools.Api.UnitTests/Tools.Api.UnitTests.csproj
    ;;
  java)
    cd api-java
    ./mvnw -B test
    ;;
  web)
    cd web
    npm ci
    npx vue-tsc --noEmit
    npx vitest run
    ;;
  *)
    echo "Partie inconnue : $1 (api, java ou web)" >&2
    exit 1
    ;;
esac
