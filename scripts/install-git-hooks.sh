#!/usr/bin/env bash
# Installe le hook pre-commit local (.git/hooks n'est pas versionné). Idempotent.

set -euo pipefail

ROOT_DIR="$(git rev-parse --show-toplevel)"
HOOK="$(git rev-parse --git-path hooks)/pre-commit"
MARKER="# tools-bruno-secrets"

if [[ -f "${HOOK}" ]] && grep -qF "${MARKER}" "${HOOK}"; then
    echo "Hook pre-commit déjà installé : ${HOOK}"
    exit 0
fi

if [[ ! -f "${HOOK}" ]]; then
    printf '#!/bin/sh\n' > "${HOOK}"
fi

cat >> "${HOOK}" <<EOF
${MARKER}
bash "\$(git rev-parse --show-toplevel)/scripts/check-bruno-secrets.sh" || exit 1
EOF
chmod +x "${HOOK}"

echo "Hook pre-commit installé : ${HOOK} (dépôt ${ROOT_DIR})"
