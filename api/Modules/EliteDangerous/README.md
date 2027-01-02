# Elite Dangerous

Itinéraires planifiés Elite Dangerous : on importe un itinéraire Spansh, puis on coche systèmes et planètes au fil du voyage. Sous-module `Itineraries/` (ex-`RoadToRiches/`, renommé le 19/12/2026), route `/elite-dangerous/itineraries`, table `tools_elite_dangerous.itinerary`. « Road to Riches » ne désigne plus qu'une page de Spansh ; le format stocké est le format commun décrit dans « Règles métier ».

## État

| Chantier | État |
|---|---|
| Import Road to Riches (Spansh) | livré (24/08/2026) |
| Import de l'itinéraire touristique Spansh | codé le 12/12/2026, testé en unitaire et sur un export réel ; pas encore essayé dans le navigateur |
| Copie du système suivant à la validation (front) | codée le 12/12/2026, validée par l'utilisateur depuis l'overlay |
| Overlay de suivi (Electron) | codé et validé par l'utilisateur le 12/12/2026 (app dev) |
| Historique d'exobiologie (US-5 : enregistrement + onglet Statistiques) | codé le 20/12/2026 : API, `V2.89.0` appliquée en local, Bruno, envoi depuis Electron (vérifié en dev : 1 commandant, 583 prélèvements, 124 lignes de vente en base), lecture vérifiée sur la base de dev (décembre : 71 analyses, 4 ventes, 4 135 202 800 cr) ; onglet v0.2 (ECharts, zoom) vu en capture (Chrome headless, données réelles, clair et sombre) ; pas encore ouvert par l'utilisateur dans l'app |
| Astres connus avant le scan FSS (US-7 : Spansh, EDSM en secours, foulé par EDGalaxyData) | codé le 20/12/2026 : API (sous-module `Galaxy`), Bruno, front (arrivée en direct) ; tests API et web ; adaptateurs vérifiés contre les vrais sites ; rendu vu en capture sur données Spansh réelles ; pas encore vu en jeu |
| Fleet carrier (US-9 : état, itinéraire, saut, prévision, alerte, carte) | codé le 23/12/2026 : API (sous-module `FleetCarriers`), `V2.91.0` appliquée en local, Bruno, front ; tests API et web ; rejoué de bout en bout (navigateur, API, base locale) avec le journal des 21 et 22/12/2026 ; pas encore vu en jeu |
| Renommage Road to Riches → itinéraires planifiés | codé le 19/12/2026 (API, front, base `V2.88.0`, Bruno) ; testé en local (build, tests, migration sans perte) ; pas encore essayé dans l'app |
| Données de référence (extracteur + synchro en base) | extracteur livré en prod le 23/12/2026 (`Extraction/`, passe quotidienne à 4 h, prod seulement) ; synchro codée le 23/12/2026 (`Sync/`, `V2.92.0` appliquée en local, Bruno), testée en dev : 825 objets, 1 260 modules, 34 ingénieurs, 1 172 recettes, seconde passe sans changement |
| Ingénierie, lot 1 : état du commandant en base | codé le 23/12/2026 : API (sous-module `Engineering`, `Commanders` depuis le 28/12/2026, `V2.94.0` appliquée en local), Bruno, adaptateur du journal (`web/.../engineering/`) ; stock recalculé sur le journal réel du 21/12 sans aucun écart avec les relevés du jeu ; vérifié depuis l'app Electron de dev : 61 matériaux identiques à Elite Nexus, 25 ingénieurs, 9 vaisseaux (6 équipés, immatriculations comprises) |
| Ingénierie, lot 2 : page Ingénierie et wishlist | codé le 24/12/2026, validé dans l'app : vaisseaux et modules (amélioration actuelle reconnue par les codes du journal), choix plan / essais par grade / expérimental, wishlist en base (`V2.95.0`). Reste : page plan libre (hors vaisseau) |
| Ingénierie, lot 3 : liste de courses | codé le 24/12/2026 : matériaux de la wishlist comparés au stock, ingénieurs de chaque ligne, filtre par vaisseau, modification d'une ligne ; tests, vraies données de la base locale et captures Chrome ; pas encore essayé dans l'app |
| Ingénierie, lot 4 : échanges de matériaux | codé le 24/12/2026 : échanges conseillés par type de courtier avec le seul surplus, recalculés à chaque ramassage ; tests, vraies données de la base locale et captures Chrome ; pas encore essayé dans l'app |
| Ingénierie : courtier le plus proche | codé le 27/12/2026 : services `ShoppingListReader` (liste de courses, commun à trois use cases) et `NearestTraderFinder` (cache, panne de Spansh) ; `GET engineering/nearest-traders`, une demande à Spansh par famille qui a un échange à faire (aucun échange : aucune demande), au lancement et à chaque changement de système, page ouverte ou non ; grande plateforme exigée, réponse gardée un jour par position, Spansh en panne : ligne absente ; Bruno, sans migration ; tests, vrai Spansh et captures Chrome ; pas encore essayé dans l'app. 02/01/2027 : les 5 plus proches par famille, dans l'ordre, pour le bouton « suivant » (Spansh déduit le type du courtier et peut se tromper) |
| Ingénierie : overlay de la liste de courses (front) | codé le 27/12/2026 : bouton sur la liste de courses, dans l'application seulement ; courtiers, échanges et reste à trouver de l'onglet choisi ; tests, captures Chrome et hôte des overlays sur écran virtuel ; pas encore essayé en jeu. 28/12/2026 : bouton pour masquer les échanges (mémorisé, affichés par défaut) et manque par famille à côté de son titre, même sans échange possible ; tests et captures Chrome. 31/12/2026 : second bouton pour masquer « Reste à trouver » (mémorisé, affiché par défaut) ; tests et essai dans Chrome |
| Tableau de bord : bloc « À bord » | codé le 27/12/2026 : matériaux possédés par type et soute (drones compris), en direct du journal ; `GET engineering/items` (noms, familles, grades), Bruno, sans migration ; tests et captures Chrome avec le vrai journal ; pas encore essayé en jeu |
| Ingénierie, lot 5 : à pied, synthèse, courtiers en technologie | codé le 24/12/2026 : onglet « Autres recettes » (206 recettes, recherche, quantité), même wishlist et même liste de courses, casier Odyssey et soute comptés, `V2.96.0` appliquée en local, Bruno ; tests, vraies données de la base locale et captures Chrome ; pas encore essayé dans l'app |
| Ingénierie, lot 6 : ordre de passage et déblocages | codé le 24/12/2026 : onglet « Ingénieurs » (visites ordonnées depuis la position du commandant, déblocages utiles à la wishlist, état des 38 ingénieurs), Bruno ; tests, vraies données de la base locale et captures Chrome ; pas encore essayé dans l'app |
| Ingénierie : ce qui est faisable | codé le 01/01/2027 : chaque ligne de la liste de courses dit si elle est prête (`readiness`), échanges qui finissent d'abord des modules, ordre de passage par vaisseau ou projet, déplacé de l'onglet « Ingénieurs » à la liste de courses ; tests, vraie wishlist rejouée et captures Chrome ; pas encore essayé dans l'app ; 01/01/2027 : échanges calculés par un solveur (OR-Tools), 149 stocks réels rejoués, pas encore essayé dans l'app |
| Ingénierie, lot 7 : projets de vaisseau | codé le 24/12/2026 : sous-module `Outfitting`, `V2.97.0` appliquée en local, Bruno ; onglet Vaisseaux en trois listes (mes vaisseaux, mes projets, tous les vaisseaux), choix des modules et améliorations, fiche complète recalculée à chaque changement, wishlist mise à jour à l'enregistrement ; chiffres vérifiés contre Coriolis (343 équipements) et contre le journal (masse, saut et soute des 6 vaisseaux) ; captures Chrome sur données réelles ; pas encore essayé dans l'app. 31/12/2026 : taille maximum affichée à côté de chaque emplacement (éditeur, vaisseaux possédés, comparateur), sauf blindage |
| Recherche (US-10 : corps célestes, recherches enregistrées, création d'itinéraire) | codé le 25/12/2026 : API (sous-module `Searches`), `V2.98.0` appliquée en local, Bruno, page « Recherche » ; tests API et web, vrai Spansh et base locale (172 planètes en moins d'une seconde, itinéraire de 131 étapes en 1,3 s), page essayée dans Chrome avec ces réponses ; pas encore essayé dans l'app |
| Trajet d'un système à un autre (US-12) | codé le 26/12/2026 : API (`Searches`), Bruno, sous-onglet « Trajet » de la Recherche, overlay propre aux trajets, outils IA, sans migration ; tests API et web, vrai Spansh et base locale (Caspian, 7 550 al : 20 sauts, 63 s), page et overlay vus dans Chrome ; pas encore essayé dans l'app |
| Textes du jeu (français et anglais) | codé le 02/01/2027 : sous-module `GameTexts`, table `game_text`, Bruno, collecteur unique du journal ; tests, essai sur la base locale et les journaux réels ; pas encore vu en jeu |
| Tous les types d'itinéraires Spansh (US-8) | codé le 23/12/2026 : API, `V2.90.0` appliquée en local, Bruno, front, overlay ; tests API et web, SQL vérifié sur la base locale, rendu vu en capture (Chrome sans écran, vrais exports) ; suivi vérifié en rejouant le journal réel sur la route exact plotter ; validé par l'utilisateur dans l'app le 23/12/2026 |
| Missions en cours (US-13 : tableau de bord et overlay) | codé le 28/12/2026 : front seul, sans API ni migration ; tests, vraies missions du journal rejouées (cibles comptées justes sur les 4 missions de massacre finies), captures Chrome ; pas encore vu en jeu |
| Nouveaux modules d'un projet de vaisseau | codé le 28/12/2026 : front seul, sans API ni migration ; tests, réserve rejouée sur les vrais journaux (135 relevés sur 135 justes), essai dans Chrome ; pas encore vu en jeu |
| Où acheter les nouveaux modules d'un projet | codé le 30/12/2026 : `POST outfitting/module-sellers` (Spansh), sans migration, Bruno, bloc sous les nouveaux modules, outil IA ; tests API et web, vrai Spansh (projet réel, Sol, Colonia), page essayée dans Chrome ; pas encore vu en jeu ; 01/01/2027 : vaisseau, permis et page Spansh (`POST outfitting/seller-search-page`), essayés sur le vrai Spansh et dans Chrome |
| Écoute d'EDDN (socle) | codé le 30/12/2026 : sous-module `Eddn`, sans migration, Bruno ; écoute, comptage par type, réglage des administrateurs ; tests API et vrai flux EDDN (environ 1 150 messages par minute, coupure et reprise par le réglage) |
| Relevés Powerplay (EDDN) | codé le 30/12/2026 : sous-module `Powerplay`, `V2.103.0` appliquée en local ; dernier état par système et un relevé par jour, conservation réglable, nettoyage quotidien ; tests et vrai flux sur la base locale (0,6 ms par relevé) ; aucune route ni page pour l'instant |
| Marchés des stations (EDDN) | codé le 30/12/2026 : sous-module `Markets`, `V2.104.0` appliquée en local ; stations et dernier état de leur marché ; tests, vrai flux et mesure sur la base locale (1 à 2 ms par marché de 120 marchandises) ; aucune route ni page pour l'instant |
| Débit d'EDDN en direct | codé le 30/12/2026 : indicateur « EDDN N/min » dans l'en-tête d'Elite (front `eddn/`), `GET /elite-dangerous/eddn/activity`, Bruno ; réception coupée sur le poste dans Paramètres, bloc Synchronisation ; tests API et web, vrai flux dans Chrome (coupure, reprise, redémarrage de l'API) |
| Import depuis Spansh | codé le 31/12/2026 : sous-module `SpanshImports`, `V2.105.0` appliquée en local, Bruno ; bouton des administrateurs dans Paramètres, avancement en direct, arrêt, limite d'âge ; tests et import partiel réel dans Chrome (450 marchés par seconde sur le PC, environ 21 minutes estimées en entier) |
| Page Powerplay | codé le 31/12/2026 : `GET /elite-dangerous/powerplay/systems`, `GET /elite-dangerous/markets/rare-goods` et `cheap-goods-buyers`, `markets/stations`, sujet `elite.powerplay`, `V2.106.0` à `V2.110.0` appliquées en local, Bruno ; sous-onglet Recherche > Powerplay (front `powerplay/`), étapes de chaque tâche ; tests API et web, vraies données dans Chrome ; pas encore vu en jeu |

## User stories

### US-13 — Suivre mes missions en cours (codée le 28/12/2026)

**En tant que** commandant, **je veux** voir mes missions en cours au-dessus du jeu et choisir lesquelles **afin de** ne pas ouvrir le panneau du jeu, sans encombrer l'overlay quand je fais autre chose.

- Tableau de bord, au-dessus des astres : toutes les missions, une case chacune, et un bouton « Overlay ». Bloc absent sans mission, replié par défaut.
- Overlay à part, qui peut se coller à l'overlay principal : les missions cochées. Sans aucune, il disparaît et revient avec la prochaine. Rouvert au lancement s'il était affiché.
- Par mission : titre, temps restant (orange sous 2 h), destination à copier, récompense annoncée, avancement. Donneur sur la page seulement.
- Tri : à rendre d'abord, puis la première à expirer.
- Une nouvelle mission est cochée d'office. Seules les missions décochées sont retenues, par commandant ; fermer l'overlay garde les cases.
- Une mission finie, échouée ou abandonnée est oubliée du stockage local, une fois l'historique relu ou en direct.
- Mission de permis (`MISSION_genericPermit1`, 29/12/2026) : jamais montrée, le permis est obtenu dès l'acceptation et le jeu n'écrit aucune fin.
- Marchandise à réunir (29/12/2026) : « 400 / 755 Thorium » d'après la soute du vaisseau piloté, puis « À déposer » (mission d'escadrille, par le dépôt de la mission) ou « À livrer ». Le fleet carrier ne compte pas. Deux missions pour la même marchandise : celle qui expire en premier est servie d'abord. Marchandise fournie par la station : même suivi, pas encore vu en jeu.
- Cibles abattues : comptées par les primes, et pour une cible non recherchée (mission illégale) par le meurtre, dont la victime donne la faction lue à son scan (29/12/2026). Limite : un vaisseau de la faction visée qui n'est pas une cible de la mission compte aussi, le jeu ne les distingue pas dans le journal.
- Outil IA `elite_missions`, en lecture.

### US-12 — Calculer un trajet (codée le 26/12/2026)

**En tant que** commandant, **je veux** calculer un long trajet avec mon vaisseau **afin de** le suivre sans passer par le site de Spansh.

- Sous-onglet « Trajet » de la Recherche : départ (vide = position actuelle), arrivée, « Utiliser les étoiles à neutrons », « Plein à chaque
  étoile écopable » (cochées par défaut, retenues sur le poste).
- Vaisseau piloté, avec ses améliorations et sa cargaison ; départ réservoir plein. Choisir un autre vaisseau : écarté pour l'instant.
- Résultat avant création : sauts, étoiles à neutrons, pleins, distance. « Créer l'itinéraire » l'enregistre et ouvre sa page.
- Un trajet créé ici est effacé à l'arrivée, même survenue Tools fermé, s'il est suivi. Une route importée reste dans la liste.
- Overlay d'un trajet (importé ou non) : quoi faire avant de sauter (plein, puis surcharge), distance et étoile du prochain système, 10
  prochaines étoiles en points, sauts faits et distance restante. Les autres types gardent leur affichage.
- Écarté : injections FSD, étapes intermédiaires, choix de l'algorithme, carburant prévu.

### US-11 — Interroger Elite avec un assistant IA (codée le 25/12/2026)

**En tant que** joueur, **je veux** demander à mon assistant IA où j'en suis **afin de** ne pas quitter le jeu.

Tout est dans l'application (`web/src/modules/EliteDangerous/aiTools/`) ; l'API n'a rien de propre au MCP. Outils :

- Itinéraires : `elite_routes`, `elite_current_route`, `elite_follow_route`, `elite_rename_route`.
- Recherche : `elite_search_bodies`, `elite_check_first_footfall`, `elite_create_route`, `elite_save_search`.
- Trajet : `elite_plan_travel`, `elite_create_travel_route`.
- Ingénierie : `elite_wishlist`, `elite_material_trades`, `elite_engineers_plan`, `elite_engineer_works`, `elite_update_wishlist`.
- Vaisseaux : `elite_ship_builds`, `elite_compare_ships`, `elite_module_sellers`, `elite_slot_modules`, `elite_save_ship_build`.
- Fleet carrier : `elite_fleet_carrier`, `elite_carrier_route`.
- Exobiologie : `elite_unsold_samples`, `elite_current_system_biology`.
- Missions : `elite_missions` (US-13).
- Affichage (« montre-moi… ») : outil commun `tools_show_page`, pages d'Elite dans `elitePages.ts`.

Écarté par l'utilisateur : cocher une planète.

### US-10 — Chercher dans la galaxie (codée le 25/12/2026)

En tant que commandant, je cherche des corps célestes depuis Tools et j'en fais un itinéraire planifié, sans passer par le site de Spansh.

- Une page « Recherche », un sous-onglet par type de recherche, chacun avec son adresse, son formulaire et son use case. Fait : corps célestes, systèmes (01/01/2027).
  Prévus : itinéraires, trajets commerciaux, fleet carrier, stations. Pas de moteur de recherche universel.
- Tous les critères sont préremplis et modifiables. Départ rempli avec le système actuel à l'ouverture de la page, sans
  suivre les sauts ensuite ni écraser une saisie ; vide dans un navigateur. Sa position part en coordonnées, donc valable dans un système que
  Spansh ne connaît pas. Arrivée facultative : le rayon devient l'écart à la ligne droite.
- Résultats par système, du plus proche au plus loin. Systèmes déjà visités (journal) décochés d'avance, au choix de les recocher.
- Noms de systèmes proposés pendant la saisie : à partir de 3 lettres, 300 ms après la dernière touche, réponses gardées un jour par l'API
  (Spansh ne publie aucune limite d'appels). Saisie libre toujours possible.
- « Vérifier le ×5 » : seulement au clic, sur les planètes choisies ; celles déjà foulées sont décochées.
- « Créer l'itinéraire » : Spansh ordonne les systèmes, l'itinéraire s'ouvre dans la page Itinéraires. Départ que Spansh ne
  connaît pas : la route part du système choisi le plus proche, et la page le dit.
- Systèmes (demande de l'utilisateur, 01/01/2027) : allégeance, état, gouvernement (ceux de la faction qui contrôle le système), économie, sécurité,
  population, ancienneté du relevé. Onglet générique : ce à quoi sert une recherche est dans son nom et ses critères enregistrés, jamais dans le code.
  Même liste de résultats que les corps célestes. Les systèmes déjà visités sont signalés, rien n'est coché d'avance.
- Recherches enregistrées : celles de l'utilisateur, et les recherches système, visibles par tous, gérées par un modérateur du module.
  Un bouton du site ouvre et lance une recherche système par son code : `/elite_dangerous/search/bodies?search=stratum`.

### US-9 — Suivre mon fleet carrier

**En tant que** propriétaire d'un fleet carrier, **je veux** voir son état, suivre son itinéraire et être prévenu quand sa banque baisse **afin de** ne jamais le perdre ni rater un saut.

Critères d'acceptation :
- [x] La page « Fleet carrier » montre la banque, l'entretien par service, le tritium, la soute, les vaisseaux à bord, la position et la distance.
- [x] Un seul itinéraire à la fois, importé depuis cette page (export du « Fleet Carrier Router » de Spansh) ou calculé depuis la Recherche ; le remplacer demande confirmation.
- [x] Calcul depuis Recherche › Fleet carrier : départ (position du carrier par défaut), jusqu'à 9 étapes dans l'ordre donné, arrivée ; aperçu avant de suivre la route.
- [x] L'itinéraire avance à chaque arrivée du carrier, même loin du commandant, rattrape les sauts faits Tools fermé et s'efface à la dernière étape. Il ne touche pas aux itinéraires planifiés du vaisseau.
- [x] Saut : programmé, verrouillage, en cours, attente, prêt, avec décompte ; une annulation en jeu est prise en compte.
- [x] Overlay « Système courant » : avec un itinéraire, en tête de l'overlay, système actuel du carrier, tritium, puis saut et prochain système à copier ; sans, le décompte seul, le temps du saut.
- [x] Distance maximale possible, en haut de la page : réservoir seul, puis avec le tritium de la soute.
- [x] Tritium insuffisant pour le prochain saut : avertissement sur la page et dans l'overlay.
- [x] Prévision du solde semaine par semaine, date de passage sous le seuil, date d'épuisement. Les semaines sont suivies de leur durée en mois et années, arrondie vers le bas (« 76 (1 an et 5 mois) »), sur la page et dans la notification ; texte calculé par l'API (`UpkeepDuration`).
- [x] Seuil (6 mois par défaut) et notification (activée par défaut) réglables séparément ; notification chaque jeudi à midi, heure de Paris, tant que le solde est sous le seuil. Notification coupée : la page le signale quand même.
- [x] Carte galactique : carrier, route et prochain système.

Droits : lecture `ReadOnly`, écriture `User`, module `EliteDangerous`.

Table `fleet_carrier` (une ligne par commandant) :

| Colonne | Contenu |
|---|---|
| `carrier_id`, `callsign`, `name` | identité ; un autre `carrier_id`, plus récent, remet la ligne à zéro |
| `finance`, `fuel`, `status`, `position`, `ships`, `jump` | un relevé du journal par colonne (JSONB), chacun avec sa date `at` |
| `route` | itinéraire et étape atteinte, NULL sans itinéraire |

Règles :
- Le relevé le plus récent gagne, d'où qu'il vienne : tout l'historique est renvoyé à chaque démarrage, depuis chaque poste.
- Entretien : 5 M de base plus chaque service, moins cher s'il est suspendu (`CarrierUpkeep`). Absent du journal ; barème vérifié sur un carrier réel (12,85 M affichés en jeu) et sur le total d'Inara (34,95 M).
- Tritium d'un saut : `5 + distance / 8 × (1 + (chargement + réservoir) / 25 000)` (`TritiumConsumption`), à 1 t près sur 7 sauts réels.
- Le jeu ne redonne le réservoir qu'à l'ouverture de la gestion du carrier : après un saut il est estimé, et marqué comme tel, jusqu'au relevé suivant.
- Distance maximale (`CarrierRange`) : sauts de 500 al, puis un dernier plus court ; réservoir seul, puis avec le tritium de la soute remis au réservoir avant chaque saut (25/12/2026).
- Calcul de route : `POST /api/fleetcarrier/route` de Spansh avec le réservoir, le chargement et le tritium en soute du moment ; rien n'est enregistré avant « Suivre ». Une étape intermédiaire, que Spansh rend deux fois, n'est gardée qu'une fois.
- Tritium de l'itinéraire : réservoir refait avec la soute dès qu'il ne suffit plus (`fromHold`) ; pour le prochain saut, l'avertissement reste tant que le plein n'est pas fait.
- Tritium en soute (`status.holdTritium`) : absent du journal, suivi par Tools d'après les transferts entre vaisseau et carrier (total identique à tous les relevés du jeu du 21 au 25/12/2026).
- Coordonnées du carrier, absentes du journal : systèmes visités, sinon la route, sinon Spansh.

Limites connues :
- Prévision hors recettes des visiteurs et hors coût des sauts (absent du journal, ajouté par le jeu au prélèvement).
- Achat ou vente d'un autre joueur au marché du carrier : absent du journal ; le total de la soute est recalé à l'ouverture de la gestion, la part de tritium non. Même limite sur un poste dont le journal ne contient pas tous les transferts.
- Pas de mention « à bord / pas à bord » à l'écran (choix de l'utilisateur, 23/12/2026).
- Fin du saut : à bord, l'arrivée écrite par le jeu (`CarrierJump`) l'arrête aussitôt ; ailleurs, le jeu n'écrit que la nouvelle position, au départ, et la minute mesurée dans le journal fait foi.
- Durées du verrouillage (3 min 20) et de l'attente (5 min après le départ) reprises d'Elite Nexus et des écarts mesurés dans le journal : à confirmer en jeu. L'annulation n'apparaît dans aucun journal d'essai.
- Vaisseaux à bord : connus après une ouverture de chantier naval. Carrier d'escadron ignoré.

### US-8 — Importer tous les types d'itinéraires Spansh

**En tant que** commandant, **je veux** importer n'importe quel itinéraire de Spansh **afin de** le suivre comme mes routes d'exobiologie.

| Type | Pages de Spansh | Contenu d'une étape |
|---|---|---|
| `exploration` | Road to Riches, terrestres, ammoniac, rocheux et riches en métaux | planètes et valeurs |
| `exobiology` | exobiologie ; touristique issu d'une recherche de corps | planètes, espèces si Spansh les donne |
| `travel` | neutron, exact plotter, touristique sans planète, colonisation | étoile à neutrons, plein à faire, écopable ou non (exact plotter et colonisation) |
| `trade` | route commerciale, boucles commerciales | station, marchandises à vendre puis à acheter, profit |
| `engineers` | tournée des ingénieurs | ingénieur, améliorations et effets expérimentaux |

Critères d'acceptation :
- [x] Le type est reconnu à l'import, d'après la forme du fichier : rien à choisir.
- [x] Le plotter neutron donne une étape par saut, cible après surcharge comprise.
- [x] Un fichier de boucles commerciales crée un itinéraire par boucle, « nom (1/3) » ; la dernière étape ramène à la première station.
- [x] La règle d'avancement est la même pour tous les types (US-4) : une étape plus lointaine ne valide jamais rien.
- [x] Un itinéraire exporté par Tools peut être importé de nouveau.
- [x] Cas d'erreur : route de fleet carrier (`ITINERARY_IS_FLEET_CARRIER`, le message renvoie à la page Fleet carrier, US-9), fichier sans étape (`ITINERARY_EMPTY_ROUTE`), autre fichier (`ITINERARY_INVALID_JSON_FORMAT`).

Limites connues :
- Deux étapes de suite dans le même système (deux stations) : aucun saut entre les deux, la première se coche à la main.
- Marchandises et améliorations sont en anglais, comme dans les exports de Spansh.
- Les injections FSD de l'exact plotter (`must_inject`) ne sont pas affichées.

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
- [x] Cocher à la main un système plus loin termine aussi tous ceux d'avant (23/12/2026) ; en jeu, seule l'étape suivante avance (US-4).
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
- [ ] Même apparence que l'overlay « Système courant » et collé à lui, en haut au départ ; approché d'un autre bord, il s'y colle, tiré plus loin, il est libre. Déplacer le « Système courant » emmène les deux. Côté retenu (codé le 26/12/2026, essayé sur écran virtuel).
- [ ] Place comptée à l'écran : seule la liste des planètes défile, le système suivant reste visible.
- [ ] Il affiche l'étape précédente (barrée), l'étape en cours avec ses planètes à cocher, et l'étape suivante ; un clic sur un nom le copie.
- [ ] Il ne montre jamais la position réelle : l'étape en cours porte « Actuel » si j'y suis, « Hors itinéraire » sinon.
- [ ] En haut, le statut du suivi : point vert « Suivi actif », point rouge « Suivi inactif ».
- [ ] Un clic sur ce statut arrête ou reprend le suivi, comme le bouton de la page (20/12/2026, affichage inchangé à la demande de l'utilisateur).
- [ ] Cocher toutes les planètes ne change pas de système : c'est le saut qui fait avancer (US-4). Plus de bouton « Système terminé ».
- [ ] L'ouvrir ou le fermer (bouton ou croix) ne change jamais le suivi.
- [x] En revenant sur « Itinéraires planifiés », la page rouvre la route de l'overlay s'il est ouvert, sinon la liste ; un clic sur l'onglet déjà ouvert ramène à la liste (23/12/2026).
- [x] La liste se filtre par type (un ou plusieurs, le temps de la session) et se trie par dernière utilisation (par défaut), date d'import ou nom ; le tri est retenu sur le poste (23/12/2026).

Front seulement (`web/src/modules/EliteDangerous/itinerary/overlay/`), aucune route ajoutée.

### US-5 — Historique des prélèvements en base (V3, codée le 20/12/2026, noté le 20/12/2026)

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
- Conception validée (20/12/2026) : US-5a (enregistrer) puis US-5b (graphique). Tables `exobio_sample`, `exobio_sale`
  (une ligne par espèce vendue), `exobio_death` (perte calculée par le front au `Died`), chacune rattachée à la table
  `commander` (clé étrangère `commander_id`). `commander` : utilisateur + FID (unique), nom mis à jour à chaque envoi,
  pour qu'un changement de pseudo ne se corrige qu'à un endroit (décision du 20/12/2026). Chaque route reçoit
  `{ commander: { fid, name }, items: [...] }` : un lot par commandant, sous son nom actuel. Routes d'écriture par lots (`ON CONFLICT DO NOTHING`). Envoi depuis Electron seulement ; le graphique
  lit l'API, visible sur le web, dans un onglet « Statistiques » placé juste avant « Paramètres » (20/12/2026).
- *20/12/2026, au codage* : pas de route `sync-state`. Tools renvoie tout l'historique à chaque démarrage et l'API ignore
  ce qu'elle a déjà : un curseur « dernière date connue » perdrait pour toujours ce qu'un 2e poste envoie en retard
  (portable hors connexion). Coût mesuré : 583 prélèvements + 124 lignes de vente, 3 appels.
- US-5a codée le 20/12/2026 : sous-module `Exobiology/`, `V2.89.0`, Bruno `Elite Dangerous/Exobiology`, envoi dans
  `web/.../exobiology/journal/sampling.journal.ts` + `store/exobioHistory.store.ts`.
- US-5b codée le 20/12/2026 : `GET /elite-dangerous/exobiology/history?from&to` (période `[from, to[` UTC, 400 jours
  au plus, rôle READ_ONLY, tous les commandants de l'utilisateur) : analyses seules (Log et Sample ne rapportent rien),
  ventes regroupées (commandant + instant + station), morts. Onglet « Statistiques » (`web/.../statistics/`) : un mois
  à la fois (navigation mois précédent / suivant), tuiles prélevé attendu, vendu réel, moyenne par jour joué (jours
  avec au moins une analyse), perdu à la mort ; graphique des deux cumuls jour par jour, un point par jour de vente,
  vue tableau. Montant attendu = valeur ×5 si bonus attendu, calculé par le front (`payout`, même règle que la
  prédiction). Jours en heure locale du navigateur.
- US-5b refaite le jour même (v0.2, l'utilisateur a jugé la vue par mois insuffisante) : la route n'a plus de limite de
  durée et renvoie tous les prélèvements (`samples`, avec `scanType` Log / Sample / Analyse) ; le front charge tout
  l'historique une fois. Graphique sur Apache ECharts (décision de l'utilisateur : passer à une librairie fiable plutôt
  qu'un graphique maison lourd), via le composant générique `web/src/components/charts/TimeSeriesChart.vue`. Page
  « Statistiques » = une suite de blocs, le premier « Exobiologie » : préréglages 24 h / 7 j / 30 j (défaut) / 1 an /
  Tout puis zoom libre (molette, glisser, curseur) jusqu'à l'échantillon ; cumuls prélevé et vendu, morts, barres
  « prélevé par heure / jour / mois » selon la largeur visible (heure ≤ 3 jours, jour ≤ 4 mois), infobulle par
  échantillon (espèce et couleur, planète, heure, montant) ; tuiles calculées sur la fenêtre visible (dont « par heure
  active ») ; case « Afficher les Log et Sample » décochée par défaut (décision de l'utilisateur) ; tableau des
  prélèvements de la fenêtre avec système et planète.

### US-6 — Montant en jeu dans l'overlay (V3, codée le 20/12/2026, pas encore vue en jeu)

En tant que commandant, je veux voir dans l'overlay ce que je perdrais en mourant : prélèvements et découvertes non
vendus (calculs du tableau de bord, depuis le journal). Petit, sans prendre de place.

- Une ligne en bas de l'overlay « Système courant », sous la liste des astres, toujours affichée : rond vert « En jeu »
  ou rouge « Hors ligne » (processus du jeu, vérifié par Electron toutes les 5 s ; décision de l'utilisateur), puis
  prélèvements (montant, analyses) et découvertes (montant, systèmes), chacun masqué à zéro. Mêmes calculs
  que les blocs « à vendre » du tableau de bord (`unsoldTotal`, `exploration.unsold`), passés par le pont de l'overlay
  (`atStake`). Pas de couleur d'alerte. Front seul, rien côté API.

- Boussole de prélèvement (26/12/2026) : au 3e prélèvement, elle laisse place à « 3/3, Analyse en cours »,
  affiché même loin de la planète jusqu'à l'événement `Analyse` (4 à 6 s après, ou à la sortie à pied suivante si on
  rembarque trop tôt). Une espèce n'est « Analysée » qu'à cet événement ; avant, une mort ou un autre `Log` la fait perdre.

### US-7 — Connaître un système avant le scan FSS (V5, codée le 20/12/2026 sauf EDDN en direct ; repoussée de la V3 à la V4, puis à la V5 le 20/12/2026)

En tant que commandant, je veux voir les astres déjà connus d'un système et leurs espèces probables dès mon arrivée,
avant mon scan FSS, à partir de toutes les sources externes fiables.

- Recherche des sources (20/12/2026) : la seule référence est le serveur de Frontier (statuts `WasDiscovered`,
  `WasMapped`, `WasFootfalled` du `Scan`), sans API publique de la galaxie. Tout le reste vient d'EDDN, relais sans
  stockage alimenté par les outils des joueurs ; Spansh, EDSM et EDGalaxyData en construisent chacun leur base.
- Sources retenues (décision de l'utilisateur : une implémentation par site) :
  - **Spansh** (`GET https://spansh.co.uk/api/dump/{id64}`, 404 si inconnu) : astres et caractéristiques, signaux et
    genres (DSS des autres joueurs). Ne dit pas si un astre a été foulé.
  - **EDSM** (`GET https://www.edsm.net/api-system-v1/bodies?systemId64=`, `{}` si inconnu), **secours de Spansh** :
    appelé si Spansh ne répond pas ou ne connaît aucun astre. Même format d'astre, sans signaux.
  - **EDGalaxyData** (`GET https://edgalaxydata.space/eddn-lookup-v2/bodies/{id64}/{bodyId}`, messages EDDN archivés) :
    foulé ou non. Règles d'Elite Nexus : messages depuis le 29/09/2025 ; un `ScanOrganic` = foulé, sinon le `Scan` le
    plus récent qui porte `WasFootfalled` (extrait suivi, 2 au plus par astre), jeu 4.2.1 ou plus, sauf outils qui
    retirent le champ (EDDiscovery, EDDLite, Materials Helper, EDOMH). Service bénévole sans limites publiées : une
    requête à la fois, 6 astres par appel, 20 s au plus, réponse gardée un jour, coupé à la première panne,
    désactivable (`EliteDangerous:Galaxy:FootfallLookupEnabled`).
  - **EDDN en direct** : écoute permanente dans l'API C#, pour la fraîcheur seulement. **Pas codé**, plus tard.
- API (sous-module `Galaxy`) : ports `IKnownBodiesSource` (Spansh, EDSM, essayés dans l'ordre d'enregistrement) et
  `IFootfallSource` (EDGalaxyData) ; adaptateurs HTTP de 10 s, en-tête `User-Agent: Tools` (EDSM refuse les appels
  anonymes), rien de personnel envoyé. Cache mémoire : astres 10 min (une source en panne n'est pas mise en cache).
  Astres convertis au format du journal par `EdsmStyleBodyReader` (classes de planètes et d'étoiles, g → m/s²,
  atm → Pa, jours → s, volcanisme et gaz comme le journal ; conversions d'Elite Nexus).
- Routes : `GET /elite-dangerous/systems/{id64}/bodies` (204 si personne ne connaît d'astre) et
  `GET /elite-dangerous/systems/{id64}/footfall?bodyIds=` (6 au plus). Rôle READ_ONLY du module.
- Front : appel à une arrivée en direct (`Location`, `FSDJump`, `CarrierJump` avec `live`) et, depuis le 20/12/2026, une
  fois au démarrage pour le système courant (fin de la relecture : sinon la liste perdait les astres connus à chaque
  relance) ; jamais pour les systèmes de l'historique. Les astres connus s'ajoutent à la liste (`knownFrom` = source), avec prédiction, valeur et filtre comme les
  autres, marqués d'un nuage gris (« Connu de Spansh, pas encore scanné »). Un astre déjà scanné n'est pas touché ;
  le scan du commandant remplace l'astre connu ; ses propres signaux priment. Foulé demandé pour les 6 astres
  atterrissables et biologiques les plus proches au foulé inconnu. Sans réponse d'EDGalaxyData : probablement pas
  foulé si la base n'a rien reçu sur l'astre depuis Odyssey (19/05/2021), sinon inconnu. Rien de connu, ou source
  muette : rien ne s'ajoute.
- Pas de prédiction sur un astre connu sans signaux biologiques (décision de l'utilisateur, 20/12/2026, précision
  avant tout) : le nombre de signaux est tiré par le jeu (code fermé), seuls le FSS ou Spansh le donnent ; Nexus et les
  autres outils ne prédisent qu'après les signaux. Piste écartée pour l'instant : statistiques de Canonn par type d'astre.
- Hors de la liste d'origine : la règle « foulé si système habité » est déjà portée par le ×5 (système habité = jamais
  de bonus) ; `wasDiscovered` et `wasMapped` restent inconnus pour un astre connu d'une base.

## Règles métier

- Format commun, quel que soit le type : `type`, `parameters` (dont `source` et `destination`, des noms), `result` = étapes. Une étape = un système (`id64` en nombre, `name`, `jumps`, `distance`, `bodies`) et, selon le type, un bloc `travel`, `trade` ou `engineer`. Le front ne lit que ce format.
- `jumps` à 0 : nombre de sauts inconnu (commerce, ingénieurs) ou étape de départ.
- Route de planètes : un système sans planète (le départ) n'est pas une étape. Les autres types gardent leur départ.
- `itinerary.type` (base) : `exploration`, `exobiology`, `travel`, `trade` ou `engineers`.

## Décisions

- **Écoute d'EDDN dans l'API (30/12/2026)** : tâche de fond de l'API, pas de programme séparé (environ 20 messages par seconde). Le transport
  (NetMQ, reconnexion après une minute de silence) est dans `Core/MessageStreams`, derrière `IMessageStreamListener` ; `Eddn` ne connaît
  que ce port. Messages Legacy, d'essai ou sans version du jeu écartés ; taille limitée, le flux est public. EDDN ne renvoie rien de ce
  qui est diffusé pendant une coupure ou un redéploiement. Coupée en QA par `EliteDangerous:Eddn:Enabled`, réglable ailleurs par
  `elite.eddnListening`.
- **Débit d'EDDN en direct (30/12/2026)** : l'API n'envoie que le compteur, toutes les 5 secondes et dès que l'écoute démarre ou s'arrête, jamais le flux, aux
  pages Elite ouvertes (sujet temps réel `elite.eddn`, réservé aux utilisateurs du module). Couper la réception sur un poste est un choix
  local (local storage) : le WebSocket et l'écoute du serveur continuent. Indicateur masqué là où l'écoute est coupée par la configuration (QA).
- **Import depuis Spansh (31/12/2026)** : remplit ce qu'EDDN n'a pas encore vu passer, au départ ou après une longue coupure. L'export quotidien
  `galaxy_populated` (5 Go compressés) est lu au fil de l'eau, sans fichier sur le disque, et enregistré par les mêmes `PowerplayRecorder` et
  `MarketRecorder` qu'EDDN : un relevé plus récent n'est jamais remplacé. Tout est pris par défaut ; l'âge maximum se choisit à chaque import.
- **Un seul import à la fois, en tâche de fond (31/12/2026)** : `SpanshImportRunner` garde l'avancement en mémoire et l'envoie chaque seconde
  (sujet `elite.spansh-import`, administrateurs) ; la table `spansh_import` garde le bilan. Un redémarrage de l'API l'interrompt : il se relance
  du début, sans risque pour les données.
- **Un traitement EDDN par besoin (30/12/2026)** : `EddnMessageDispatcher` compte chaque message puis le donne aux `IEddnMessageHandler`
  de son type ; sans traitement, il est jeté. Un traitement en panne est signalé au début et à la reprise, avec le nombre de messages
  perdus. Ajouter un besoin = un traitement dans son sous-module, enregistré dans `EliteDangerousModule`.
- **Relevés Powerplay (30/12/2026)** : `system_powerplay` garde le dernier état, `system_powerplay_daily` le dernier relevé de chaque
  jour UTC. Un relevé plus ancien n'écrase jamais un plus récent ; daté du futur, il est écarté. Un système sans Powerplay n'est
  enregistré que s'il était déjà connu : il l'a perdu. Conservation : `elite.powerplayRetentionDays`, 14 jours par défaut.
- **Où agir pour une Puissance (31/12/2026)** : renforcement = systèmes qu'elle contrôle, sape = ceux des autres, acquisition = systèmes
  inoccupés dont le jeu liste la Puissance (`Powers`), sans recalculer les distances aux systèmes consolidés ou défendus. Les 100 plus
  proches ; le départ est une position ou un système habité connu de la base.
- **Powerplay en direct (31/12/2026)** : les relevés EDDN enregistrés partent toutes les 3 secondes, regroupés, aux pages qui suivent
  `elite.powerplay` ; le front ne garde que les systèmes déjà chargés, dans une liste partagée (`powerplaySystems.store`). L'import Spansh
  n'envoie rien.
- **Tâches Powerplay (31/12/2026)** : liste fixe du front (`powerplayTasks.ts`), avec les objectifs où chacune rapporte. Règles de joueurs (NEWP,
  PowerPlay Assistant, Inara), le jeu ne les écrit pas dans son journal : une tâche sans source est marquée non confirmée et laisse les trois
  objectifs. Mégaships et porte-vaisseaux de bastion ne sont pas localisés, les capsules de survie ne sont plus proposées.
- **Étapes d'une tâche Powerplay (31/12/2026)** : `powerplayTasks.ts` dit quoi faire, dans quel type de station, et s'il faut passer avant ou
  après par un contact de sa Puissance. La recherche ne rend que des systèmes qui ont le service demandé, et écarte les anarchies pour les
  primes et les panneaux, les bases au sol pour les scans. L'astre d'une base au sol vient de Spansh seulement. Seuls les services utiles sont enregistrés (`StationService`). `V2.107.0` recule les dates déjà en base pour
  que l'import suivant complète les lignes connues : sans nouvel import, presque aucun contact n'est trouvé.
- **Missions Powerplay de la semaine (31/12/2026)** : le jeu ne les écrit pas dans son journal. Les tâches portent le nom vu dans le jeu
  (`inGame`), sinon un nom à nous, signalé dans la page. Une mission peut imposer son système (`system`) : l'objectif se déduit alors de
  la Puissance qui le contrôle.
- **Fiabilité des tâches (31/12/2026)** : `verifiedFor` liste les objectifs où un vrai journal montre des mérites juste après l'action ; le reste
  vient de sites de joueurs, et la page le dit. Les objets récupérés se rendent à « Recherche et sauvetage », pas au contact de Puissance
  comme l'écrit la mission.
- **Départ d'abord (31/12/2026)** : le système de départ est jugé avec les règles de la recherche (`PowerplaySearch.Check`). S'il convient il
  est en tête, sinon la page dit pourquoi avant de proposer les plus proches. Objets récupérés : ramassage et remise dans le même système,
  sinon aucun mérite (vérifié en jeu).
- **Conflits des systèmes (31/12/2026)** : sous-module `Conflicts`, dernier relevé EDDN par système (`system_conflict` : factions, statut, bases
  en jeu). Une base Odyssey en jeu dans une guerre active n'est jamais proposée. Spansh ne donne que la faction en guerre
  (`station.faction_at_war`) : sans relevé EDDN, toutes les bases Odyssey de cette faction sont écartées. Tout s'oublie après 7 jours.
- **Champ de système (31/12/2026)** : `SystemNameField` a un bouton qui met le système actuel, sur toutes les pages qui l'utilisent.
- **Marchés (30/12/2026)** : `station` et `station_commodity`, dernier état seulement. Une ligne par marchandise en stock ou en demande.
  Le message vient soit du serveur de Frontier (`CAPI-…`, liste complète : une marchandise absente est supprimée), soit du fichier du jeu,
  qui liste aussi les marchandises non échangées (ni stock ni demande : supprimées) et omet les articles de récupération (gardés).
  La position, le type et les services viennent de l'amarrage (`Docked`). `symbol` rejoint `item` sans clé étrangère : une marchandise nouvelle dans le
  jeu ne fait pas refuser le marché. Fleet carriers écartés par leur identifiant (3,70 à 3,80 milliards) : le type manque souvent, et ceux
  d'escadron ont un nom de quatre lettres. Pas de file d'attente entre réception et écriture : la mesure ne la justifie pas.

- *28/12/2026* — Missions : overlay à part. D'abord codées en bloc dans l'overlay principal, retirées après essai : trop chargé, tout défilait.
- *28/12/2026* — Tableau de bord : « Missions en cours », « Astres du système » et « À bord » se replient, état retenu sur le poste. Seules les missions sont repliées par défaut.
- *28/12/2026* — Fin de mission : la liste `Missions` écrite à chaque connexion fait foi, certaines missions n'ont aucun événement de fin. `MissionRedirected` = objectif rempli, à rendre à la nouvelle destination.
- *28/12/2026* — Cibles abattues déduites des primes (`Bounty`, `FactionKillBond`) contre la faction visée : une par donneur, sur sa plus ancienne mission inachevée. Drones de surface : aucune prime, seul le total est affiché. `FactionKillBond` (zones de conflit) absent des journaux relevés, non vérifié.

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

- *23/12/2026* — Un convertisseur par famille d'exports (`Infrastructure/Spansh/`), tous vers le format commun ; `SpanshJsonRouteImporter` ne fait que reconnaître la page d'origine. Une nouvelle page de Spansh = un convertisseur de plus.
- *23/12/2026* — L'affichage dépend du contenu de l'étape, pas du type : `SystemCard.vue` montre `StepBodies`, `StepTrade` ou `StepEngineer` si le bloc est là. Le type choisit l'étiquette et les statistiques (`utils/itineraryStats.ts`).
- *23/12/2026* — Les `id64` écrits en texte par Spansh sont convertis en nombres à l'import : comparés tels quels à ceux du jeu, ils empêchaient l'avancement automatique des routes Road to Riches et exobiologie.

- *23/12/2026* — L'itinéraire du carrier est une colonne de `fleet_carrier`, pas une table (décision de l'utilisateur) : annulable, jamais réutilisé, un seul à la fois. Séparé des itinéraires planifiés, qui suivent le vaisseau.
- *23/12/2026* — L'API calcule tout (entretien, prévision, avancement, tritium) ; le front envoie des relevés et affiche. L'alerte hebdomadaire doit pouvoir partir Tools fermé.
- *23/12/2026* — Un relevé par colonne JSONB : toujours lu et écrit en entier, jamais filtré en SQL.

- *23/12/2026* — Données de référence : l'extracteur (`Extraction/`) fusionne les données fixes tirées d'EDDiscovery, FDevIDs puis EDEngineer et publie `tools_elite_dangerous/{items,modules,recipes}.json` ; la synchro (`Sync/`) les lit sur le CDN des assets et les écrit en base, lancée par l'extracteur après chaque mise à jour (port commun `IExtractorSync`) ou par `POST /internal/elite-dangerous/sync` (TECH ou clé `elite_dangerous:sync`).
- *23/12/2026* — Tables `item` (clé : symbole du journal), `ship_module` (clé : `fdev_id`, le symbole n'est pas unique), `engineer`, `recipe` (unique `NULLS NOT DISTINCT (kind, target, name, grade)`), liaisons `recipe_ingredient`, `recipe_engineer`, `recipe_effect` réécrites en bloc. Noms : voir `game_text` (02/01/2027).
- *23/12/2026* — `item.fdev_id` n'est pas unique : FDevIDs réutilise un identifiant entre familles (`128672130` : Encrypted Correspondence et Internal Correspondence).
- *23/12/2026* — Ingénieurs (`engineers.json`, `V2.93.0`) : position, base, conditions de découverte, rencontre, déblocage, réputation, permis et Odyssey tirés une fois de `Engineers.cs` d'EDDiscovery (données fixes, 38 ingénieurs) ; `fdev_id` = `EngineerID` du journal, par FDevIDs `engineers.csv`. Les noms des recettes EDEngineer sont rattachés sans le surnom (« Tod McQuinn » = « Tod 'The Blaster' McQuinn »).
- *23/12/2026* — EDEngineer ne donne pas les symboles du journal (`atypicaldisruptedwakeechoes` pour `disruptedwakeechoes`) : la fusion rattache un objet à symbole inconnu à l'objet déjà connu du même nom anglais, et repointe les ingrédients.

- *23/12/2026* — Ingénierie : le calcul (manques, échanges, ingénieurs) se fait dans l'API ; Electron n'envoie que l'état du commandant. Un relevé = une colonne JSONB de `commander_engineering` remplacée en entier (matériaux, casier Odyssey, soute, ingénieurs), une ligne par vaisseau dans `commander_ship` (`modules` en JSONB, NULL pour un vaisseau seulement vu au hangar). Chaque relevé porte sa date : le plus récent gagne.
- *23/12/2026* — Stock de matériaux : relevé complet `Materials` (à chaque chargement), puis gains et dépenses (`MaterialCollected`, `MaterialDiscarded`, `ScientificResearch`, `MaterialTrade`, `EngineerCraft`, `Synthesis`, `TechnologyBroker`, `MissionCompleted.MaterialsReward`, `EngineerContribution`), jamais sous zéro. Casier et soute : événements `ShipLocker` et `Cargo` complets (les anciens journaux sans contenu sont ignorés). Sac à dos à pied (`Backpack`) non suivi.

- *24/12/2026* — Codes du journal des plans de vaisseau (`BlueprintName`, `ExperimentalEffect`) : tirés une fois de `RecipesEngineering.cs` d'EDDiscovery dans les données fixes, rattachés aux recettes EDEngineer par type de module et nom, stockés dans `recipe.journal_codes` ; 937/940 recettes, les 3 expérimentaux de lance-mines manquent à EDDiscovery. Type de module d'un symbole du journal : table de préfixes `EngineeringTargets` (domaine).
- *24/12/2026* — Wishlist : une ligne par amélioration voulue (plan + essais par grade 1 à 5 en `SMALLINT[5]`, expérimental), rattachée au commandant ; vaisseau et emplacement facultatifs, sans clé étrangère (la ligne survit à la vente).
- *24/12/2026* — Liste de courses (`ShoppingList`, domaine) : calculée à chaque lecture, jamais stockée. Matériaux = ingrédients × essais de chaque grade, plus l'expérimental une fois. Ingénieurs d'une ligne : ceux du grade le plus haut voulu qui font aussi l'expérimental, à défaut ceux du plan ; prêt = débloqué, au rang de ce grade. Essais proposés par défaut : autant que le grade (1, 2, 3, 4, 5), choix de l'utilisateur ; cliquer sur un grade en fait le maximum voulu. Une recette absente des données est signalée sur sa ligne (`complete`), jamais ignorée en silence. Pas de conseil « où farmer » (choix de l'utilisateur, remis à plus tard).
- *24/12/2026* — Échanges : règles du courtier dans `MaterialTrade.cs` (domaine). Taux vérifiés sur 125 `MaterialTrade` réels : 6 contre 1 par grade montant, 1 contre 3 par grade descendant, 6 fois plus cher vers une autre catégorie ; jamais entre bruts, fabriqués et encodés, ni pour les matériaux gardiens et thargoïdes. Seul le surplus est donné, une fois servie toute la wishlist (même filtrée sur un vaisseau), sans réserve. `uncovered` = ce qui manque encore ensuite. Aucun conseil de lieu ni de matériau à farmer (choix de l'utilisateur) : il ramasse n'importe quoi dans une famille, le stock lu au journal fait recalculer les échanges. Choix des échanges : solveur, voir 01/01/2027.
- *02/01/2027* — Textes du jeu (décision de l'utilisateur, principe de DistriLog) : une seule table `game_text`, clé = code du jeu + langue ; `name_en` et `name_fr` supprimés d'`item` et `ship_module`. Pas d'identifiant de plus (le code du jeu en est un) ni de colonne de type : nos propres listes ont un préfixe (`planet.icy body`, `ship.mandalay`). Langue absente : texte anglais. Les requêtes lisent les vues `item_named` et `ship_module_named`.
- *02/01/2027* — Origine d'un texte : `REFERENCE` (anglais des données fixes, réécrit par la synchro), `MANUAL` (saisi dans une migration), `JOURNAL` (lu en jeu, `PUT /elite-dangerous/game-texts/{langue}`). Le journal remplace un texte saisi à la main, jamais un texte déjà lu ; un code inconnu est ignoré, sauf les espèces (`codex_ent_`).
- *02/01/2027* — Module : `text_key` est son symbole, ou `symbole#fdev_id` pour une variante (préconçue, rapportée) qui partage le symbole d'un autre sans porter son nom. `recipe.name` reste le nom anglais, identifiant des plans (wishlist, outils IA) ; le nom affiché est le texte de son premier code du journal. Le jeu n'écrit le nom français d'un plan dans aucun fichier : ils sont saisis par migration, d'abord ceux vus à l'écran (`V2.113.0`), puis le reste avec les effets expérimentaux d'après ed-board.net (`V2.114.0`) ; synthèses, courtiers et recettes à pied n'ont pas de code et restent en anglais.
- *24/12/2026* — Relevé des noms français : relevés au passage dans tout événement qui cite un objet (`X` à côté de `X_Localised`), relecture du démarrage comprise, et dans `Market.json`, `Cargo.json`, `ShipLocker.json`, `Backpack.json`. Seulement si le jeu est en français (`Fileheader.language`). Le jeu n'écrit pas de traduction quand le nom est le même qu'en anglais : le nom anglais s'affiche alors. Messages des joueurs jamais lus.
- *31/12/2026* — Essais par grade selon le rang chez l'ingénieur (`RollPlan`, domaine ; `V2.111.0`), calculés à chaque lecture. Règle relevée dans les journaux : 5 essais au rang qui ouvre le grade, un de moins par rang au-dessus (160 grades finis sur 162 conformes). Exception (02/01/2027) : le Blindage lourd (`Armour`, `Heavy Duty`) demande 4 essais au lieu de 3, à tout grade : le jeu y compte 33 % par essai et le 3e s'arrête à 99 % (3 séries sur 3 ; aucune autre amélioration relevée). Ingénieur retenu : le débloqué au rang le plus haut, rang 1 si aucun ne l'est. Une ligne menée au grade N amène au rang N + 1 (estimation, le jeu ne donne pas sa formule), ce qui sert aux lignes suivantes. Chaque vaisseau ou projet est compté comme fait en premier ; toute la wishlist ne compte le surplus qu'une fois, son total peut donc être plus bas que la somme des projets. Essais changés à la main (`manual_rolls`) : gardés tels quels, retour possible en automatique. Remplace les essais fixes 1, 2, 3, 4, 5 du 24/12.
- *24/12/2026* — Recettes hors modules de vaisseau (`engineering_craft_wish`) : une quantité par recette, désignée par sa clé naturelle (genre, cible, nom, grade), sans clé étrangère vers `recipe` ; `PUT` avec 0 la retire. Table à part de la wishlist de vaisseau : ni essais par grade, ni expérimental, ni emplacement. La liste de courses additionne les deux ; filtrée sur un vaisseau, elle ne montre plus ces recettes mais garde leurs matériaux hors des échanges. Stock = matériaux + casier Odyssey + soute du vaisseau piloté.
- *24/12/2026* — Ordre de passage (`EngineerPlan`, domaine) : calculé à chaque lecture. Une ligne va chez un ingénieur débloqué au rang voulu, à défaut le débloqué au rang le plus haut. Le moins d'arrêts possible (à chaque tour, celui qui sert le plus de lignes), puis de proche en proche depuis la position du commandant (journal ; Sol si inconnue) : heuristique, pas un optimum prouvé. Remplacé en partie le 01/01/2027.
- *01/01/2027* — Ce qui est faisable (`WorkAllocator`, domaine ; demande de l'utilisateur : savoir quoi faire sans calculer). Le stock et les échanges sont partagés entre les lignes : tout ce qui est `READY` l'est en même temps. Les modules que le plan d'échanges finit sont servis d'abord, ensuite les premiers grades des autres (`reachableGrade`), dans l'ordre de la wishlist, ceux qui montent un ingénieur (`PlannedRolls.AfterLineId`) en tête. Un module dont l'ingénieur doit être monté par un autre n'est prêt que si cet autre l'est (`AFTER_LINE`). Aucun lieu ni matériau de farm dans le code : seulement stock, plafonds, taux et rangs.
- *02/01/2027* — Ordre de passage : l'ingénieur du système où se trouve le commandant est toujours le premier de son vaisseau ou projet, prêt ou non, et garde les lignes qu'il peut faire (demande de l'utilisateur : les essais vident le stock, il descendait en bas de liste pendant l'amélioration).
- *01/01/2027* — Ordre de passage par vaisseau ou projet (`shipId`, `buildId`), un vaisseau après l'autre dans « Tout » (il faut être à bord pour améliorer), les arrêts où quelque chose est prêt d'abord. Une ligne va chez le débloqué au rang le plus haut, celui dont le rang a servi à compter les essais.
- *01/01/2027* — Échanges : `give` et `receive` portent `category`, la ligne du matériau chez le courtier ; la page et l'overlay l'affichent et signalent « même ligne » (demande de l'utilisateur : retrouver un matériau dont le nom français manque). Libellés dans `game_text` (`trader_line.`), écrits par Tools et non relevés dans le jeu.
- *01/01/2027* — Échanges calculés par un solveur (décision de l'utilisateur), à la place du calcul glouton (`MaterialTrader`, supprimé) : il annonçait parfois un manque que le stock pouvait couvrir, or l'utilisateur arrête de farmer quand « tout est couvert » s'affiche. `ShoppingNeeds` (domaine) prépare les besoins (`TradeProblem`), le port `ITradePlanner` rend un `TradePlan`, `ShoppingNeeds.With` en fait la liste de courses. Seul `OrToolsTradePlanner` (infrastructure) connaît OR-Tools.
- *01/01/2027* — Buts du solveur, l'un après l'autre : le plus de modules prêts (à égalité, le premier projet de la wishlist), le moins à farmer en valeur chez le courtier (un grade vaut trois fois le précédent), à valeur égale le moins d'unités (sans quoi le manque de bruts bougeait en ramassant des encodés), puis les stocks les plus remplis donnés d'abord. Les échanges qui vident un stock plein sont en tête de liste. Écartés : « le moins à farmer » en premier (1 à 2 % de farm en moins, bien moins de modules prêts) et le moins d'échanges possible (trop long à calculer).
- *01/01/2027* — La liste d'échanges ne change plus pendant qu'on la suit (demande de l'utilisateur : sur ses 15 échanges du jour, la liste restante changeait à chaque fois, pour un résultat égal). `ITradeMemory` garde en mémoire les derniers échanges montrés, par commandant et par filtre ; à résultat égal, le solveur ajoute le moins d'échanges possible à cette liste, et les lignes gardent leur place. Un ramassage (des stocks qui montent seulement) refait la liste, stocks pleins en tête.
- *01/01/2027* — Temps de calcul mesuré sur un PC : 0,1 s en général, 2 s au pire ; limites par but dans `OrToolsTradePlanner`, la meilleure solution trouvée est alors gardée. Image Docker publiée pour `linux-x64` : sinon les bibliothèques natives de cinq plateformes y entrent.
- *01/01/2027* — Où acheter (demande de l'utilisateur) : le vaisseau est cherché avec ses modules si le projet part d'un vaisseau d'usine, jamais s'il copie un vaisseau possédé. Permis : Spansh ne le dit pas avec une station, les systèmes habités à permis (38) sont donc demandés à part et gardés un jour ; une station à permis s'ajoute aux stations ouvertes sans en remplacer une. Elle est affichée en dernier, « permis requis », sauf si le commandant est déjà allé dans son système : le journal ne donne pas ses permis. « Voir sur Spansh » : l'API y enregistre la recherche (`stations/search/save`) et rend l'adresse de sa page ; le vaisseau s'y écrit en liste (`[{ name: [...] }]`), sinon la page plante. Cette page peut montrer une station de plus que Tools : Spansh confond les montures d'une arme, Tools vérifie les symboles. Côté front, chaque site implémente `SearchSite` (`engineering/searchSites/`).
- *24/12/2026* — Déblocages : pour une ligne sans ingénieur débloqué, celui à qui il reste le moins d'étapes, précédé de ses prérequis. Les prérequis sont les ingénieurs cités dans `engineer.discovery` ; un ingénieur de vaisseau fait connaître les suivants à partir du rang 3, un ingénieur à pied (sans rang) contre un service (son champ `unlock`). Conditions traduites en français dans `engineerSteps.ts`, le texte anglais des données servant de secours. Quantités des ingénieurs à pied : texte d'EDDiscovery, car EDEngineer en donne d'autres (40 `Opinion Polls` au lieu de 10 pour Kit Fowler), non vérifiées en jeu.
- *24/12/2026* — Équipement : données de `coriolis-data` (EDCD, MIT) et `shipyard.csv` de FDevIDs, copiées telles quelles par l'extracteur (`outfitting.json`) puis en base (`outfitting_reference`, JSONB par nature et clé) ; seul `OutfittingReferenceReader` en connaît la forme. Fichier absent du CDN : les données en base sont gardées. Un vaisseau trop récent pour Coriolis (Copperhead) est listé mais pas modifiable.
- *24/12/2026* — Calcul du vaisseau (`ShipCalculator`, domaine) : formules de Coriolis réécrites, `witness.json` des tests contient des vaisseaux chiffrés par Coriolis lui-même. Un module déjà amélioré garde les valeurs relevées au journal, exactes même grade inachevé ; une amélioration à faire compte le grade terminé. `Jump.Max` ne compte pas la réserve de carburant, comme `MaxJumpRange` du journal.
- *24/12/2026* — Limites du calcul : modules éteints comptés allumés (l'état `On` du journal n'est pas enregistré) ; sans effet chiffré : Smart Rounds, Dazzle Shell et les 3 expérimentaux de mines ; un module pré-amélioré ne se ré-améliore pas ; nombre d'armes expérimentales non contrôlé. Écart connu : des relevés du Mandalay de mai-juin 2026 ont 40 t de plus au journal, cause non établie.
- *24/12/2026* — Projets (`ship_build`) : équipement en JSONB, remplacé en entier. Enregistrer un projet met sa wishlist à jour dans la même transaction (choix de l'utilisateur, plus de bouton d'envoi) : lignes avec `build_id`, supprimées avec le projet ; seuls les emplacements dont l'amélioration à faire a changé sont touchés, pour garder les essais réglés à la main et ne pas faire revenir une ligne faite. Les améliorations déjà posées sur un vaisseau copié n'y vont pas ; une amélioration rehaussée repart du grade 1.
- *27/12/2026* — Point de départ d'un projet (`ship_build.source_ship_id`, demande de l'utilisateur) : `ShipID` du vaisseau copié, NULL pour un vaisseau neuf. Pas de copie de l'équipement d'origine : le projet se compare au vaisseau tel qu'il est en jeu, l'écart disparaît donc une fois les modules montés. Vaisseau vendu, ou projet copié avant cette date : comparé au vaisseau d'usine. Un projet créé à partir d'un autre projet garde le même point de départ. Sans clé étrangère, les vaisseaux étant en JSONB.
- *28/12/2026* — Nouveaux modules d'un projet (demande de l'utilisateur) : ceux que le vaisseau de départ n'a pas, copié ou d'usine, comparés en nombre et sans tenir compte de l'amélioration. Un module déjà en réserve reste affiché, marqué « déjà possédé » avec son système. Un module préconçu n'est jamais dit possédé : le jeu lui donne en réserve le même symbole que le module ordinaire.
- *30/12/2026* — Où acheter ces modules (demande de l'utilisateur) : les 5 stations les plus proches qui vendent tout, sinon la plus proche pour chaque module, sans celles dont une autre, à 50 al de plus au maximum, vend les mêmes modules et davantage ; un module introuvable partout n'est cité que sous la liste ; chacune n'affiche que ce qui lui manque (rien si elle vend tout), pour gagner de la place. Cherché à l'ouverture d'un projet enregistré, ensuite au bouton (nouvelle position, sans la réponse gardée un jour). Ni les modules en réserve ni les préconçus ne sont cherchés ; les préconçus écartés sont signalés. Grande plateforme exigée, plus grande plateforme de la station affichée (`pad`), fleet carriers exclus (relevés trop anciens). API Inara écartée : elle ne donne ni stations ni équipement. « Voir sur Inara » ouvre seulement sa page de recherche (`LinkViewer`) avec les modules cherchés, sans les introuvables, autour du système habité le plus proche du commandant (`GET /elite-dangerous/systems/nearest-inhabited?x=&y=&z=`, Spansh), car Inara répond « Unknown coordinates » pour un système loin des zones habitées et ne donne pas la liste de ceux qu'il connaît ; ceux-ci ont chacun leur lien, fleet carriers compris. Numéros des modules chez Inara dans `web/…/engineering/data/inaraModules.json`, relevés le 30/12/2026 dans la liste de sa page de recherche (`<option value>`), à compléter à chaque module ajouté au jeu.
- *30/12/2026* — Spansh confond les montures d'une arme et les blindages des vaisseaux : une station n'est retenue que si le symbole du module y est, sinon la page suivante est lue (5 au plus). Il ne dit pas si un module qui a une version préconçue de même symbole est vendu en version ordinaire : tous les noms du symbole sont cherchés, et l'écran prévient.
- *29/12/2026* — « Mes vaisseaux » se modifie librement sans rien enregistrer ; garder une modification passe par « Copier en projet » (demande de l'utilisateur). Plus d'ajout direct à la wishlist depuis cette page : elle suit les projets. Les lignes déjà ajoutées restent, modifiables et supprimables.
- *27/12/2026* — Comparer deux ou trois vaisseaux (possédés, projets, d'usine, mélangés ; demande de l'utilisateur) : tout est dans le web, avec les fiches déjà rendues par l'API. Le premier sert de référence. Modules comparés emplacement par emplacement pour un même modèle seulement. L'outil IA `elite_compare_ships` en accepte trois aussi.
- *27/12/2026* — Ce que chaque ingénieur améliore (demande de l'utilisateur) : lu dans `recipe_engineer`, déjà rendu par les plans et les recettes ; aucune donnée ajoutée. Baltanos, Eleanor Bresa, Rosa Dayette et Yi Shen (à pied, Colonia) n'ont aucune recette dans les sources : la page le dit.
- *24/12/2026* — Plans retrouvés par leur nom ou leur code du journal : `BlueprintIndex` (domaine d'`Engineering`), seul endroit qui le fait, utilisé aussi par `Outfitting`. Total de ce que possède le commandant : `CommanderState.Stock()`. Étapes et relations avec un ingénieur : constantes `EngineerStep` et `EngineerProgress`.

- *01/01/2027* — Recherches enregistrées de deux types (`BODIES`, `SYSTEMS`) : `SearchCriteriaJson` est le seul endroit qui relie un type à la forme de ses critères ; un type de plus (stations) s'ajoute là et dans la contrainte de la table. `GET /searches` sans `type` ne rend que les corps célestes, pour les applications installées plus anciennes. Ancienneté du relevé en jours et non en date : une recherche enregistrée reste valable.
- *25/12/2026* — Recherches enregistrées : une table, `user_id` nul pour une recherche système. Routes et use cases séparés (`/searches`, rôle User ; `/searches/system`, rôle Moderator), sans test de rôle dans le contrôleur ni use case qui en appelle un autre ; les règles communes sont dans `SavedSearch`. Le code d'une recherche système vient de son premier nom et ne change plus ; elle ne garde ni départ ni arrivée.
- *25/12/2026* — Spansh, corps célestes : `is_landable` n'est pas filtré (faux sur les astres relevés avant Odyssey), 500 astres au plus, la même recherche est gardée 10 minutes. Itinéraire : calcul Spansh attendu 30 s au plus.
- *26/12/2026* — Trajet : un seul calcul, l'exact plotter de Spansh (`/api/generic/route`). Le neutron plotter ignore le carburant et donne plus de sauts (34 au lieu de 20 sur l'essai).
- *26/12/2026* — Le calcul dure une minute ou plus : `POST /searches/travel` rend un numéro, `GET /searches/travel/{jobId}` se relit toutes les 2 s, `POST …/itinerary` crée l'itinéraire. L'API relit la route chez Spansh au lieu de la recevoir du client. Trajet impossible : Spansh reste « en cours » plusieurs minutes puis répond 500 avec `error` et `job` ; le client abandonne à 3 minutes.
- *26/12/2026* — FSD : valeurs améliorées de `ShipCalculator` (`JumpStatistics.Drive`), les mêmes que la fiche du vaisseau. Le FSD Mk II du Caspian (`overchargebooster_mkii`) multiplie par 6 près d'une étoile à neutrons, les autres par 4. Un module sans données fausse la masse, donc la portée.
- *26/12/2026* — Trajet à effacer : `source` vaut `tools` (`spansh` pour le reste), sans colonne de plus. L'effacement est fait par l'application, seule à connaître la position.
- *28/12/2026* — L'état du commandant (stocks, ingénieurs, vaisseaux) sort d'`Engineering` vers le sous-module `Commanders`, comme côté site : il l'enregistre et le rend, `Engineering` et `Outfitting` le lisent par `ICommanderStateRepository`. Inchangés : les routes `engineering/state` et `engineering/states` (appelées par les applications déjà installées), les codes d'erreur et la table `commander_engineering`.

## Hors périmètre

- Le CSV de l'itinéraire touristique : il ne contient que les noms de systèmes et les sauts.
- Idées écartées le 20/12/2026 (pas pour l'instant) : gains de la session calculés depuis le journal (les statistiques
  viendront de la base), historique des découvertes en base, alerte (vocale ou non) à l'arrivée dans un système pour une
  espèce de valeur (le filtre des astres suffit), premières découvertes du Codex, et relier les ventes réelles aux
  prélèvements (voir US-5).
- Recherche de planètes intactes à prélever (comme l'outil « untouched biology » d'Elite Nexus, sur Spansh) : un autre
  chantier, pas la V3.
