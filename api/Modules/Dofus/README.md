# Dofus

Outils Dofus 3 et Dofus Retro : versions et serveurs, catalogue d'objets, ateliers de craft,
Almanax, prix HDV et synchronisation des données du jeu. Repris de l'API Java étape par étape,
du 10 au 11/12/2026 ; le module Java a été supprimé à l'étape 8.

## État de la migration

Jusqu'à l'étape 7, la synchronisation Java alimentait `tools_dofus` et le C# lisait les mêmes
tables. Le front a basculé à chaque étape sur `clientCoreDofus` ; le code Java a été supprimé à
l'étape 8.

| # | Étape | Routes | État |
|---|---|---|---|
| 1 | Socle + versions de jeu | `GET /dofus/game-versions`, `/dofus/game-servers` | livrée |
| 2 | Référentiels en lecture | `GET /dofus/item-types`, `/dofus/workshop/breeds`, `/dofus/workshop/jobs`, `/dofus/item/metadata/batch` | livrée |
| 3 | Catalogue | `GET /dofus/catalogue/search`, `/columns`, `/item/{itemId}/recipe` | livrée |
| 4a | Ateliers + tags | `/dofus/workshops`, `/dofus/workshop/tags`, tags d'atelier | livrée |
| 4b | Objets et ingrédients d'atelier | 7 routes | livrée |
| 4c | Liens, classes, métiers d'atelier, import | 8 routes | livrée |
| 5 | Almanax, planificateur 6 h, notifications | 5 routes | livrée |
| 6 | Prix HDV | `POST /dofus/item/prices`, `PUT /dofus/item/prices/batch` | livrée |
| 7 | Synchronisation Dofus 3 et Retro | `POST /dofus/{gameVersionId}/sync` | livrée |
| 8 | Suppression du module Java, du Bruno v3 Dofus et de `clientV3Dofus` | | livrée |

## Règles métier

- Toute donnée Dofus est rangée par version du jeu (`game_version`) ; les prix, par serveur
  (`game_server`).
- Un atelier ou un tag appartient à un utilisateur et à une version ; deux ateliers (ou deux tags)
  d'une même version ne portent pas le même nom. Atelier : nom de 1 à 30 caractères, gardé tel quel,
  créé actif et non épinglé. Tag : nom de 1 à 20 caractères (mesuré avant d'ôter les espaces),
  couleur `#rgb` ou `#rrggbb`.
- Tout utilisateur du module peut ouvrir l'atelier d'un autre en lecture seule (`owner: false`) ;
  seul le propriétaire le modifie.
- Quantités d'un atelier (`WorkshopQuantities`) : un ingrédient direct vaut sa quantité de recette
  × la quantité de l'objet ; un sous-ingrédient, sa quantité de recette × le nombre de crafts de son
  parent, jusqu'à l'objet. Un ingrédient sorti de la recette compte 0.
- Crafter un ingrédient ajoute sous lui les ingrédients de sa recette et le compte obtenu en totalité
  (« je le crafte ») ; ne plus le crafter retire ses sous-ingrédients et le repasse à 0.
- Quantité obtenue saisie : plafonnée à la recette × la quantité de l'objet (ingrédient direct) ou
  × la quantité obtenue du parent (sous-ingrédient) ; ignorée sur un ingrédient crafté.
- Changer la quantité d'un objet : un ingrédient crafté garde la même proportion d'obtenu (division
  entière), un autre est ramené à son nouveau besoin s'il le dépasse.
- Liens d'un atelier (`WorkshopLinks`) : 3 au plus. `DOFUSBOOK` : trois formats d'URL acceptés, libellé
  déduit de l'URL (« Dofus Book » + code, identifiant ou slug). `CUSTOM` : http ou https avec un hôte,
  l'URL (telle que saisie) sert de libellé. Modifier un lien change l'URL et le titre, enregistrés sans
  les espaces autour, jamais la source.
- Classes et métiers d'un atelier : ceux de sa version seulement, les autres sont ignorés. Une classe
  prend la tête choisie pour l'atelier (`BreedSexes`).
- Importer l'atelier d'un autre (tout atelier de la version est lisible, donc importable) : nouvel
  atelier à moi avec ses objets à leur multiplicateur, dans le même ordre, ingrédients directs
  seulement, rien d'obtenu ; plus les classes, métiers, tags (les miens de cette version) et liens
  choisis. Tout ou rien.
- Almanax du jour (`AlmanaxCalendar`) : chaque almanax a des motifs de date « jour/mois/année », une
  partie pouvant valoir `*`. Le motif le plus précis l'emporte (date complète, puis jour et mois, puis
  mois seul) ; à égalité, l'almanax qui a le moins de motifs, puis le premier de la table. Calendrier
  d'aujourd'hui (date UTC) à dans deux ans inclus, offrandes en objets Dofus 3. Les balises
  `{{monsterRace,N::Nom}}` de la description deviennent `<b>Nom</b>`.
- Synchronisation (`Sync/`) : recharge une version depuis les fichiers de l'extracteur. Rien n'est
  supprimé, sauf les recettes de la version (réécrites), les images et liens des monstres (remplacés)
  et les ingrédients d'atelier sortis de leur recette. Un nom vide venu du jeu ne remplace pas celui
  de la base ; un objet d'un type inconnu est ignoré (signalé), une sous-zone d'une zone inconnue
  aussi (sans trace). Ateliers : chaque niveau existant est réaligné sur la recette actuelle (ajouts à
  0 obtenu, retraits), sans créer de niveau. Une image n'est enregistrée que si son fichier existe.
- Abonnement à un almanax : un par utilisateur et par almanax. Chaque jour à 6 h UTC, les abonnés de
  l'almanax du jour reçoivent une notification « Almanax - <nom> » (type INFO, corps : la description).
- Prix HDV : un prix par objet, serveur et utilisateur (le dernier envoyé remplace le précédent),
  partie décimale tronquée. Les prix capturés par le sniffer (`?source=capture`) sont enregistrés au
  nom du compte de capture (`tech@huiitre.fr`, `PriceSources.CaptureAccountEmail`) pour ne jamais
  écraser un prix saisi à la main. Prix communautaire : moyenne des 90 derniers jours, à défaut le
  plus récent ; prix de craft calculés en SQL sur deux niveaux d'ingrédients.
- Le front envoie la version choisie dans `X-Game-Version-Id` et le serveur dans
  `X-Game-Serve-Id` (orthographe d'origine conservée, voir `DofusHeaders`).

## Outils pour assistant IA (MCP, 25/12/2026)

Tout est dans l'application (`web/src/modules/Dofus/aiTools/`) ; l'API n'a rien de propre au MCP. Outils :

- Ateliers : `dofus_workshops`, `dofus_workshop`, `dofus_workshop_missing`, `dofus_create_workshop`, `dofus_set_obtained`.
- Objets : `dofus_search_items`, `dofus_item_recipe`, `dofus_item_prices`.
- Banque (Dofus Retro seulement, dernière lecture gardée sur le PC) : `dofus_bank`, `dofus_workshop_from_bank`.
- Almanax : `dofus_almanax`.
- Affichage par `tools_show_page` : `dofus_workshops`, `dofus_catalogue`, `dofus_almanax`, `dofus_bank`.

Ils portent sur le jeu et le serveur choisis en haut de Tools. Un prix inconnu compte 0 dans les coûts, l'outil le signale.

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

### Table des prix (étape 6)

| Table | Colonnes utiles |
|---|---|
| `item_price_user` | `item_id`, `game_server_id`, `user_id` (int), `price` (`double precision`), `created_at` (sans fuseau, UTC) ; unique `(item_id, game_server_id, user_id)` |

### Tables de l'almanax (étape 5)

| Table | Colonnes utiles |
|---|---|
| `almanax` | `id`, `asset_id`, `name`, `description` (balises du jeu), `dates` (`jsonb`, liste de motifs), `item_id`, `item_quantity` (nullables, jamais nuls en base) |
| `almanax_subscription` | `user_id`, `almanax_id`, `date` (jour choisi, non nul), unique `(user_id, almanax_id)` |

### Tables des ateliers (étape 4)

| Table | Colonnes utiles |
|---|---|
| `workshop` | `id`, `user_id`, `game_version_id` (`BIGINT`), `name`, `is_active` (nullable, défaut true), `is_pinned` |
| `workshop_tag` | `id`, `user_id`, `game_version_id`, `name`, `color` |
| `workshop_has_tag` | `workshop_id`, `tag_id` (clé primaire composée) |
| `workshop_item` | `id`, `workshop_id`, `item_id`, `quantity` (`INTEGER`) |
| `workshop_item_ingredient` | `id`, `workshop_item_id`, `item_id`, `parent_ingredient_id` (nullable), `quantity_obtained` |
| `workshop_link` | `id`, `workshop_id`, `source` (`DOFUSBOOK`, `CUSTOM`), `url`, `label`, `created_at` (heure locale sans fuseau, ordre d'affichage) |
| `workshop_has_breed` | `workshop_id`, `breed_id`, `sex` (`MALE`, `FEMALE`) |
| `workshop_has_job` | `workshop_id`, `job_id` |

Toutes les tables filles sont en `ON DELETE CASCADE` sur l'atelier, `workshop_has_tag` aussi sur le tag.

## Routes

| Méthode | Route | Droits |
|---|---|---|
| `GET` | `/dofus/game-versions` | READ_ONLY Dofus |
| `GET` | `/dofus/game-servers` (en-tête `X-Game-Version-Id` obligatoire) | READ_ONLY Dofus |
| `GET` | `/dofus/item-types` | READ_ONLY Dofus |
| `GET` | `/dofus/item/metadata/batch?assetIds=…` | READ_ONLY Dofus |
| `GET` | `/dofus/workshop/breeds` | USER Dofus |
| `GET` | `/dofus/workshop/jobs` | USER Dofus |
| `POST` | `/dofus/item/prices` (corps : `itemIds` ; en-tête `X-Game-Serve-Id` obligatoire) | READ_ONLY Dofus |
| `PUT` | `/dofus/item/prices/batch?source=` (en-tête `X-Game-Serve-Id` obligatoire) | USER Dofus |
| `GET` | `/dofus/almanax` | READ_ONLY Dofus |
| `GET` | `/dofus/almanax/subscriptions` | READ_ONLY Dofus |
| `POST` | `/dofus/almanax/subscriptions` (corps : `almanaxId`, `date`) | USER Dofus |
| `DELETE` | `/dofus/almanax/subscriptions/{almanaxId}` | USER Dofus |
| `POST` | `/dofus/almanax/subscriptions/admin/sync` | ADMIN Dofus |
| `POST` | `/dofus/{gameVersionId}/sync` | TECH Dofus |

| `GET` | `/dofus/catalogue/search?q=&page=&pageSize=&sort=&dir=` | READ_ONLY Dofus |
| `GET` | `/dofus/catalogue/columns` | READ_ONLY global |
| `GET` | `/dofus/catalogue/item/{itemId}/recipe` | READ_ONLY Dofus |

| `GET`, `POST` | `/dofus/workshops` | USER Dofus |
| `GET` | `/dofus/workshops/{id}` | USER Dofus (atelier de tout utilisateur) |
| `PATCH`, `DELETE` | `/dofus/workshops/{id}` | USER Dofus, propriétaire |
| `POST` | `/dofus/workshops/{id}/tags` (corps : liste d'ids) | USER Dofus, propriétaire |
| `DELETE` | `/dofus/workshops/{id}/tags/{tagId}` | USER Dofus, propriétaire |
| `GET` | `/dofus/workshops/{id}/items/search?query=` | USER Dofus |
| `POST` | `/dofus/workshops/{id}/items` (corps : liste d'ids d'objets) | USER Dofus, propriétaire |
| `DELETE` | `/dofus/workshops/{id}/items/{workshopItemId}` | USER Dofus, propriétaire |
| `PATCH` | `/dofus/workshops/{id}/items/{workshopItemId}/quantity/{quantity}` | USER Dofus, propriétaire |
| `POST` | `/dofus/workshops/{id}/items/{workshopItemId}/ingredients/{ingredientId}/craft` | USER Dofus, propriétaire |
| `DELETE` | `/dofus/workshops/{id}/ingredients/{ingredientId}/crafted` | USER Dofus, propriétaire |
| `PATCH` | `/dofus/workshops/{id}/ingredients/{ingredientId}/obtained/{quantity}` | USER Dofus, propriétaire |
| `POST` | `/dofus/workshops/{id}/links` | USER Dofus, propriétaire |
| `PUT`, `DELETE` | `/dofus/workshops/{id}/links/{linkId}` | USER Dofus, propriétaire |
| `POST` | `/dofus/workshops/{id}/breeds` (corps : liste d'ids) | USER Dofus, propriétaire |
| `DELETE` | `/dofus/workshops/{id}/breeds/{breedId}` | USER Dofus, propriétaire |
| `POST` | `/dofus/workshops/{id}/jobs` (corps : liste d'ids) | USER Dofus, propriétaire |
| `DELETE` | `/dofus/workshops/{id}/jobs/{jobId}` | USER Dofus, propriétaire |
| `POST` | `/dofus/workshops/{id}/import` | USER Dofus |
| `GET`, `POST` | `/dofus/workshop/tags` | USER Dofus |
| `PATCH`, `DELETE` | `/dofus/workshop/tags/{tagId}` | USER Dofus, propriétaire |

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
- *10/12/2026* — Ateliers : `Workshops/` (domaine `Workshop`, `WorkshopTag`, `WorkshopQuantities`),
  lecture par `PostgresWorkshopReader` en requêtes groupées (Java : plusieurs requêtes par atelier
  et par objet). Liste, détail (29 ateliers × 2 lecteurs) et écritures comparés à Java : identiques.
- *10/12/2026* — Codes HTTP des ateliers alignés sur l'API C# : introuvable `404` (Java : 400),
  nom déjà pris `409` (Java : 400), version inconnue à la création `400 GAME_VERSION_NOT_FOUND`
  (Java : 500). Messages identiques ; le front n'utilise que le message.
- *10/12/2026* — Poser des tags n'accepte que les tags de l'utilisateur ; un tag inconnu ou d'un
  autre est ignoré (Java posait ceux d'un autre et répondait 500 sur un tag inexistant).
- *10/12/2026* — Tags (liste et tags d'un atelier) dans l'ordre physique de la table (`ORDER BY
  ctid`) : Java ne triait pas, et cet ordre est celui qu'il renvoyait.
- *10/12/2026* — Objets d'atelier : règles de quantités dans `WorkshopQuantities` (domaine), écritures
  par `IWorkshopItemRepository`, réponses par `IWorkshopReader`. Scénario complet (ajout, quantité,
  craft sur deux niveaux, obtenus plafonnés, décraft, suppression) rejoué sur Java et C# : détail de
  l'atelier identique après chaque étape. Java ne trie ni objets ni ingrédients (ordre physique,
  qui bouge à chaque `UPDATE`) ; le front les retrie.
- *10/12/2026* — Écarts voulus sur les objets : objet inconnu de la version à l'ajout `400`
  (Java : 500), objet en double dans la liste ajouté une fois (Java : deux fois), ingrédient déjà
  crafté `409` (Java : sous-ingrédients ajoutés en double), quantité obtenue négative `400` (Java
  l'enregistrait et le détail de l'atelier répondait ensuite 400), objet ou ingrédient hors de
  l'atelier `404` (Java : 500 ou 400). Quantités en `int` dans l'URL (colonnes `INTEGER`).
- *11/12/2026* — Liens, classes, métiers et import : scénario rejoué sur deux ateliers jumeaux Java et
  C# (formats Dofusbook, 16 URL personnalisées limites, 4e lien, modifications, classes et métiers
  d'une autre version ou inconnus, import complet et refusé) : réponses et ateliers identiques après
  chaque étape. Règles des liens dans le domaine (`WorkshopLinks`), écritures par `IWorkshopRepository`.
- *11/12/2026* — Écarts voulus : lien, atelier ou atelier source introuvable `404` (Java : 400), nom
  déjà pris à l'import `409` (Java : 400), source de lien absente ou URL Dofusbook absente `400`
  (Java : 500). L'import est une seule transaction écrite directement par les dépôts (les use cases
  ouvrent chacun la leur, non imbriquable) ; les objets copiés gardent l'ordre de l'atelier source
  (Java : ordre aléatoire d'une `HashMap`).
- *11/12/2026* — Almanax : calendrier (731 jours, 2,5 Mo) et abonnements comparés à Java : identiques.
  Les notifications créées par la passe C# et par la passe Java pour le même abonné sont identiques
  (titre, corps, type, destinataire). La passe appelle directement `NotificationService` ; le
  planificateur Java est désactivé (bean retiré) pour ne pas notifier deux fois. Pas de rattrapage au
  démarrage, contrairement à Valorant : un redéploiement renverrait les notifications du jour.
- *11/12/2026* — Almanax, écarts voulus : déjà abonné `409` (Java : 400), pas abonné `404` (Java :
  400), almanax inconnu `404` et date absente `400` (Java : 500), déclenchement manuel réservé aux
  ADMIN du module (Java : ouvert à tout compte connecté, `@RequiredRole` n'y étant pas appliqué). Date
  du jour en UTC, comme l'API Java en production (en développement, elle tourne à l'heure de Paris).
- *11/12/2026* — La route interne `/internal/notifications` (`X-Internal-Token`) reste jusqu'à
  l'étape 8 : le déclenchement manuel Java l'utilise encore, et c'était son seul appelant.
- *11/12/2026* — Lecture d'un objet complet mise en commun (`Items/Infrastructure/ItemRows`) entre
  ateliers et almanax.
- *11/12/2026* — Prix HDV : requête de lecture reprise mot pour mot de Java ; réponses comparées sur
  800 objets, 4 utilisateurs et 3 serveurs : identiques, ordre des lignes compris. Écritures (saisie,
  capture, doublons dans un lot, décimaux, négatifs, source en casse libre) : état en base identique.
  Lot de 500 prix : ~0,07 s, comme Java. Écarts voulus : prix sans `itemId`/`price` `400`, objet ou
  serveur inconnu `404`/`400` sans rien enregistrer (Java : 500).
- *11/12/2026* — Adresse du compte de capture en constante (`PriceSources`) et non en configuration :
  côté Java elle n'était surchargée dans aucun environnement.
- *11/12/2026* — Synchronisation : fichiers lus en HTTP sur le CDN des assets (`tools_dofus/`), comme
  Palworld et Temtem, et non sur le disque ; présence des images vérifiée par `HEAD` (16 à la fois,
  3 essais), ~5 s pour toute la synchro Dofus 3 sur le CDN. Tout est lu avant d'écrire, puis une seule
  transaction (Java aussi). Le rapport `{subject, body}` garde le texte de Java mais donne toujours le
  détail dans le corps : Java l'écrivait au-delà de 100 lignes dans un fichier du conteneur que rien ne
  lisait. Appelants : les crons du NAS `update_data_doduda.sh` (Dofus 3) et `update_data_retro.sh`,
  qui envoient le rapport par mail, et Bruno.
- *11/12/2026* — Synchronisation comparée à Java sur la base de dev perturbée (types, objets, almanax,
  recettes, ateliers, zones, monstres, classes, métiers modifiés ou supprimés), les deux lisant le même
  miroir local des fichiers : base obtenue identique (identifiants et séquences compris) et rapports
  identiques, Dofus 3 et Retro, en première et en seconde passe. Écart voulu : version inconnue `404`
  (Java : 400).
- *11/12/2026* — Comme Java, aucun garde-fou contre un fichier vide : un `recipes.json` vide
  effacerait les recettes de la version et, au réalignement, les ingrédients d'atelier.
- *11/12/2026* — Étape 8 : module Java supprimé, avec tout ce qui ne servait qu'à lui (lecture disque
  des assets, mail, fichiers de rapport, émission de notifications vers `/internal/notifications`).
  La route C# `/internal/notifications` reste : c'est un alias de `POST /notifications` encore
  appelé par les scripts du NAS, à retirer avec `X-Internal-Token` (voir `Core/ApiKeys/README.md`).
