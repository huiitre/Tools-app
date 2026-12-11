# Health

Suivi de santé personnel : pour l'instant, l'historique des pesées de l'utilisateur. Aucun front.

## État

| Chantier | État |
|---|---|
| Sous-module `WeightLogs` repris de l'API Java | livré côté C#, route Java encore en place |
| Import du backup `V2.86.0__health_weight_log_import_backup.sql` | appliquée en local |

## User stories

### US-1 — Suivre mes pesées

**En tant qu'**utilisateur du module Health, **je veux** saisir, corriger, supprimer et lister mes pesées **afin de** suivre l'évolution de mon poids.

Critères d'acceptation :
- [x] La liste ne contient que mes pesées, de la plus récente à la plus ancienne.
- [x] Une pesée sans date est datée de maintenant.
- [x] La modification est partielle : un champ absent ou `null` est laissé tel quel.
- [x] Cas d'erreur : poids absent → `400 WEIGHT_REQUIRED` ; poids nul ou négatif → `400 WEIGHT_MUST_BE_POSITIVE`.
- [x] Cas d'erreur : pesée d'un autre ou inexistante → `404 WEIGHT_LOG_NOT_FOUND`.

Droits : USER dans le module Health.

## Règles métier

- Le poids est strictement positif.
- Une note ne peut pas être effacée, seulement remplacée (comportement de l'API Java conservé).

## Modèle de données

Migrations : `V2.6.0__health.sql`, `V2.86.0__health_weight_log_import_backup.sql`.

### `tools_health.weight_log`

| Colonne | Type | Null | Rôle |
|---|---|---|---|
| `id` | `BIGSERIAL` | non | Clé primaire. |
| `user_id` | `BIGINT` | non | Propriétaire (`tools_core`), sans clé étrangère. |
| `logged_at` | `TIMESTAMPTZ` | non | Date de la mesure. |
| `weight` | `NUMERIC(5,2)` | non | Poids en kg. |
| `notes` | `TEXT` | oui | Commentaire libre. |
| `created_at`, `updated_at` | `TIMESTAMPTZ` | non | Traçabilité. |

| Contrainte | Garantit |
|---|---|
| `weight_log_weight_check` | Poids strictement positif. |

## Routes

| Méthode | Route | Story | Droits |
|---|---|---|---|
| `GET` | `/weight-logs` | US-1 | USER Health |
| `POST` | `/weight-logs` | US-1 | USER Health |
| `PATCH` | `/weight-logs/{id}` | US-1 | USER Health |
| `DELETE` | `/weight-logs/{id}` | US-1 | USER Health |

## Décisions

- *10/12/2026* — Ressource introuvable en `404` (l'API Java répondait `400`), comme Todolists.
- *10/12/2026* — `logDate` en `DateTimeOffset` : une date reçue sans fuseau est lue dans le fuseau du serveur, comme l'API Java ; la réponse porte désormais son décalage (`+00:00`).
- *10/12/2026* — Composition dans `HealthTrackingModule` : `HealthModule` existe déjà dans `Core/Health` (sondes `/health`) et l'appel `AddHealthModule()` serait ambigu dans `Program.cs`.
