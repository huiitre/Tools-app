#!/usr/bin/env bash
# Job Electron de GitLab : en prod, construit seulement s'il y a une nouvelle version du web (WEB_release,
# calculée par le job version:web) ; sur une branche de test, construit à la version QA pour vérifier le build.
set -euo pipefail

if [ "${DEPLOY_ENV:-}" = prod ] && [ -z "${WEB_release:-}" ]; then
  echo "Aucune nouvelle version du web : pas d'Electron."
  exit 0
fi

APP_VERSION="${WEB_release:-${WEB_version:?WEB_version manquant}}" exec "$(dirname "$0")/build-electron.sh"
