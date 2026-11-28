# Versioning automatique

Les releases sont générées automatiquement à chaque push sur `master` via `semantic-release`.

Dans ce monorepo, Semantic Release ne prend en compte que les commits ayant
modifié `web/`. Un `feat:` ou `fix:` qui ne touche que `api/`, `api-java/` ou
`database/` ne modifie donc ni la version Web/Electron, ni ses notes de release.

## Convention de commits

| Préfixe | Exemple | Impact |
|---------|---------|--------|
| `fix:` | `fix: correction du calcul de prix` | Patch `1.0.0` → `1.0.1` |
| `feat:` | `feat: ajout du module almanax` | Minor `1.0.0` → `1.1.0` |
| `feat!:` | `feat!: refonte de l'authentification` | Major `1.0.0` → `2.0.0` |
| *(rien)* | `mise à jour du readme` | Aucune release créée |

## Comportement

- Plusieurs commits regroupés → un seul bump (niveau le plus élevé gagne)
- Commit sans préfixe reconnu → pas de release, pas de tag, pas de build Electron
- Le build Docker web se fait à chaque push sur `master`, indépendamment

## Déploiement (CI GitLab, `.gitlab-ci.yml`, depuis le 28/11/2026)

### QA (push sur `qa`)
- Contrôles (vue-tsc, vitest), puis image `registry.huiitre.fr/tools/tools-app/web:qa`, version
  `X.Y.Z-qa+<commit>` (dernier tag de release + commit). Pas d'Electron en QA.

### Production (push sur `master`)
1. `version:web` : `semantic-release --dry-run` calcule la prochaine version (aucun commit écrit).
2. Image `registry.huiitre.fr/tools/tools-app/web:latest` (+ `vX.Y.Z` s'il y a une version), à chaque push.
3. S'il y a une version : Electron Linux + Windows, puis `release` (tag + release GitLab avec les fichiers
   Electron), puis recopie de la release et des fichiers sur GitHub (miroir public, lu par l'appli et la
   page Téléchargements).

Watchtower déploie les images sur le NAS. Logique : `scripts/ci/`.

## Préfixes non versionnants (utiles pour commits sans impact)

- `chore:` — maintenance, dépendances
- `docs:` — documentation
- `style:` — formatage
- `refactor:` — refacto sans changement fonctionnel
- `ci:` — modifications CI/CD

## Affichage de la version

La version est injectée au build via `__APP_VERSION__` dans `vite.config.ts`, depuis la variable `APP_VERSION`
fournie par la CI (`package.json` garde une version figée, il n'est plus réécrit).
Accessible dans n'importe quel composant Vue :

```ts
const version = __APP_VERSION__
```

Affichée dans le footer : `v{{ version }}`

## Badge d'environnement

Visible dans le header en mode `development` et `qa` uniquement.
Basé sur `import.meta.env.MODE` injecté par Vite au build.
