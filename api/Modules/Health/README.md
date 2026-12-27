# Health

Suivi de santé personnel : pesées de l'utilisateur, avec son tour de taille s'il le mesure, et repas en texte libre. Front : `web/src/modules/Health/`.

## État

| Chantier | État |
|---|---|
| Sous-module `WeightLogs` repris de l'API Java | livré côté C#, route Java encore en place |
| Tour de taille `V2.101.0__health_weight_log_waist.sql` | appliquée en local |
| Front V1 (saisie, suivi, outils IA) | codé et essayé en local le 27/12/2026 |
| V2 : sous-module `Meals` (`V2.102.0__health_meal.sql`), saisie des repas et calendrier commun | codé et essayé en local le 27/12/2026 |
| Import du backup `V2.86.0__health_weight_log_import_backup.sql` | appliquée en local |

## User stories

### US-1 — Suivre mes pesées

**En tant qu'**utilisateur du module Health, **je veux** saisir, corriger, supprimer et lister mes pesées **afin de** suivre l'évolution de mon poids.

Critères d'acceptation :
- [x] La liste ne contient que mes pesées, de la plus récente à la plus ancienne.
- [x] Une pesée sans date est datée de maintenant.
- [x] La modification est partielle : un champ absent ou `null` est laissé tel quel.
- [x] Le tour de taille est facultatif ; `clearWaist: true` l'efface.
- [x] Cas d'erreur : poids absent → `400 WEIGHT_REQUIRED` ; poids nul ou négatif → `400 WEIGHT_MUST_BE_POSITIVE` ; tour de taille nul ou négatif → `400 WAIST_MUST_BE_POSITIVE`.
- [x] Cas d'erreur : pesée d'un autre ou inexistante → `404 WEIGHT_LOG_NOT_FOUND`.

Droits : USER dans le module Health.

### US-2 — Noter mes repas

**En tant qu'**utilisateur du module Health, **je veux** noter ce que je mange en texte libre **afin de** voir si une baisse de poids y correspond.

Critères d'acceptation :
- [x] Un repas a un jour, un moment (midi, soir, autre) et un texte ; ni heure, ni quantité, ni calories.
- [x] Plusieurs repas peuvent porter le même jour et le même moment.
- [x] La liste ne contient que mes repas, du plus récent au plus ancien.
- [x] Cas d'erreur : `400 MEAL_DATE_REQUIRED`, `MEAL_MOMENT_REQUIRED`, `MEAL_MOMENT_INVALID`, `MEAL_DESCRIPTION_REQUIRED`, `MEAL_DESCRIPTION_TOO_LONG`.
- [x] Cas d'erreur : repas d'un autre ou inexistant → `404 MEAL_NOT_FOUND`.

Droits : USER dans le module Health.

## Règles métier

- Le poids est strictement positif, le tour de taille aussi quand il est donné.
- Une note ne peut pas être effacée, seulement remplacée (comportement de l'API Java conservé).

## Modèle de données

Migrations : `V2.6.0__health.sql`, `V2.86.0__health_weight_log_import_backup.sql`, `V2.101.0__health_weight_log_waist.sql`, `V2.102.0__health_meal.sql`.

### `tools_health.weight_log`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `BIGSERIAL` | non | Clé primaire. |
| `user_id` | `BIGINT` | non | Propriétaire (`tools_core`), sans clé étrangère. |
| `logged_at` | `TIMESTAMPTZ` | non | Date de la mesure. |
| `weight` | `NUMERIC(5,2)` | non | Poids en kg. |
| `notes` | `TEXT` | oui | Commentaire libre. |
| `waist_cm` | `NUMERIC(5,1)` | oui | Tour de taille en cm. |
| `created_at`, `updated_at` | `TIMESTAMPTZ` | non | Traçabilité. |

| Contrainte | Garantit |
|---|---|
| `weight_log_weight_check` | Poids strictement positif. |
| `weight_log_waist_cm_check` | Tour de taille strictement positif. |

### `tools_health.meal`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `BIGSERIAL` | non | Clé primaire. |
| `user_id` | `BIGINT` | non | Propriétaire (`tools_core`), sans clé étrangère. |
| `eaten_on` | `DATE` | non | Jour du repas. |
| `moment` | `VARCHAR(10)` | non | `MIDI`, `SOIR` ou `AUTRE`. |
| `description` | `VARCHAR(500)` | non | Ce qui a été mangé. |
| `created_at`, `updated_at` | `TIMESTAMPTZ` | non | Traçabilité. |

## Routes

| Méthode | Route | Story | Droits |
|---|---|---|---|
| `GET` | `/weight-logs` | US-1 | USER Health |
| `POST` | `/weight-logs` | US-1 | USER Health |
| `PATCH` | `/weight-logs/{id}` | US-1 | USER Health |
| `DELETE` | `/weight-logs/{id}` | US-1 | USER Health |
| `GET` | `/meals` | US-2 | USER Health |
| `POST` | `/meals` | US-2 | USER Health |
| `PATCH` | `/meals/{id}` | US-2 | USER Health |
| `DELETE` | `/meals/{id}` | US-2 | USER Health |

## Décisions

- *10/12/2026* — Ressource introuvable en `404` (l'API Java répondait `400`), comme Todolists.
- *10/12/2026* — `logDate` en `DateTimeOffset` : une date reçue sans fuseau est lue dans le fuseau du serveur, comme l'API Java ; la réponse porte désormais son décalage (`+00:00`).
- *10/12/2026* — Composition dans `HealthTrackingModule` : `HealthModule` existe déjà dans `Core/Health` (sondes `/health`) et l'appel `AddHealthModule()` serait ambigu dans `Program.cs`.
- *27/12/2026* — Tour de taille saisi avec la pesée, dans la même ligne. Un champ `null` restant « inchangé » au `PATCH`, l'effacement passe par `clearWaist`.
- *27/12/2026* — Pas de table de repas enregistrés : les suggestions sont calculées dans le front à partir des repas déjà notés.
