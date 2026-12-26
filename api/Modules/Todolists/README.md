# Todolists

Listes de tâches personnelles : chaque utilisateur du module gère ses todolists et les todos qu'elles contiennent.

## État

| Chantier | État |
|---|---|
| Migration BDD | aucune : schéma `tools_todolist` existant (`V2.7.0__todolist.sql`) |
| API (8 routes) + Bruno | livrées le 29/11/2026, tests unitaires et d'intégration verts |
| Front | livré le 29/11/2026 (`web/src/modules/Todolist/`), voir `web/AGENTS.md` |
| Outils pour assistant IA (MCP) | codés le 26/12/2026 (`web/src/modules/Todolist/aiTools/`), aucune route ajoutée |
| Retrait de l'API Java | fait le 29/11/2026 |

## User stories

### US-1 — Gérer mes todolists

**En tant qu'**utilisateur du module, **je veux** créer, lister, modifier et supprimer mes todolists **afin d'**organiser mes tâches par thème.

Critères d'acceptation :
- [x] Création avec seul `name` obligatoire ; défauts : active, non favorite, `#FFFFFF`, ordre 0. `201` sans corps.
- [x] Liste triée par `displayOrder` puis `id`.
- [x] Modification partielle : un champ absent reste inchangé. `204`.
- [x] Suppression de la todolist et de ses todos. `204`.
- [x] Cas d'erreur : nom vide → `400 NAME_REQUIRED` ; couleur hors `#RGB`/`#RRGGBB` → `400 COLOR_HEX_INVALID` ; inactive et favorite → `400 INACTIVE_TODOLIST_CANNOT_BE_FAVORITE`.
- [x] Cas d'erreur : todolist inconnue ou d'un autre → `404 TODOLIST_NOT_FOUND`.

Droits : `USER` dans le module `todolist`.

### US-2 — Gérer les todos d'une todolist

**En tant qu'**utilisateur du module, **je veux** ajouter, lister, cocher, modifier et supprimer les todos d'une de mes todolists.

Critères d'acceptation :
- [x] Création avec seul `name` obligatoire ; un todo naît non terminé, priorité `NORMAL`, ordre 0. `201` sans corps.
- [x] Liste triée par `displayOrder` puis `id`.
- [x] Modification partielle (dont `completed`). `204`.
- [x] Cas d'erreur : nom vide → `400 TODO_NAME_REQUIRED` ; priorité inconnue → `400 TODO_PRIORITY_INVALID`.
- [x] Cas d'erreur : todolist inconnue ou d'un autre → `404 TODOLIST_NOT_FOUND` ; todo inconnu, d'une autre todolist ou d'un autre → `404 TODO_NOT_FOUND`.

Droits : `USER` dans le module `todolist`.

## Règles métier

- Une todolist inactive ne peut pas être favorite : vérifié sur l'état obtenu, après toutes les affectations.
- Une todolist ou un todo d'un autre utilisateur est introuvable (`404`), jamais interdit : son existence n'est pas divulguée.
- Le propriétaire n'est jamais dans la requête : c'est l'appelant authentifié. Le filtre est fait dans le use case et dans le SQL.
- Description de todo : champ `null` ou absent = inchangé ; une chaîne vide l'efface.

## Modèle de données

Migrations : `V2.7.0__todolist.sql`.

### `tools_todolist.todolist`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `BIGSERIAL` | non | Clé primaire. |
| `user_id` | `BIGINT` | non | Propriétaire (sans clé étrangère vers `tools_core`). |
| `name` | `VARCHAR(255)` | non | Nom. |
| `is_active` | `BOOLEAN` | non | Active, défaut vrai. |
| `is_favorite` | `BOOLEAN` | non | Favorite, défaut faux. |
| `color_hex` | `VARCHAR(7)` | oui | Couleur `#RGB` ou `#RRGGBB` ; toujours renseignée par l'API. |
| `display_order` | `INTEGER` | non | Ordre d'affichage. |
| `created_at`, `updated_at` | `TIMESTAMP` | non | `updated_at` mis à jour à chaque modification. |

### `tools_todolist.todo`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `BIGSERIAL` | non | Clé primaire. |
| `todolist_id` | `BIGINT` | non | Todolist parente. |
| `name` | `VARCHAR(255)` | non | Nom. |
| `description` | `TEXT` | oui | Détail libre. |
| `is_completed` | `BOOLEAN` | non | Terminé, défaut faux. |
| `priority` | `tools_todolist.todo_priority` | non | Enum Postgres `NORMAL`, `HAUT`, `URGENT`. |
| `display_order` | `INTEGER` | non | Ordre d'affichage. |
| `created_at`, `updated_at` | `TIMESTAMP` | non | `updated_at` mis à jour à chaque modification. |

| Contrainte | Garantit |
|---|---|
| `fk_todo_todolist` (`ON DELETE CASCADE`) | Les todos disparaissent avec leur todolist. |

## Routes

| Méthode | Route | Story | Droits |
|---|---|---|---|
| `GET` | `/todolists` | US-1 | USER todolist |
| `POST` | `/todolists` | US-1 | USER todolist |
| `PATCH` | `/todolists/{todolistId}` | US-1 | USER todolist |
| `DELETE` | `/todolists/{todolistId}` | US-1 | USER todolist |
| `GET` | `/todolists/{todolistId}/todos` | US-2 | USER todolist |
| `POST` | `/todolists/{todolistId}/todos` | US-2 | USER todolist |
| `PATCH` | `/todolists/{todolistId}/todos/{todoId}` | US-2 | USER todolist |
| `DELETE` | `/todolists/{todolistId}/todos/{todoId}` | US-2 | USER todolist |

## Décisions

- *29/11/2026* — Contrat JSON repris de l'ancienne API (`/api/v3/todolists`) : mêmes champs, `201`/`204` sans corps.
- *29/11/2026* — Ressource introuvable : `404` (convention de l'API) au lieu du `400` de l'ancienne API. `TODO_NOT_IN_TODOLIST` fusionné dans `TODO_NOT_FOUND`.
- *29/11/2026* — Lister les todos d'une todolist inconnue renvoie `404`, plus une liste vide.
- *29/11/2026* — Priorité exposée en texte (pas de convertisseur d'enum JSON global dans l'API) et validée par le domaine, insensible à la casse.
- *29/11/2026* — Suppression d'une todolist en une requête : la cascade SQL emporte les todos.
