# Elite Dangerous

Itinéraires planifiés Elite Dangerous : on importe un itinéraire Spansh, puis on coche systèmes et planètes au fil du voyage. Sous-module unique : `Itineraries/` (ex-`RoadToRiches/`, renommé le 19/12/2026), route `/elite-dangerous/itineraries`, table `tools_elite_dangerous.itinerary`. « Road to Riches » ne désigne plus que le format d'export de Spansh (R2R), qui reste le format stocké.

## État

| Chantier | État |
|---|---|
| Import Road to Riches (Spansh) | livré (24/08/2026) |
| Import de l'itinéraire touristique Spansh | codé le 12/12/2026, testé en unitaire et sur un export réel ; pas encore essayé dans le navigateur |
| Copie du système suivant à la validation (front) | codée le 12/12/2026, validée par l'utilisateur depuis l'overlay |
| Overlay de suivi (Electron) | codé et validé par l'utilisateur le 12/12/2026 (app dev) |
| Renommage Road to Riches → itinéraires planifiés | codé le 19/12/2026 (API, front, base `V2.88.0`, Bruno) ; testé en local (build, tests, migration sans perte) ; pas encore essayé dans l'app |

## User stories

### US-1 — Importer un itinéraire touristique

**En tant qu'** explorateur, **je veux** importer l'export JSON d'un itinéraire touristique Spansh avec la source « Spansh » **afin de** suivre une route de planètes ciblées (exobiologie) comme une route Road to Riches.

Critères d'acceptation :
- [x] Étant donné l'export JSON d'un itinéraire touristique, quand je l'importe, alors chaque étape devient un système avec ses planètes (nom, distance à l'arrivée).
- [x] Le système de départ, sans planète, n'apparaît pas dans la liste.
- [x] Cas d'erreur : un JSON qui n'est ni Road to Riches ni touristique est refusé (`ITINERARY_INVALID_JSON_FORMAT`).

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
- [ ] Quand j'arrive sur l'étape suivante, celle en cours est terminée, même si toutes ses planètes ne sont pas cochées.
- [ ] Quitter une étape (détour pour vendre) ne la termine pas : ses planètes cochées sont gardées.
- [ ] Dans un système hors itinéraire ou une étape plus lointaine, rien ne change et rien n'est copié.
- [ ] La dernière étape se termine depuis la page : aucune arrivée ne peut la valider.
- [ ] Ouvrir la route suffit à la suivre, sans rien copier ; les sauts faits entre-temps sont rattrapés.
- [ ] « Arrêter le suivi » est retenu pour cette route sur ce poste : aucun saut n'est enregistré, même l'arrivée sur l'étape suivante. « Reprendre le suivi » repart de la même étape en ignorant ces sauts. L'overlay n'est pas touché.

### US-3 — Suivre la route dans un overlay au-dessus du jeu (Electron)

**En tant qu'** explorateur, **je veux** un overlay avec le système en cours et ses planètes **afin de** cocher ma progression sans quitter le jeu.

Critères d'acceptation :
- [x] Le bouton « Overlay » du suivi d'un itinéraire l'ouvre ; sur l'itinéraire affiché, il le ferme. Un seul overlay à la fois : un autre itinéraire remplace son contenu.
- [x] L'overlay reste ouvert en changeant de page ; la page reflète les cases cochées dans l'overlay, et inversement.
- [x] Titre « ◈ <nom de l'itinéraire> », croix pour fermer, cadenas (ouvert par défaut) qui fige sa position.
- [ ] Il affiche l'étape précédente (barrée), l'étape en cours avec ses planètes à cocher, et l'étape suivante ; un clic sur un nom le copie.
- [ ] Il ne montre jamais la position réelle : l'étape en cours porte « Actuel » si j'y suis, « Hors itinéraire » sinon.
- [ ] En haut, le statut du suivi : point vert « Suivi actif », point rouge « Suivi inactif ».
- [ ] Un clic sur ce statut arrête ou reprend le suivi, comme le bouton de la page (20/12/2026, affichage inchangé à la demande de l'utilisateur).
- [ ] Cocher toutes les planètes ne change pas de système : c'est le saut qui fait avancer (US-4). Plus de bouton « Système terminé ».
- [ ] L'ouvrir ou le fermer (bouton ou croix) ne change jamais le suivi.

Front seulement (`web/src/modules/EliteDangerous/itinerary/overlay/`), aucune route ajoutée.

## Règles métier

- Le format stocké est toujours celui de Road to Riches : le front ne lit qu'un format.
- Un export Road to Riches est stocké tel quel.

## Décisions

- *12/12/2026* — Une seule source « Spansh » : `SpanshJsonRouteImporter` reconnaît le format (`result` tableau = Road to Riches, `result.system_jumps` = touristique) plutôt qu'une source « spansh-tourist » à choisir, jugée inutile pour l'utilisateur.
- *12/12/2026* — L'itinéraire touristique est converti au format Road to Riches à l'import (`SpanshTouristRouteConverter`), parce que le front, l'affichage et le comptage SQL (`jsonb_array_length(route_data->'result')`) lisent ce format : rien d'autre n'a bougé.
- *12/12/2026* — Les champs absents de l'itinéraire touristique restent vides (`subtype` vide, valeurs à 0) : l'utilisateur veut voir les planètes, pas de valeurs.

- *12/12/2026* — La progression (cocher, terminer, enregistrer après 350 ms) vit dans `itinerary.store` (`toggleBody`, `completeSystem`) : la page et l'overlay l'appellent, sans copie de la règle. L'état est appliqué tout de suite, seul l'appel à l'API attend.
- *12/12/2026* — L'itinéraire suivi (`trackedItinerary`) est le même objet que celui de la page quand c'est le même : `loadItinerary` le réutilise au lieu de le recharger.
- *13/12/2026* — `itinerary.store` ne connaît pas l'overlay : il expose l'itinéraire affiché hors de la page (`displayedItinerary`, suivi ou non) et `displayedTracking` (statut du suivi, étape précédente, en cours, suivante). `overlay/itineraryOverlay.bridge.ts` (simple service, pas un store) le transmet à la fenêtre d'overlay et renvoie ses clics au store, sans calcul.
- *13/12/2026* — La route ouverte est suivie d'office, même en quittant la page, jusqu'à ce qu'une autre soit ouverte ou que l'utilisateur arrête le suivi (bouton de la page). L'arrêt est retenu sur le poste (`utils/itineraryPausedRoutes.ts`). Reprendre enregistre la même étape : les sauts du détour deviennent antérieurs à la sauvegarde, donc ignorés par le rattrapage. Une route affichée dans l'overlay garde la main tant qu'il est ouvert.
- *13/12/2026* — Le système suivant n'est copié qu'à l'arrivée d'un saut sur une étape : jamais en ouvrant l'overlay ni en démarrant le suivi (demande de l'utilisateur).
- *13/12/2026* — Cocher toutes les planètes termine le système depuis la page, pas depuis l'overlay (`toggleBody` / `checkBody`) : en jeu, c'est le saut qui fait avancer.

- *13/12/2026* — Le journal du jeu est lu par Electron et distribué aux domaines du front (`web/src/modules/EliteDangerous/journal/` et un dossier par sous-module depuis le 19/12/2026, détail dans `web/AGENTS.md`) : journal → adaptateur → store métier. Socle de toutes les futures pages Elite, sans lien avec un sous-module ; premier domaine : la navigation (position, systèmes traversés, prochaine cible). Aucune route API.
- *13/12/2026* — L'itinéraire suivi avance tout seul avec la position en jeu (`itinerary.store` lit le store de navigation, jamais le journal) : seule l'arrivée sur l'étape suivante termine celle en cours (`utils/itineraryProgress.ts`). Quitter une étape ne la termine pas, et une étape plus lointaine ne compte pas : la route tourne souvent dans une même zone, un détour pour vendre ses données en validerait des dizaines d'un coup.
- *13/12/2026* — L'affichage (overlay) et le suivi sont deux états indépendants du store : aucun des deux boutons ne touche à l'autre.
- *20/12/2026* — Le statut « Suivi actif / inactif » de l'overlay est cliquable (événement `toggle-tracking`) : le relais appelle `stopTracking` ou `trackItinerary`, comme `ItineraryTracker.vue`. Fermer l'overlay ne touche toujours pas au suivi.

- *19/12/2026* — Sous-module renommé « itinéraires planifiés » (`itinerary`) partout : un seul mot pour l'objet, et « route » réservé à la route tracée dans le jeu (`NavRoute.json`). Table renommée par `ALTER TABLE … RENAME` (`V2.88.0`) : les lignes, avancement compris, ne bougent pas. Codes d'erreur `R2R_*` → `ITINERARY_*` (`R2R_EXPEDITION_NOT_FOUND` → `ITINERARY_NOT_FOUND`). Réglages locaux repris sous le nouveau nom à la première lecture (`r2r_paused_routes`, `r2r_hide_done`, position d'overlay `elite-r2r`), code de reprise à retirer une fois Tools ouvert sur chaque poste.

## Hors périmètre

- Le CSV de l'itinéraire touristique : il ne contient que les noms de systèmes et les sauts.
