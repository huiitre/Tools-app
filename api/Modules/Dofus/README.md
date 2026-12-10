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
| 2 | Référentiels en lecture | `GET /dofus/item-types`, `/dofus/workshop/breeds`, `/dofus/workshop/jobs`, `/dofus/item/metadata/batch` | livrée |
| 3 | Catalogue | `GET /dofus/catalogue/search`, `/columns`, `/item/{itemId}/recipe` | livrée |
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

### Référentiels lus à l'étape 2

`item_type` (types d'objets), `item` et `item_image` (une image par résolution X1/X2), `breed` et
`breed_image` (une tête par sexe, `MALE`/`FEMALE`), `job` (`icon_id` nullable). Les identifiants
de ces tables sont des `INTEGER` ou des `BIGINT` selon la table : un record lu par Dapper doit
reprendre le type exact de chaque colonne.

### Tables lues à l'étape 3

`recipe` (`item_id` = objet fabriqué, `ingredient_id`, `quantity`) ; zones de farm :
`monster_drop` (monstre → objet lâché), `monster` (`is_boss`), `monster_image`,
`monster_subarea`, `subarea`, `area`. Les zones de l'aire « Expéditions » sont exclues.

## Routes

| Méthode | Route | Droits |
|---|---|---|
| `GET` | `/dofus/game-versions` | READ_ONLY Dofus |
| `GET` | `/dofus/game-servers` (en-tête `X-Game-Version-Id` obligatoire) | READ_ONLY Dofus |
| `GET` | `/dofus/item-types` | READ_ONLY Dofus |
| `GET` | `/dofus/item/metadata/batch?assetIds=…` | READ_ONLY Dofus |
| `GET` | `/dofus/workshop/breeds` | USER Dofus |
| `GET` | `/dofus/workshop/jobs` | USER Dofus |

| `GET` | `/dofus/catalogue/search?q=&page=&pageSize=&sort=&dir=` | READ_ONLY Dofus |
| `GET` | `/dofus/catalogue/columns` | READ_ONLY global |
| `GET` | `/dofus/catalogue/item/{itemId}/recipe` | READ_ONLY Dofus |

Les référentiels exigent `X-Game-Version-Id` (sauf `game-versions`) ; le catalogue exige
`X-Game-Serve-Id` et en déduit la version (`400 GAME_SERVER_NOT_FOUND` si le serveur n'existe pas).

## Décisions

- *10/12/2026* — Chaque route C# est comparée à sa route Java sur la base de dev, avec le même
  jeton : corps JSON identiques exigés, hors écart listé ici.
- *10/12/2026* — En-tête de version absent ou invalide : `400 VALIDATION_FAILED` (format d'erreur
  standard de l'API C#) ; Java répondait aussi `400`, avec son propre format.
- *10/12/2026* — Serveurs triés par `id` (Java n'imposait aucun ordre ; résultat identique en base).
- *10/12/2026* — Sous-modules par référentiel (`ItemTypes`, `Items`, `Breeds`, `Jobs`) ; les URLs
  d'images sont produites dans l'infrastructure par `DofusAssetUrlBuilder` (mêmes chemins que Java).
- *10/12/2026* — Types d'objets triés par `id` : Java renvoyait l'ordre physique de la table (mêmes
  éléments, ordre différent) ; le seul écran qui s'en sert les retrie par nom.
- *10/12/2026* — Métadonnées d'objets : deux requêtes quel que soit le nombre d'objets (Java en
  faisait une par objet pour les images). `assetIds` accepté sous les deux formes de Spring.
- *10/12/2026* — Classes et métiers triés par nom en ordre ordinal, comme `String.compareTo`.
- *10/12/2026* — Images et zones de farm d'un objet chargées par `Items/Infrastructure/ItemDetailsLoader`
  (réutilisé par les ateliers) : 3 requêtes par liste d'objets, au lieu d'une par objet côté Java.
- *10/12/2026* — Zones de farm : la zone principale est celle qui a le plus de monstres. Java
  départageait les égalités par l'ordre d'itération de sa `HashMap` ; `JavaHashMapOrder` le reproduit
  (1 050 objets Dofus 3 concernés). À remplacer par un tri métier quand l'identité avec Java ne
  comptera plus.
- *10/12/2026* — Ingrédients d'une recette triés par `recipe.id` (Java : ordre physique, identique en base).
- *10/12/2026* — Recherche : `%` et `_` dans `q` restent des jokers `ILIKE`, comme côté Java.
