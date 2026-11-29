# Palworld

Données du jeu Palworld (Paldex, objets, passifs, marchands, reproduction, tierlist) et activité du
serveur de la communauté (guildes, bases, Pals possédés et leur historique), pour les joueurs du
module `palworld`.

## État

| Chantier | État |
|---|---|
| Migration BDD | aucune : schéma `tools_palworld` existant (`V2.42.0` → `V2.66.0`) |
| API (17 routes) + Bruno | livrées le 29/11/2026, reprises de l'API Java à signature identique |
| Validation | 15 routes de lecture comparées champ par champ à l'API Java sur la base locale le 29/11/2026 : identiques |
| Front | les 7 `fetch` Palworld passent par `clientCore` (29/11/2026) |
| Retrait de l'API Java | fait le 29/11/2026 |
| Volume des snapshots sur `tools_api` (prod) | à ajouter au déploiement (voir Décisions) |

## User stories

### US-1 — Consulter le catalogue du jeu

**En tant que** joueur, **je veux** consulter les Pals, objets, passifs et marchands **afin de**
préparer ma partie.

Critères d'acceptation :
- [x] `pals`, `items`, `passive-skills` et `shop/merchants` rendent le catalogue complet, mêmes champs que l'API Java.
- [x] Les images sont des URL construites par convention sur les assets (`img/pal/{tribe}.png`, etc.), sans vérifier que le fichier existe.

Droits : `READ_ONLY` dans le module `palworld`.

### US-2 — Calculer une reproduction

**En tant que** joueur, **je veux** connaître l'enfant d'un couple, les couples qui donnent un Pal
et les enfants possibles d'un Pal **afin de** planifier mes élevages.

Critères d'acceptation :
- [x] `breeding/result` applique les combinaisons fixes (y compris sexuées, dans les deux sens), sinon la formule du jeu.
- [x] `breeding/parents` et `breeding/as-parent` rendent toutes les combinaisons, `breeding/rules` les combinaisons fixes.
- [x] Cas d'erreur : paramètre absent ou non numérique → `400` ; sexe hors `Male`/`Female` → `400 PALWORLD_GENDER_INVALID` ; espèce inconnue → `404 PALWORLD_SPECIES_NOT_FOUND`.

Droits : `READ_ONLY` dans le module `palworld`.

### US-3 — Consulter la tierlist

**En tant que** joueur, **je veux** la tierlist par source et par catégorie, triée de S à D.

Droits : `READ_ONLY` dans le module `palworld`.

### US-4 — Suivre l'activité du serveur

**En tant que** joueur, **je veux** voir les guildes, leurs bases, les Pals possédés et l'historique
d'un Pal **afin de** suivre la progression du serveur.

Critères d'acceptation :
- [x] `guilds`, `inventory`, `bases/{baseId}/pals`, `pal-instances/{instanceId}/history`.
- [x] Cas d'erreur : identifiant non-UUID → `400` ; base inconnue → `200` avec une liste vide.

Droits : `READ_ONLY` dans le module `palworld`.

### US-5 — Synchroniser les données

**En tant que** script du NAS ou administrateur, **je veux** recharger le catalogue, la tierlist et
importer les snapshots du serveur.

Critères d'acceptation :
- [x] `POST /palworld/sync` relit tous les fichiers de l'extracteur avant d'écrire, puis applique tout dans une transaction.
- [x] Cas d'erreur : fichier source vide (`[]`, `{}`) → `503 PALWORLD_ASSET_EMPTY`, rien n'est écrit.
- [x] `POST /palworld/server-data/admin/sync` importe les snapshots en attente (un fichier = une transaction) et rend le rapport `filesImported` / `filesAlreadyImportedButNotMoved` / `filesFailed`.
- [x] Cas d'erreur : dossier des snapshots absent → `503 PALWORLD_SNAPSHOTS_UNAVAILABLE`.

Droits : `TECH` dans le module `palworld`.

## Règles métier

- Formule de reproduction : rang cible = `floor((rangA + rangB + 1) / 2)`, puis l'espèce éligible la plus proche ; à égalité, la priorité de reproduction la plus haute. Inéligibles : `ignoreCombi`, sans rang, enfants d'une combinaison fixe.
- Une combinaison fixe vaut dans les deux sens ; le sexe exigé suit le parent qui y correspond.
- Un snapshot n'est importé qu'une fois (`server_snapshot_import`) ; un fichier en échec reste dans le dossier, un fichier importé part dans `imported/`.
- L'import automatique tourne toutes les 5 minutes sur les fichiers de plus de 60 s, dans un seul environnement à la fois (prod) : il déplace les fichiers.

## Modèle de données

Migrations : `V2.42.0__palworld_module.sql` à `V2.66.0__palworld_presence_flags.sql` (les fichiers SQL font foi pour le détail des colonnes).

| Tables | Alimentées par | Rôle |
|---|---|---|
| `pal`, `pal_element`, `pal_active_skill`, `pal_passive_skill`, `pal_partner_skill`, `pal_partner_skill_rank`, `pal_drop`, `pal_work_suitability`, `pal_source` | `palworld/sync` | Paldex. |
| `element`, `work_suitability`, `work_priority`, `skill`, `skill_source`, `passive_skill`, `item` | `palworld/sync` | Référentiels du jeu. |
| `breeding_exception` | `palworld/sync` (`breeding.json`) | Combinaisons fixes de reproduction. |
| `merchant`, `merchant_offer` | `palworld/sync` | Marchands et leurs offres. |
| `pal_tier_ranking` | `tierlist/admin/sync` | Tierlist (remplacée en entier à chaque synchro). |
| `guild`, `player`, `base`, `pal_instance`, `pal_instance_snapshot`, `server_snapshot_import` | import des snapshots | Activité du serveur ; `is_present` marque ce qui a disparu du dernier snapshot. |

## Routes

| Méthode | Route | Story | Droits |
|---|---|---|---|
| `GET` | `/palworld/pals` | US-1 | `READ_ONLY` |
| `GET` | `/palworld/items` | US-1 | `READ_ONLY` |
| `GET` | `/palworld/passive-skills` | US-1 | `READ_ONLY` |
| `GET` | `/palworld/shop/merchants` | US-1 | `READ_ONLY` |
| `GET` | `/palworld/breeding/result?parentA=&parentB=&genderA=&genderB=` | US-2 | `READ_ONLY` |
| `GET` | `/palworld/breeding/parents?child=` | US-2 | `READ_ONLY` |
| `GET` | `/palworld/breeding/as-parent?pal=` | US-2 | `READ_ONLY` |
| `GET` | `/palworld/breeding/rules` | US-2 | `READ_ONLY` |
| `GET` | `/palworld/tierlist` | US-3 | `READ_ONLY` |
| `GET` | `/palworld/server-data/guilds` | US-4 | `READ_ONLY` |
| `GET` | `/palworld/server-data/inventory` | US-4 | `READ_ONLY` |
| `GET` | `/palworld/server-data/bases/{baseId}/pals` | US-4 | `READ_ONLY` |
| `GET` | `/palworld/server-data/pal-instances/{instanceId}/history` | US-4 | `READ_ONLY` |
| `POST` | `/palworld/sync` | US-5 | `TECH` |
| `POST` | `/palworld/tierlist/admin/sync` | US-5 | `TECH` |
| `POST` | `/palworld/server-data/admin/sync` | US-5 | `TECH` |

## Décisions

- *29/11/2026* — Reprise de l'API Java à signature identique (chemins, paramètres, JSON) ; seule la base change (`/api/v3` → `/api/core`).
- *29/11/2026* — Espèce inconnue en reproduction : `404` au lieu du `400` Java, parce qu'il s'agit d'une ressource introuvable.
- *29/11/2026* — `server-data/admin/sync` exige `TECH` (la route Java n'avait aucun contrôle de rôle).
- *29/11/2026* — La synchro refuse un fichier source vide : `pals.json` est publié vide depuis le 12/09/2026, la synchro Java l'aurait appliqué et vidé le Paldex.
- *29/11/2026* — Images par convention de nommage, comme les autres modules : l'API lit les assets en HTTP et ne peut pas lister les dossiers. Une image absente donne une URL en 404 au lieu de `null`.
- *29/11/2026* — Les snapshots sont lus sur disque (`Palworld:ServerData:Path`), activé en prod seulement : le conteneur `tools_api` doit monter `/data/docker/tools/tools_palworld_server_data_extractor/data/json:/data/tools_palworld_server_data_extractor/data/json`. QA reste désactivée, elle partage le dossier.

## Hors périmètre

- `GET /palworld/work-priorities` et le calcul de chemin d'élevage côté serveur (`GetBreedingPathUseCase`) : code mort côté Java, non repris.
