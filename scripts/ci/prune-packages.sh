#!/usr/bin/env bash
# Rétention des fichiers Electron sur GitLab : ne garde que les KEEP dernières versions du paquet générique
# « release » du projet (≈ 1 Go chacune) et supprime les autres. Les releases GitHub gardent tous leurs fichiers.
#
#   scripts/ci/prune-packages.sh              # dans la CI (job release) : supprime
#   DRY_RUN=1 scripts/ci/prune-packages.sh    # liste ce qui serait supprimé, sans rien supprimer
#
# Attend GITLAB_TOKEN, CI_API_V4_URL et CI_PROJECT_ID (fournis par GitLab dans le job).
set -euo pipefail

KEEP="${KEEP:-5}"
api="${CI_API_V4_URL:?CI_API_V4_URL manquant}/projects/${CI_PROJECT_ID:?CI_PROJECT_ID manquant}"
auth="PRIVATE-TOKEN: ${GITLAB_TOKEN:?GITLAB_TOKEN manquant}"

packages="$(curl -fsS -H "$auth" \
  "$api/packages?package_type=generic&package_name=release&order_by=created_at&sort=desc&per_page=100")"

# Une ligne « id version » par paquet au-delà des KEEP plus récents (nom exact, le filtre de l'API est partiel).
old="$(node -e '
  const keep = Number(process.argv[1]);
  const list = JSON.parse(process.argv[2]).filter((p) => p.name === "release");
  for (const p of list.slice(keep)) console.log(p.id, p.version);
' "$KEEP" "$packages")"

echo "Paquets « release » : $(node -e 'console.log(JSON.parse(process.argv[1]).length)' "$packages"), gardés : $KEEP derniers."
if [ -z "$old" ]; then
  echo "Rien à supprimer."
  exit 0
fi

while read -r id version; do
  if [ "${DRY_RUN:-0}" = 1 ]; then
    echo "Serait supprimé : release $version (paquet $id)"
  else
    curl -fsS -X DELETE -H "$auth" "$api/packages/$id" > /dev/null
    echo "Supprimé : release $version (paquet $id)"
  fi
done <<< "$old"
