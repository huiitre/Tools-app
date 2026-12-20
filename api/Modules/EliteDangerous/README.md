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

### US-5 — Historique des prélèvements en base (V3, à faire, noté le 20/12/2026)

En tant que commandant, je veux que chaque prélèvement d'exobiologie soit enregistré en base, pour estimer ce que je
gagne à l'heure ou par jour.

- Chaque prélèvement (Log, Sample, Analyse) est enregistré avec : date et heure (horodatage du journal), espèce,
  variante, système, planète, montant attendu, ×5 attendu ou non. Garder un maximum d'informations.
- Rien n'est jamais supprimé, même à la mort : on peut compter les prélèvements perdus à une mort (`Died`).
- **Décision (20/12/2026) : les ventes réelles ne sont pas reliées aux prélèvements.** Une vente (`SellOrganicData`)
  ne dit ni le système ni la planète, et ses lignes arrivent dans un ordre quelconque (vérifié sur les 6 ventes du
  journal). L'appariement par espèce, variante et ×5 attendu tombait juste sur 29 groupes sur 30, mais jugé pas assez
  fiable par l'utilisateur. Les statistiques reposent donc sur les montants attendus.
- Ventes réelles dans une **autre table**, sans lien avec les prélèvements (accord de l'utilisateur, 20/12/2026) :
  date, station, montant réel (`SellOrganicData` : valeur et bonus de chaque ligne, exacts). Même rejeu sans doublon.
- Graphique envisagé : les prélèvements sur un mois (montants attendus cumulés), avec un point par vente réelle ; on
  voit quand on a vendu et si la vente correspond à peu près à ce qui a été prélevé.
- Le total « à vendre » du tableau de bord reste calculé depuis le journal, pas lu en base (décision du 20/12/2026) :
  le journal est la source et la base une copie (décalage possible : envoi en attente, hors connexion, API en panne) ;
  l'affichage doit marcher en jeu sans réseau ; le calcul est déjà vérifié identique à Elite Nexus. La base sert à ce
  qui dépasse la partie en cours : statistiques, historique consultable depuis le web.
- Faisabilité : tout est dans le journal, déjà relu en entier au démarrage de Tools. L'envoi peut être rejoué sans
  doublon (clé unique horodatage + espèce + astre + type de prélèvement) : ce qui a été fait Tools fermé ou hors
  connexion est rattrapé au lancement suivant, et l'historique depuis le premier journal peut être importé.
- Réalisation : nouvelle table et routes dans l'API C# (entrées Bruno), envoi depuis Tools.

### US-6 — Montant en jeu dans l'overlay (V3, à faire, pas urgent, noté le 20/12/2026)

En tant que commandant, je veux voir dans l'overlay ce que je perdrais en mourant : prélèvements et découvertes non
vendus (calculs du tableau de bord, depuis le journal). Petit, sans prendre de place.

### US-7 — Connaître un système avant le scan FSS (V3, à faire, noté le 20/12/2026)

En tant que commandant, je veux voir les astres déjà connus d'un système et leurs espèces probables dès mon arrivée,
avant mon scan FSS, à partir de toutes les sources externes fiables.

- Sources, toutes dans la V3 (décision de l'utilisateur : rien laissé de côté) :
  - **Spansh** (`GET https://spansh.co.uk/api/dump/{id64}`) : astres du système et leurs caractéristiques, donc la
    prédiction des espèces. Ne dit pas si un astre a été foulé.
  - **EDGalaxyData** (scans EDDN archivés, astre par astre) : foulé ou non. Service financé par Patreon sans limites
    publiées : peu d'astres par appel, une requête à la fois, cache d'un jour, désactivable (prudence d'Elite Nexus).
  - **EDDN en direct** : écoute permanente du flux des scans de tous les joueurs, versée dans une base de la galaxie ;
    côté API C# (écouteur toujours allumé). Le champ `WasFootfalled` n'y est que depuis le jeu 4.2.1 (fin septembre
    2025) et certains outils d'envoi le retirent (EDDiscovery, EDDLite, Materials Helper, EDOMH).
- Appels passés par l'API C# (cache, pas de blocage CORS depuis Tools), seulement à une arrivée en direct, jamais
  pendant la relecture de l'historique. Spansh : 10 s d'attente au plus, cache de quelques minutes.
- Affichage discret (lu rarement) : les astres connus s'ajoutent à la liste habituelle, avec leurs espèces probables et
  le filtre, marqués comme venant d'une source externe tant qu'ils ne sont pas scannés. Rien de connu, ou source muette :
  rien ne s'affiche.
- Le scan FSS du commandant remplace ces données (`Scan`, dont `WasFootfalled`) : le ×5 n'est incertain qu'entre
  l'arrivée et le scan de l'astre. Foulé inconnu : foulé si système habité, probablement pas si aucune donnée sur
  l'astre depuis Odyssey (2021), sinon inconnu.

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
- Idées écartées le 20/12/2026 (pas pour l'instant) : gains de la session calculés depuis le journal (les statistiques
  viendront de la base), historique des découvertes en base, alerte (vocale ou non) à l'arrivée dans un système pour une
  espèce de valeur (le filtre des astres suffit), premières découvertes du Codex, et relier les ventes réelles aux
  prélèvements (voir US-5).
- Recherche de planètes intactes à prélever (comme l'outil « untouched biology » d'Elite Nexus, sur Spansh) : un autre
  chantier, pas la V3.
