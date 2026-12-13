# Elite Dangerous

Suivi d'expéditions Elite Dangerous : on importe un itinéraire Spansh, puis on coche systèmes et planètes au fil du voyage. Sous-module unique : `RoadToRiches/`, route `/elite-dangerous/expeditions`, table `tools_elite_dangerous.r2r_expedition`.

## État

| Chantier | État |
|---|---|
| Import Road to Riches (Spansh) | livré (24/08/2026) |
| Import de l'itinéraire touristique Spansh | codé le 12/12/2026, testé en unitaire et sur un export réel ; pas encore essayé dans le navigateur |
| Copie du système suivant à la validation (front) | codée le 12/12/2026, validée par l'utilisateur depuis l'overlay |
| Overlay de suivi (Electron) | codé et validé par l'utilisateur le 12/12/2026 (app dev) |

## User stories

### US-1 — Importer un itinéraire touristique

**En tant qu'** explorateur, **je veux** importer l'export JSON d'un itinéraire touristique Spansh avec la source « Spansh » **afin de** suivre une route de planètes ciblées (exobiologie) comme une route Road to Riches.

Critères d'acceptation :
- [x] Étant donné l'export JSON d'un itinéraire touristique, quand je l'importe, alors chaque étape devient un système avec ses planètes (nom, distance à l'arrivée).
- [x] Le système de départ, sans planète, n'apparaît pas dans la liste.
- [x] Cas d'erreur : un JSON qui n'est ni Road to Riches ni touristique est refusé (`R2R_INVALID_JSON_FORMAT`).

Droits : rôle `User`, module `EliteDangerous`.

### US-2 — Copier le système suivant à la validation

**En tant qu'** explorateur, **je veux** que valider une planète ou un système copie le nom du système suivant **afin de** le coller directement dans la carte de la galaxie.

Critères d'acceptation :
- [ ] Quand je coche une planète du système courant, le nom du système suivant est copié (toast « Copié : … »).
- [ ] Quand je coche un système entier, le nom du système suivant est copié.
- [ ] Au dernier système, rien n'est copié.

### US-4 — Faire avancer la route avec mes sauts (Electron)

**En tant qu'** explorateur, **je veux** que l'itinéraire suive ma position en jeu **afin de** ne plus valider les systèmes à la main.

Critères d'acceptation :
- [ ] Quand j'arrive sur une étape, elle devient l'étape en cours et le nom de la suivante est copié.
- [ ] Quand je quitte une étape, elle est terminée, même si toutes ses planètes ne sont pas cochées.
- [ ] Quand je saute plus loin dans la route, les étapes intermédiaires sont terminées.
- [ ] Dans un système hors itinéraire, rien ne change et rien n'est copié.
- [ ] Ouvrir la route suffit à la suivre, sans rien copier ; les sauts faits entre-temps sont rattrapés.
- [ ] « Arrêter le suivi » ferme l'overlay et est retenu pour cette route sur ce poste ; « Reprendre le suivi » repart de la même étape, avec ou sans overlay, en ignorant les sauts du détour.

### US-3 — Suivre la route dans un overlay au-dessus du jeu (Electron)

**En tant qu'** explorateur, **je veux** un overlay avec le système en cours et ses planètes **afin de** cocher ma progression sans quitter le jeu.

Critères d'acceptation :
- [x] Le bouton « Overlay » du suivi d'une expédition l'ouvre ; sur l'expédition affichée, il le ferme. Un seul overlay à la fois : une autre expédition remplace son contenu.
- [x] L'overlay reste ouvert en changeant de page ; la page reflète les cases cochées dans l'overlay, et inversement.
- [x] Titre « ◈ <nom de l'expédition> », croix pour fermer, cadenas (ouvert par défaut) qui fige sa position.
- [ ] Il affiche l'étape précédente (barrée), le système actuel avec ses planètes à cocher, et l'étape suivante ; un clic sur un nom le copie.
- [ ] Entre deux étapes, le système traversé est affiché « hors itinéraire ».
- [ ] Cocher toutes les planètes ne change pas de système : c'est le saut qui fait avancer (US-4). Plus de bouton « Système terminé ».
- [ ] Le fermer arrête aussi le suivi, le rouvrir le reprend. Quitter Tools ne compte pas comme un arrêt.

Front seulement (`web/src/modules/EliteDangerous/r2r/overlay/`), aucune route ajoutée.

## Règles métier

- Le format stocké est toujours celui de Road to Riches : le front ne lit qu'un format.
- Un export Road to Riches est stocké tel quel.

## Décisions

- *12/12/2026* — Une seule source « Spansh » : `SpanshJsonRouteImporter` reconnaît le format (`result` tableau = Road to Riches, `result.system_jumps` = touristique) plutôt qu'une source « spansh-tourist » à choisir, jugée inutile pour l'utilisateur.
- *12/12/2026* — L'itinéraire touristique est converti au format Road to Riches à l'import (`SpanshTouristRouteConverter`), parce que le front, l'affichage et le comptage SQL (`jsonb_array_length(route_data->'result')`) lisent ce format : rien d'autre n'a bougé.
- *12/12/2026* — Les champs absents de l'itinéraire touristique restent vides (`subtype` vide, valeurs à 0) : l'utilisateur veut voir les planètes, pas de valeurs.

- *12/12/2026* — La progression (cocher, terminer, enregistrer après 350 ms) vit dans `r2r.store` (`toggleBody`, `completeSystem`) : la page et l'overlay l'appellent, sans copie de la règle. L'état est appliqué tout de suite, seul l'appel à l'API attend.
- *12/12/2026* — L'expédition suivie (`trackedExpedition`) est le même objet que celle de la page quand c'est la même : `loadExpedition` la réutilise au lieu de la recharger.
- *13/12/2026* — `r2r.store` ne connaît pas l'overlay : il expose l'expédition suivie et `tracking` (étape précédente, système actuel, étape suivante), qu'une page peut afficher tel quel. `overlay/r2rOverlay.bridge.ts` (simple service, pas un store) le transmet à la fenêtre d'overlay et renvoie ses clics au store, sans calcul.
- *13/12/2026* — La route ouverte est suivie d'office, même en quittant la page, jusqu'à ce qu'une autre soit ouverte ou que l'utilisateur arrête le suivi (bouton de la page, ou fermeture de l'overlay) : un détour pour vendre ses données ne doit pas faire avancer la route. L'arrêt est retenu sur le poste (`utils/r2rPausedRoutes.ts`). Reprendre enregistre la même étape : les sauts du détour deviennent antérieurs à la sauvegarde, donc ignorés par le rattrapage. Une route affichée dans l'overlay garde la main tant qu'il est ouvert.
- *13/12/2026* — Le système suivant n'est copié qu'à l'arrivée d'un saut sur une étape : jamais en ouvrant l'overlay ni en démarrant le suivi (demande de l'utilisateur).
- *13/12/2026* — Cocher toutes les planètes termine le système depuis la page, pas depuis l'overlay (`toggleBody` / `checkBody`) : en jeu, c'est le saut qui fait avancer.

- *13/12/2026* — Le journal du jeu est lu par Electron et distribué aux domaines du front (`web/src/modules/EliteDangerous/shared/`, détail dans `web/AGENTS.md`) : journal → adaptateur → store métier. Socle de toutes les futures pages Elite, sans lien avec un sous-module ; premier domaine : la navigation (position, systèmes traversés, prochaine cible). Aucune route API.
- *13/12/2026* — L'expédition suivie avance toute seule avec la position en jeu (`r2r.store` lit le store de navigation, jamais le journal) : arriver sur une étape la rend courante et copie la suivante, la quitter la termine même si toutes ses planètes ne sont pas cochées, arriver plus loin termine les étapes d'avant, un système hors itinéraire ou une étape déjà faite ne change rien (`utils/r2rProgress.ts`). Les arrivées relues au démarrage sont ignorées.

## Hors périmètre

- Le CSV de l'itinéraire touristique : il ne contient que les noms de systèmes et les sauts.
