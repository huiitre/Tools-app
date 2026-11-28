#!/bin/sh
# Construit une image avec BuildKit rootless (runner « image-build ») et la pousse dans le registre GitLab :
#
#   sh scripts/ci/gitlab-image.sh <nom> <contexte> <Dockerfile> [ARG=valeur ...]
#
# Tags : sha-<commit> toujours, puis selon DEPLOY_ENV : latest (prod), qa (qa) ou test-<branche> ;
# EXTRA_TAG en plus s'il est fourni (version du web). Cache de couches rangé dans le registre
# (<image>:buildcache) : restauration des dépendances réutilisée tant que leurs fichiers ne changent pas.
set -eu

name="${1:?usage: gitlab-image.sh <nom> <contexte> <Dockerfile> [ARG=valeur ...]}"
context="${2:?contexte manquant}"
dockerfile="${3:?Dockerfile manquant}"
shift 3

image="$CI_REGISTRY_IMAGE/$name"
short_sha="$(printf '%s' "$CI_COMMIT_SHA" | cut -c1-7)"
case "${DEPLOY_ENV:?DEPLOY_ENV manquant}" in
  prod) env_tag=latest ;;
  qa) env_tag=qa ;;
  *) env_tag="test-$CI_COMMIT_REF_SLUG" ;;
esac
names="$image:sha-$short_sha,$image:$env_tag"
[ -n "${EXTRA_TAG:-}" ] && names="$names,$image:$EXTRA_TAG"

auth="$(printf '%s:%s' "$CI_REGISTRY_USER" "$CI_REGISTRY_PASSWORD" | base64 | tr -d '\n')"
mkdir -p "$HOME/.docker"
printf '{"auths":{"%s":{"auth":"%s"}}}' "$CI_REGISTRY" "$auth" > "$HOME/.docker/config.json"

build_args=""
for arg in "$@"; do
  build_args="$build_args --opt build-arg:$arg"
done

echo "Image $name : $names"
# shellcheck disable=SC2086
buildctl-daemonless.sh build \
  --frontend dockerfile.v0 \
  --local context="$context" \
  --local dockerfile="$(dirname "$dockerfile")" \
  --opt filename="$(basename "$dockerfile")" \
  $build_args \
  --import-cache "type=registry,ref=$image:buildcache" \
  --export-cache "type=registry,ref=$image:buildcache,mode=max" \
  --output "type=image,\"name=$names\",push=true"
