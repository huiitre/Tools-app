# AGENTS.md - Monorepo Guide

## Les deux APIs

Depuis le renommage du 17/08/2026 :

| dossier | ce que c'est |
|---|---|
| `api/` | **l'API** — ASP.NET Core (C#). Plateforme transverse (auth, administration, notifications, realtime) et, au fur et à mesure, les modules métier. C'est ici qu'on écrit tout ce qui est nouveau. |
| `api-java/` | l'API Spring Boot d'origine, figée et vidée module par module. Elle ne sert plus que Health (Feedback vit déjà dans `api/Modules/Core/Feedback/`). Elite Dangerous en a été retiré le 24/08/2026, Riot le 29/08/2026, Todolist et Palworld le 29/11/2026, Dofus le 11/12/2026 ; leurs modules vivent désormais dans `api/`, où Temtem est né directement le 30/08/2026 sans jamais passer par elle (voir `api/docs/TEMTEM.md`). |

Le nommage est le même partout — dossier, image Docker et conteneur — pour qu'un nom lu quelque
part désigne toujours la même chose :

| | dossier | image | conteneur prod | conteneur QA |
|---|---|---|---|---|
| C# | `api/` | `registry.huiitre.fr/tools/tools-app/api` | `tools_api` | `tools_api_qa` |
| Java | `api-java/` | `registry.huiitre.fr/tools/tools-app/api-java` | `tools_api_java` | `tools_api_java_qa` |

L'API Java n'appelle plus l'API C# depuis le 11/12/2026 (sa dernière route interne utilisée, `/internal/notifications`, servait l'almanax Dofus).

Aucune URL publique n'a changé : `api-java/` garde son `context-path=/api/v3`, `api/` reste servie
sous `/api/core`. La cible et le mécanisme de bascule sont décrits dans `api/docs/ARCHITECTURE.md`
(section « Cible : une seule API C# et des satellites polyglottes »).

## Build & Run
- **API (C#)** : `cd api && dotnet watch run` — alias `npm run api:dev`, tests `npm run api:test`
- **API Java** : `cd api-java && ./mvnw spring-boot:run -Dspring-boot.run.profiles=dev` — alias `npm run java:dev`
- **WEB** : `cd web && npm install && npm run dev`
- **ELECTRON** : `cd web && npm run electron:watch`
- **BASE LOCALE** : `npm run db:up` lance un Postgres 16 dans Docker (`docker-compose.dev.yml`, port 5433). `npm run db:clone -- prod` (ou `qa`) récupère un dump complet depuis le NAS et le rejoue en local. Le dump est gardé dans `.local/db/` pour être rejoué sans re-solliciter le NAS. `npm run db:migrate` applique avec Flyway les migrations absentes de `database/sql/` sur ce Postgres local ; `npm run db:migrate -- 2.76.0` s'arrête à cette version. Sur le NAS, `db-dump.sh` (écrit le dump sur stdout, ne modifie rien) et `db-restore.sh` (lit stdin, applique) vivent dans `/data/docker/tools/scripts/` : `db-dump.sh prod | db-restore.sh qa` clone la prod vers la qa sans transfert réseau. **La prod n'est jamais une cible de restauration**, et toute restauration passe par une base temporaire supprimée quoi qu'il arrive.
- **SYNC** : `npm run sync` — miroir local des données du NAS par rsync (`scripts/`) : assets (`npm run sync:assets`) et snapshots serveur Palworld (`npm run sync:snapshots`). Copie exacte de la source (`--delete`), les fichiers inchangés ne sont pas retéléchargés. Accès SSH lu dans `.env`, chemins surchargeables (voir `.env.example`).
- **GLOBAL** : `npm run dev` (API + API Java + Web) ou `npm run dev:qa` (Web seul, pointé sur les API QA distantes). Lance `dev-console/server.js` : démarre le Postgres local (`docker-compose.dev.yml`), ouvre un tunnel SSH unique vers le NAS, puis les process applicatifs, et sert leurs logs en temps réel sur `http://localhost:4488` (filtre par process, clear, copier, redémarrage individuel — celui du panneau `db` redémarre le conteneur). Tout est arrêté au Ctrl+C, conteneur et tunnel compris ; le volume est conservé.
- **TUNNEL SSH** : les serveurs de jeu vivent dans la netns du conteneur `wireguard-games` sur le NAS et leurs ports d'administration ne sont pas publiés — rien n'est joignable depuis le poste sans tunnel. `dev-console` ouvre **une seule** connexion SSH portant toutes les redirections (constante `TUNNELS` en tête de `dev-console/server.js`, une ligne par serveur, port local = port distant : seul le host change, `127.0.0.1` en dev). `ssh -L` ne transporte que du TCP : les serveurs interrogés en A2S (UDP) ne sont pas tunnelables.

## Architecture Rules
- **Règle transversale** : respecter les patterns, composants et conventions déjà présents dans le monorepo. Ne pas introduire de variante locale ou de comportement maison lorsqu'un équivalent existe. Le code doit rester cohérent, maintenable, évolutif et organisé par responsabilité ; demander une clarification avant de choisir une architecture incertaine.
- **API (C#, `api/`)** :
    - Dapper sur SQL écrit à la main. Pas d'ORM.
    - Un use case = une classe ; s'il exige des droits, il hérite de `SecuredUseCase` (voir `api/docs/SECURITY.md`).
    - Un use case n'en appelle jamais un autre : le code commun va dans un service applicatif (`Application/Services`), sans contrôle de droits, que chaque use case appelle après le sien. Exemple : `ShoppingListReader`.
    - Les contrôleurs résolvent leurs use cases **par action** (`[FromServices]`), jamais dans leur constructeur.
    - Composition explicite par module (`<Module>Module.cs`), aucune découverte par réflexion.
    - Documentation : depuis le 11/11/2026, chaque module a son `README.md` à la racine de son dossier (modèle : `api/Modules/_MODULE_TEMPLATE.md`), tenu à jour par l'IA au fil du travail (état, user stories, modèle de données en tableaux, décisions). `api/docs/` ne reçoit plus de doc de module ; les existantes y restent tant qu'elles ne sont pas migrées.
- **API Java (`api-java/`)** :
    - JDBC pur (`JdbcTemplate`). JAMAIS de Hibernate/JPA.
    - Chaque Use Case est une classe @Service unique.
    - Invariants métier dans le Domain (0 dépendance).
- **WEB (Vue 3)** :
    - Composition API.
    - PicoCSS pour tout le styling (respecter `/web/doc/pico-css-variables-guide.md`).
    - Electron pour les modules Sniffer/Autofocus.

- **Outils pour assistant IA (MCP)** : toute fonctionnalité dont les données seraient utiles à un assistant IA livre son
  outil en même temps, toujours dans l'application (`web/src/modules/<Module>/aiTools/`), jamais dans l'API. Règles :
  `web/AGENTS.md`.

## Diagrammes
- Les diagrammes sont **régénérés à chaque `dotnet build`** (cible MSBuild `GenerateDiagrams`,
  incrémentale et sans effet sur le build en cas d'échec). À la main : `npm run api:diagrams`.
  Un dossier par sous-module : un diagramme Mermaid des modules et de
  leurs dépendances, puis un par sous-module avec ses types et les flèches de dépendance lues dans
  les constructeurs. Deux formats par diagramme : `.drawio`
  (éditable dans VS Code) et `.md` (bloc mermaid, rendu par GitHub). Voir
  `api/docs/diagrams/README.md`.

## Common Tasks
- **Route API (règle immuable)** : toute route **ajoutée, modifiée ou supprimée**, quelle que soit l'API (C# `api/`, Java `api-java/`, Node), doit être répercutée dans la collection Bruno (`bruno/`) dans le même commit. C'est le seul moyen de tester les routes à la main : une route livrée sans son entrée Bruno n'est pas testable, donc pas terminée.
- **Bruno — authentification** : dans `Tools API Core`, le bearer `{{authToken}}` (défini une seule fois, dans `opencollection.yml`) est lu dans l'environnement de collection sélectionné : chaque environnement (`Admin`, `Huiitre`…) a sa variable secrète `authToken`, vide dans le fichier, remplie par `Core/Auth/Login` (`bru.setEnvVar`, sans `persist`). Sur un 401, le script de collection relance `Core/Auth/Login` puis rappelle la route. Aucune variable d'exécution pour le jeton, aucun jeton en dur, jamais `setGlobalEnvVar`. Dossiers et routes protégées en `auth: inherit`, routes publiques ou internes en `auth: none`. Un hook pre-commit (`npm run hooks:install`, une fois par clone) lance `scripts/check-bruno-secrets.sh` : il refuse toute valeur sous une variable `secret: true` et tout JWT dans `bruno/` ; `npm run bruno:check-secrets` vérifie tout le dossier.
- **Migration BDD** : Ajouter un script dans `database/sql/V2.x.y__nom.sql`. L'IA l'applique elle-même sur le Postgres local de dev (`npm run db:migrate`), jamais sur la QA ni la prod. Tant que le fichier n'est ni commité ni poussé sur `qa`, on le modifie directement et on applique la modification à la main sur la base locale (puis `flyway repair` local, sinon la somme de contrôle bloque le `db:migrate` suivant) ; une fois commité, toute modification passe par un nouveau fichier versionné.
- **Tests** : l'IA teste sur le serveur de dev (`npm run dev`).
- **Nouvelle Feature** : Créer le Use Case dans l'API, le repository (Port/Adapter), puis le service/composant dans le Web.
- **Dépôt** : GitLab `tools/tools-app` (source de vérité) ; `github.com/huiitre/Tools-app` est un miroir public en lecture seule (push mirror), dont les releases sont celles que lisent l'appli Electron et la page Téléchargements.
- **CI** : toute la logique de la CI GitLab (`.gitlab-ci.yml`) est dans `scripts/ci/` (versions, contrôles, build Electron, release) ; le YAML ne fait que l'enchaîner. Aucun commit de bot : la version du web vient des tags `vX.Y.Z`, celle de l'API C# de ses commits. Contrôles avant tout build : `scripts/ci/check.sh <api|java|web>`. Images dans le registre GitLab (`registry.huiitre.fr/tools/tools-app/{api,api-java,web,db-migration}`), construites par le runner `image-build`. Historique de la migration : dépôt knowledge, `projets/tools/migration-gitlab.md`.
