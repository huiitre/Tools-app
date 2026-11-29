#!/usr/bin/env bash
# Refuse tout secret en clair dans bruno/ : valeur d'une variable `secret: true`, ou JWT.
#   sans argument : fichiers indexés (contenu indexé), utilisé par le hook pre-commit
#   --all         : tous les fichiers suivis de bruno/

set -euo pipefail

ROOT_DIR="$(git rev-parse --show-toplevel)"
cd "${ROOT_DIR}"

if [[ "${1:-}" == "--all" ]]; then
    mapfile -d '' files < <(git ls-files -z -- 'bruno/*.yml')
    read_file() { cat -- "$1"; }
else
    mapfile -d '' files < <(git diff --cached --name-only -z --diff-filter=ACMR -- 'bruno/*.yml')
    read_file() { git show ":$1"; }
fi

failed=0

for file in "${files[@]}"; do
    # Suivi mais supprimé de l'arbre de travail : rien à vérifier.
    [[ "${1:-}" != "--all" || -f "${file}" ]] || continue
    content="$(read_file "${file}")"

    # Une variable est un élément de liste « - » ; secret avec une valeur non vide = fuite.
    secret_hits="$(awk '
        function flush() { if (secret && valued) print start; secret = 0; valued = 0 }
        /^[[:space:]]*- / { flush(); start = NR }
        /^[[:space:]]*-?[[:space:]]*secret:[[:space:]]*true[[:space:]]*$/ { secret = 1 }
        /^[[:space:]]*-?[[:space:]]*value:[[:space:]]*[^[:space:]]/ && !/value:[[:space:]]*""[[:space:]]*$/ { valued = 1 }
        END { flush() }
    ' <<< "${content}")"

    for line in ${secret_hits}; do
        echo "✗ ${file}:${line} : variable secrète avec une valeur en clair" >&2
        failed=1
    done

    while IFS= read -r line; do
        [[ -n "${line}" ]] || continue
        echo "✗ ${file}:${line} : jeton JWT en dur" >&2
        failed=1
    done < <(grep -nE 'eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.' <<< "${content}" | cut -d: -f1 || true)
done

if [[ "${failed}" -ne 0 ]]; then
    echo "Secrets Bruno refusés : garder la variable en « secret » sans valeur, ou utiliser {{authToken}}." >&2
    exit 1
fi
