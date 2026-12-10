# Dofus

Outils Dofus 3 et Dofus Retro : versions et serveurs, catalogue d'objets, ateliers de craft,
Almanax, prix HDV et synchronisation des données du jeu. Repris de l'API Java
(`api-java/…/modules/dofus`) étape par étape ; tant qu'une étape n'est pas faite, sa route reste
servie par Java.

## État de la migration

Pendant toute la migration, la synchronisation Java continue d'alimenter `tools_dofus` et le C#
lit les mêmes tables. Le front bascule à chaque étape (`clientCoreDofus` au lieu de
`clientV3Dofus`) ; le code Java n'est supprimé qu'à l'étape 8.

| # | Étape | Routes | État |
|---|---|---|---|
| 1 | Socle + versions de jeu | `GET /dofus/game-versions`, `/dofus/game-servers` | livrée |
| 2 | Référentiels en lecture | `GET /dofus/item-types`, `/dofus/workshop/breeds`, `/dofus/workshop/jobs`, `/dofus/item/metadata/batch` | à faire |
| 3 | Catalogue | `GET /dofus/catalogue/search`, `/columns`, `/item/{itemId}/recipe` | à faire |
| 4a | Ateliers + tags | `/dofus/workshops`, `/dofus/workshop/tags`, tags d'atelier | à faire |
| 4b | Objets et ingrédients d'atelier | 6 routes | à faire |
| 4c | Liens, classes, métiers d'atelier, import | 8 routes | à faire |
| 5 | Almanax, planificateur 6 h, notifications | 5 routes | à faire |
| 6 | Prix HDV | `POST /dofus/item/prices`, `PUT /dofus/item/prices/batch` | à faire |
| 7 | Synchronisation Dofus 3 et Retro | `POST /dofus/{gameVersionId}/sync` | à faire |
| 8 | Suppression du code Java, du Bruno v3 et de `clientV3Dofus` | | à faire |

## Règles métier

- Toute donnée Dofus est rangée par version du jeu (`game_version`) ; les prix, par serveur
  (`game_server`).
- Le front envoie la version choisie dans `X-Game-Version-Id` et le serveur dans
  `X-Game-Serve-Id` (orthographe d'origine conservée, voir `DofusHeaders`).

## Modèle de données

Schéma `tools_dofus`, alimenté par la synchronisation.

### `tools_dofus.game_version`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `INTEGER` (identity) | non | 1 = Dofus Retro, 3 = Dofus 3. |
| `code` | `VARCHAR(50)` | non | Code unique (`retro`, `dofus3`). |
| `name` | `VARCHAR(100)` | non | Libellé. |

### `tools_dofus.game_server`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `INTEGER` (identity) | non | Clé primaire. |
| `game_version_id` | `INTEGER` | non | Version du serveur. |
| `name`, `code` | `TEXT` | non | Libellé et code. |

## Routes

| Méthode | Route | Droits |
|---|---|---|
| `GET` | `/dofus/game-versions` | READ_ONLY Dofus |
| `GET` | `/dofus/game-servers` (en-tête `X-Game-Version-Id` obligatoire) | READ_ONLY Dofus |

## Décisions

- *10/12/2026* — Chaque route C# est comparée à sa route Java sur la base de dev, avec le même
  jeton : corps JSON identiques exigés, hors écart listé ici.
- *10/12/2026* — En-tête de version absent ou invalide : `400 VALIDATION_FAILED` (format d'erreur
  standard de l'API C#) ; Java répondait aussi `400`, avec son propre format.
- *10/12/2026* — Serveurs triés par `id` (Java n'imposait aucun ordre ; résultat identique en base).
