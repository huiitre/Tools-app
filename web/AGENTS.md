# AGENTS.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Development
npm run dev                  # Vite dev server (port 5173)
npm run dev:qa               # QA mode
npm run electron:watch       # Electron + Vite dev server with live reload

# Build
npm run build                # vue-tsc type-check + Vite production build
npm run electron:build       # Build Electron distributable (Linux AppImage, Windows NSIS)

# Lint
npm run lint:script          # ESLint on .ts/.vue files
npm run lint:markup          # Type-check via vue-tsc --noEmit

# Utilities
npm run preview              # Preview production build
npm run reset                # Clean node_modules + lock file
```

Tests : `npm run test` (vitest).

## Architecture

**Electron + Vue 3** desktop/web app. The same frontend is deployed as a Docker web app and as a packaged Electron application. Vue Router uses hash history in Electron mode and HTML5 history in web mode — the `useEnv` composable and router guards handle the difference.

### Frontend (`src/`)

Feature modules live under `src/modules/`. Each module owns its routes (`*.routes.ts`), Pinia store (`*.store.ts`), fetch functions, and components. The main modules are:

- **Auth** — login/logout, token storage, refresh flow
- **Dofus** — game tooling with sub-features: `hdv/` (market sniffer), `bankmanagement/` (bank sniffer), `workshop/`, `catalogue/`, `almanax/`, `switcher/` (account switcher)
- **Riot** — intégration Riot Games, sous-module `valorant/` (daily shop)
- **Admin** — panel d'administration réservé aux rôles ADMIN / TECH / OWNER
- **Settings**, **Downloads**, **Legal**

### Mécanisme de Mise à jour (`src/services/update/`)

L'application utilise une abstraction `IUpdateService` pour gérer les mises à jour de manière transparente entre le Web et Electron. Le composable `useAppUpdate.ts` centralise l'état `updateAvailable`.

#### Web (PWA)
1.  **Détection** : Un polling est effectué toutes les 10 secondes via `navigator.serviceWorker.getRegistration().then(r => r?.update())`.
2.  **Notification** : Le `WebUpdateService` s'interface avec l'objet `pwa` (alimenté par le plugin Vite PWA/Workbox) via `pwa.onNeedRefresh`.
3.  **Application** : `applyUpdate()` récupère le Service Worker en attente (`waiting`) et lui envoie un message `{ type: 'SKIP_WAITING' }`.
4.  **Finalisation** : Une fois le worker activé (`statechange` -> `activated`), la page est rechargée via `window.location.reload()`.

#### Electron
1.  **Détection** : `electron/update/AppUpdates.cjs` (créé par `main.cjs`, hors mode dev) appelle `autoUpdater.checkForUpdates()`.
2.  **Notification** : `update-available`, `download-progress`, `update-downloaded` et `download-failed` partent vers le renderer, avec la version trouvée ou téléchargée.
3.  **Bridge** : Le `preload.cjs` les expose à `ElectronUpdateService` ; `useAppUpdate` garde l'état, `offeredVersion` et `checking`.
4.  **Application** : `applyUpdate()` envoie l'IPC `apply-update` au processus principal.
5.  **Finalisation** : Le processus principal appelle `autoUpdater.quitAndInstall()`.

Shared infrastructure:
- `src/services/axiosInstance.ts` — Axios clients (`clientCore`, `clientCoreDofus`, and the Java clients v1/v2/v3, no longer called by any screen), each with request interceptors that inject the Bearer token and response interceptors that handle 401 → token refresh → retry. Exporte aussi `refreshSession()`, **seul point d'entrée du renouvellement de session** (voir ci-dessous).
- `src/stores/` — global Pinia stores for UI state and session cleanup on logout (`resetSessionStores()`).
- `src/composables/` — Vue 3 composables: `useEnv`, `useOS`, `useDevice`, `useScreen`, `useAppUpdate`, etc.
- `src/ui/` — theme management (dark/light + PicoCSS color scheme).

### Electron Main Process (`electron/`)

The main process is split into services using Node.js EventEmitter patterns:

| Directory | Purpose |
|-----------|---------|
| `electron/main.cjs` | App lifecycle, window creation |
| `electron/preload.cjs` | Context bridge — exposes IPC API to renderer |
| `electron/ipc/` | IPC handler registration (`sniffer`, `proxy`, `switcher`, `autofocus`, `capture`) |
| `electron/capture/` | Capture passive Dofus 3 via tshark (autofocus + prix HDV), voir plus bas |
| `electron/sniffer/` | Packet capture via tcpdump (SnifferService, BankSniffer, etc.) |
| `electron/proxy/` | MITM proxy using Node `net` module + iptables traffic redirection |
| `electron/switcher/` | Account switcher with global hotkeys (uiohook-napi) |

**Console fermée (EPIPE)** : lancée depuis le menu, l'AppImage n'a pas de terminal et toute écriture
console lève `EPIPE`. `main.cjs` ignore cette erreur sur stdout/stderr (sinon : un popup « A JavaScript
error occurred » par écriture), et `electron-updater` journalise via `LoggerService` (`autoUpdater.logger`).

**Release (CI GitLab depuis le 28/11/2026, `.gitlab-ci.yml`)** : toute la logique est dans
`scripts/ci/` (le YAML ne fait que l'enchaîner). `web-version.sh prod` calcule la prochaine version
(`semantic-release --dry-run`, commits de `web/` seulement, tags `vX.Y.Z`) ; l'image web part à chaque
push ; Electron (`gitlab-electron.sh` → `build-electron.sh`, `--publish never`, image
`ci-images/electron`) et la release (`gitlab-release.sh` → `web-release.sh` : tag + release GitLab avec
exe, blockmap, AppImage, `latest*.yml` en paquet générique, puis recopie sur la release GitHub par la
brique `github-release`) seulement s'il y a une version (`feat:`, `fix:`, cassant). Config :
`release.config.cjs` (plugin GitLab ou GitHub selon la CI qui le lance). Rétention sur GitLab : seules les 5 dernières versions
du paquet générique `release` sont gardées (`prune-packages.sh`, en fin de job `release`) ; les releases
GitHub gardent tous leurs fichiers. **Aucun commit de bot** : `package.json` n'est plus réécrit (sa `version` est figée), la
version est injectée au build (`APP_VERSION`, lue par `vite.config.ts` ; `-c.extraMetadata.version`
pour electron-builder). Le job `sync-version` (commit « chore: sync version from master » sur `qa`)
est supprimé. QA : version `X.Y.Z-qa+<sha>` (dernier tag + commit, `web-version.sh qa`). Si la
release échoue après le tag, relancer le job `release` : semantic-release voit le tag et ne republie
rien, pousser plutôt un nouveau `fix:`. Releases de vérification de cette chaîne : 2.70.2 sous GitHub Actions, puis première release par GitLab (28/11/2026).

**Liens externes (14/11/2026)** : `setWindowOpenHandler` de la fenêtre principale (`main.cjs`) envoie
tout `window.open` / `target="_blank"` en http(s) au navigateur du système (`shell.openExternal`) : une
fenêtre Electron n'a pas les sessions de l'utilisateur (Google Agenda de l'Almanax, liens d'atelier).
Une fenêtre Tools ne s'ouvre plus qu'en repli, si `openExternal` échoue ; les autres schémas gardent
le comportement par défaut d'Electron.

**Connexion Google (27/11/2026)** : le token ne revient plus par le lien `tools://` mais par un
serveur HTTP local (`electron/auth/GoogleLoopbackServer.cjs`, IPC `auth:google-loopback-start`
dans `electron/ipc/auth.ipc.cjs`). Au clic, Electron écoute sur `127.0.0.1`, port `0` (attribué par
le système, donc jamais en conflit avec un autre serveur local), et `Auth.vue` passe ce port à
`GET /auth/google/url?source=electron&port=…`. Le callback de l'API redirige vers
`http://127.0.0.1:<port>/auth/callback?token=…` ; le serveur affiche « Connexion réussie », envoie
`google-auth-token` à la fenêtre et s'arrête (sinon au bout de 5 min, ou à la connexion suivante).
Pourquoi : Chrome refusait parfois d'ouvrir `tools://` au bout des redirections Google, sans rien
afficher (page Google figée, aucun lancement du handler dans `journalctl --user`). Le deep link
`tools://` et `handleDeepLink` restent pour les versions d'Electron antérieures (API appelée sans
`port`).

**Mises à jour Electron** : vérifiées au chargement de la fenêtre principale **et toutes les 5 minutes**
(`UPDATE_CHECK_INTERVAL_MS` dans `main.cjs`), en production seulement. Plus fréquent risquerait d'être limité par GitHub.
Une version trouvée n'arrête pas la recherche (25/12/2026) : seul un téléchargement en cours la suspend, sinon le bouton
installait une version dépassée. Nouvelle vérification aussi (IPC `check-update`) au clic sur le bouton du header, à
l'ouverture de la note de version et juste avant le téléchargement. Le bouton et le bandeau affichent « installée → proposée ».
La note de version (`/downloads`, ouverte par le numéro de version du footer) propose la mise à jour sous le titre
(`UpdateBanner.vue`) ; aucun bouton de vérification dans le footer (demande de l'utilisateur). Si ses notes sont plus récentes
que la version proposée, elle annonce « en cours de publication » au lieu d'offrir l'ancienne ; si une version plus récente
que ses notes est trouvée, elle les relit.
Ne pas se fier à la note de version pour annoncer une mise à jour : elle paraît avant les fichiers (1 min 17 s pour la 2.75.0).

**Linux : Electron tourne en Wayland natif.** Une fenêtre Wayland ne peut pas se mettre au premier plan
d'elle-même, et `xdotool`/`wmctrl` ne la voient pas : la fenêtre switcher passe derrière le jeu à chaque
focus. Forcer X11 (`ozone-platform=x11`) a été essayé le 13/11/2026 : le process GPU plante en boucle
(`exit_code=139`, pilote NVIDIA) et l'application ne s'affiche plus. Ne pas réintroduire tel quel.

**Overlays génériques (12/12/2026)** : fenêtres au-dessus d'un jeu plein écran, transparentes, sans prise
de focus. Elles vivent dans un **process à part**, le même exécutable relancé avec `--overlay-host`
(branchement en tête de `main.cjs`), qui seul passe en X11 sous Linux : l'application reste en Wayland.
`--ozone-platform=x11` n'a d'effet que sur la ligne de commande (`appendSwitch` : GPU `exit 139`, aucune
fenêtre). Fichiers : `electron/overlay/` (`OverlayHost.cjs` côté hôte, `OverlayHostClient.cjs` qui le lance
à la première ouverture et lui parle en lignes JSON sur stdin/stdout préfixées `@@tools-overlay`,
`overlayWindowOptions.cjs`, `OverlayPrefs.cjs` : position par overlay dans `userData/overlay-prefs.json`),
`ipc/overlay.ipc.cjs`, `preloads/overlay.cjs` (`window.overlay`). Linux : `type: 'notification'` (KWin la
garde au-dessus) ; Windows : `alwaysOnTop` niveau `screen-saver` + `focusable: false` (non testé).
Déplacement : KWin ignore le glisser d'une fenêtre notification, l'hôte suit donc le curseur
(`getCursorScreenPoint` toutes les 16 ms) du mousedown au mouseup, avec `setBounds` et la taille demandée, **jamais `setPosition`** :
sur un écran mis à l'échelle (1,5), il agrandit la fenêtre d'un pixel par appel et sature la mémoire (PC figé le 23/12/2026) ; toute la carte se déplace sauf boutons,
liens et champs. `moveTop()` toutes les 2 s. Une position hors des écrans branchés retombe sur l'écran
principal. Front : `src/modules/Core/Overlay/` — route `/overlay/:id` (`meta.overlay`, le garde du routeur la
laisse passer sans session), `OverlayFrame.vue` (titre, croix, contour coloré, **chacun facultatif**, contenu
en slot), `overlay.registry.ts` (clé → composant, un module y ajoute le sien), `services/overlay.service.ts`
(`openOverlay({ id, component, props, title?, closable?, borderColor?, titleColor? })`, `titleColor` = texte du bandeau posé sur `borderColor`, `updateOverlay`, `closeOverlay`,
`onOverlayEvent`, `onOverlayClosed`), `useOverlayContent().emit(name, payload)` pour qu'un composant affiché
renvoie un événement à la fenêtre principale. Les données d'un overlay viennent toujours de la fenêtre
principale : la fenêtre d'overlay n'a ni session ni store. Composant de démonstration : `core-demo`. Sans `title` (20/12/2026), pas de bandeau : la croix et le cadenas flottent en haut à droite du contenu (classe `bare`) ; l'overlay « Système courant » est ainsi, sans bordure ni titre (choix de l'utilisateur). Couleurs du thème (19/12/2026) : la fenêtre d'overlay ne lit pas les réglages de l'application ; un module passe `readPicoAccent()` (`src/ui/picoTheme.ts` : `--pico-primary-background` en `borderColor`, `--pico-primary-inverse` en `titleColor`, ou dans ses `props`) et le relit à chaque changement de thème (`onPicoThemeLoaded`). Fait pour l'overlay des itinéraires.
Collage (26/12/2026) : `dockTo` = identifiant d'un autre overlay auquel celui-ci se colle, à moins de 30 px d'un de ses quatre bords (calculs purs et testés :
`electron/overlay/overlayDock.cjs`). Déplacer la cible emmène tout ; déplacer l'overlay collé le décolle ou le change de côté. Collé en haut ou en bas, il
prend la largeur de la cible ; partout, il ne dépasse pas la place à l'écran (`overlay:layout`, le contenu défile). Côté qui ne tient pas à l'écran : l'opposé,
le temps que la place revienne. Côté retenu dans `overlay-prefs.json` (`docks`, `free` = décollé, absent = en haut, ou libre à côté de la cible
avec `startsFree`, 27/12/2026 : première position calculée par `startBeside` et retenue aussitôt). Cible fermée : il reste où il est.
L'itinéraire se colle au « Système courant », sans bandeau de couleur ni bordure (choix de l'utilisateur).
Icône de Tools (20/12/2026, V4, essai) : en haut à gauche de tout overlay (`OverlayFrame.vue`, `public/pwa-192x192.png`) ; clic → `overlay:show-tools` → hôte → `OverlayHostClient` (`show-tools`) → `raiseWindowWithoutFocus` (`electron/desktop/raiseWindow.cjs`). Sous KDE Wayland, `showInactive` + `moveTop` n'ont aucun effet (essayé le 20/12/2026) : un script KWin chargé par `qdbus6` (`workspace.raiseWindow`, fenêtre retrouvée par `process.pid`, sortie de la réduction) la monte sans l'activer, vérifié (Konsole a gardé le focus). Ailleurs, ou si KWin échoue : `showInactive` + `moveTop`. Sans bandeau, le contenu est décalé de 28 px à gauche pour l'icône.
Cadenas facultatif (`lockable`) : fermé, l'overlay ne se déplace plus (refusé aussi par l'hôte) ; état
mémorisé avec la position. **Redimensionnement (20/12/2026, validé)** : option `resizable` (absente = non), coin bas-droit (`.resize-handle` de
`OverlayView.vue`), visible seulement déverrouillé ; **désactivé pour les overlays Elite** (décision de l'utilisateur, le
code est gardé). Une taille retenue est ignorée si l'overlay n'est pas `resizable` ; l'hôte suit le curseur comme pour le déplacement (`startResize`, minimum 160 × 80). Une fois
redimensionné, la fenêtre ne suit plus son contenu (`overlay:resize` ignoré) : le cadre remplit la fenêtre (`filled`)
et le contenu défile. Double-clic sur le coin : retour à la taille du contenu. Taille mémorisée par overlay
(`sizes` dans `overlay-prefs.json`, absente = ajustée au contenu). Événements : un seul écouteur IPC, `subscribeOverlay(id, { onEvent, onClosed })` ;
`onClosed(byUser)` distingue la croix de l'overlay d'une fermeture par Tools (ou avec lui).
Réouverture (25/12/2026) : l'overlay laissé ouvert est retenu en local storage (`Core/Overlay/utils/overlayMemory.ts`) et rouvert par
`restore…Overlay()`, une fois le journal relu (`useEliteBackgroundSession`) ; fermé par l'utilisateur, il est oublié. `Core/Overlay/services/overlayWindow.ts` (`bindOverlayWindow`, 28/12/2026) porte ouverture, mise à jour, fermeture et mémoire ; seul l'overlay des missions l'utilise pour l'instant. Page rechargée
(`did-navigate`) : l'application ferme tous les overlays, la page rouvre les siens.
**Presse-papiers** : `window.electron.writeClipboard(text)` (IPC `clipboard:write-text`). Sous Wayland, une
fenêtre sans focus ne peut pas écrire le presse-papiers (échec muet, vérifié le 12/12/2026 avec `wl-paste`) :
l'écriture passe donc par l'hôte des overlays (X11, accepté sans focus), lancé au besoin même sans overlay ouvert ; dans un overlay,
`useOverlayContent().copy(text)`. Premier utilisateur : l'overlay des itinéraires planifiés, ex-Road to Riches
(`modules/EliteDangerous/itinerary/overlay/`, voir `api/Modules/EliteDangerous/README.md`, US-3).
Fermeture de Tools : l'hôte voit ses fenêtres se fermer et écrit dans un tube déjà fermé (EPIPE) ; il
écoute donc l'erreur sur stdout/stderr et s'arrête (sans ça : popup « A JavaScript error occurred » et
hôte orphelin, vu le 12/12/2026). Piège de test : fenêtre principale cachée derrière d'autres, ses `<Transition>` restent figées
(`fade-leave-active`) ; sans effet pour l'utilisateur.

**Journal d'Elite Dangerous (13/12/2026)** : socle commun à toutes les pages Elite. Chaîne : fichier → Electron →
distributeur → adaptateur du domaine → store métier → pages et overlays. **Seul l'adaptateur connaît le journal.**
- `electron/eliteJournal/` : `journalFolder.cjs` (détection : bibliothèques Steam/Proton sous Linux, `Saved Games` sous
  Windows), `JournalReader.cjs` (depuis le 20/12/2026, décision de l'utilisateur : relit **tout l'historique**, du premier
  fichier au fichier en cours, en un seul lot `sessionStart: true`, `live: false`, puis relève les nouvelles lignes chaque
  seconde ; un nouveau fichier, relance du jeu comprise, est la suite du même flux, sans remise à zéro. Mesuré sur le
  journal réel : 104 fichiers, 84 500 événements, ~0,6 s du fichier aux stores, 42 Mo gardés par le distributeur.
  Remplace la relecture « depuis le dernier saut, 20 fichiers au plus »),
  `GameStateFileReader.cjs` (19/12/2026 : fichiers d'état réécrits en entier par le jeu, `Status.json`, `NavRoute.json`,
  `Cargo.json`…, transmis à chaque modification, IPC `elite-journal:state-file`), `JournalService.cjs` (dossier, état),
  `JournalPrefs.cjs` (`userData/elite-journal-prefs.json`). `GameProcessWatcher.cjs` (20/12/2026) : jeu lancé ou non, vérifié toutes les 5 s (Linux : premier argument de `/proc/<pid>/cmdline` = `EliteDangerous64.exe`, WatchDog64 le cite aussi dans ses arguments ; Windows : `tasklist`), IPC `elite-journal:game-running`, `gameRunning` du store du journal ; plantage compris, sans attendre `Shutdown`. Electron transmet **tous** les événements et fichiers sans
  filtre ni métier : une nouvelle page n'a pas à y toucher.
- **Organisation du module Elite (19/12/2026, décision de l'utilisateur)** : même convention que les autres modules,
  un dossier par sous-module dans `src/modules/EliteDangerous/`, sans couches `domain/ application/ infrastructure/`
  (essayées le même jour puis retirées) :
  - `journal/` : socle commun (types, distributeur, pilotage d'Electron, `useEliteBackgroundSession.ts` qui branche
    les adaptateurs). **`journal/journal.events.ts` est le seul endroit qui décrit le format du jeu** (événements et
    fichiers d'état, champs lus par Tools) : un adaptateur importe ses types de là et n'en déclare aucun (20/12/2026,
    décision de l'utilisateur, après des types redéclarés dans plusieurs adaptateurs).
  - **Un seul lecteur par donnée d'identité** : `Commander`/`LoadGame` ne sont lus que par `commander/journal/` ; les
    autres sous-modules lisent `commander.store` (l'exobiologie y prend le FID). Le commandant est branché en premier.
    Un même événement lu par deux adaptateurs pour des usages différents reste permis (`Scan` : système courant et
    découvertes non vendues).
  - **Une donnée, un propriétaire (27/12/2026, décision de l'utilisateur)** : un store porte un métier ou un état d'interface, jamais une
    page. La donnée est rangée chez celui à qui elle appartient en jeu ; une page la lit là, sans copie ni second lecteur.
    - Commandant (`commander/store/`) : `commander.store` (identité, crédits, rangs), `inventory.store` (matériaux et casier à pied, qui le
      suivent d'un vaisseau à l'autre), `engineers.store` (sa progression chez les ingénieurs).
    - Vaisseau (`ship/store/`) : `ship.store` (vaisseau piloté, carburant, soute, drones compris), `fleet.store` (vaisseaux possédés et modules),
      `moduleStorage.store` (modules en réserve, 28/12/2026 : journal seul, inconnus de l'API, donc absents là où le jeu n'est pas installé).
    - Ingénierie : seulement plans, recettes, wishlist, projets, liste de courses, ordre de passage. Son affichage (vue, onglet, overlay
      ouvert) est à part, dans `engineeringView.store`.
    - `commander.store.shownFid` : le commandant dont les pages montrent les données, celui en jeu, sinon le dernier connu de l'API.
    - `commander/store/commanderSync.store.ts` : seul échange de cet état avec l'API. Les adaptateurs lui passent ce que leur store vient de
      garder (`observe`, envoi 2 s après le dernier relevé) ; il relit ensuite flotte et ingénieurs, et `saved` change : ce que l'API calcule
      du stock se relit à ce signal. Les routes de l'API restent sous `engineering/`.
    - Déconnexion : `resetSessionStores()` vide tout ce qui appartient au compte ; un nouveau store de ce genre s'y ajoute.
  - `shared/` : ce qui sert à plusieurs sous-modules (`shared/utils/formatCredits.ts`), comme `shared/` de Temtem. Objets du jeu, les mêmes
    pour tous : `gameItems.store` (nom, famille, grade), `materialFamilies.ts`, `displayName` (nom français, sinon anglais).
  - `navigation/`, `ship/`, `system/` : chacun `store/`, `types/`, `utils/` (règles pures, testées) et `journal/`
    (adaptateur : événements et fichiers d'état → types du sous-module). `navigation/` et `ship/` n'ont pas de page.
  - `system/` porte aussi la page « Système courant », ses composants et son overlay. L'overlay affichera plus tard
    d'autres choses que le système (objectif : dépasser Elite Nexus et Elite Intel) : il quittera alors `system/`.
  - `itinerary/` : itinéraires planifiés, tous types d'export Spansh (US-8 de `api/Modules/EliteDangerous/README.md`) ; `components/` : navigation du module.
  - `fleetCarrier/` (23/12/2026, US-9 de `api/Modules/EliteDangerous/README.md`) : `journal/fleetCarrier.journal.ts` traduit les
    événements du carrier en relevés, `store/` les envoie à l'API (dernier état seulement, 2 s après le dernier événement) et garde
    le carrier complet qu'elle rend. Phases du saut : `utils/carrierJump.ts`, déduites de l'heure de départ et de l'arrivée vécue à bord ; `composables/useCarrierJump.ts`
    fait avancer le décompte seul, sur la page comme dans l'overlay. Bloc de l'overlay « Système courant » :
    `CarrierOverlayBlock.vue`, en tête de l'overlay. Prochain système à copier en haut de la page :
    `CarrierNextSystem.vue` ; distance maximale, réservoir seul puis avec la soute : `CarrierRangeSummary.vue` (calcul de l'API). Soute
    entre deux relevés du jeu : `CargoTransfer`, et ses propres achats et ventes au marché du carrier. Carte : `galaxy/utils/mapCarrier.ts`. Réglages : `settings/components/FleetCarrierSection.vue`.
    Calcul d'une route (25/12/2026) : sous-onglet « Fleet carrier » de la Recherche, `CarrierPlannerPage.vue` et `store/carrierPlanner.store.ts`
    (départ, étapes ajoutées une à une, arrivée) ; aperçu `PlannedRouteSummary.vue`, puis « Suivre cet itinéraire ».
  - `engineering/` (24/12/2026, règles métier dans `api/Modules/EliteDangerous/README.md`) : page Ingénierie, quatre vues (vaisseaux,
    autres recettes, liste de courses, ingénieurs). Tout le calcul est dans l'API. `store/engineeringPlan.store.ts` porte plans, recettes et
    wishlist, `store/shipBuilds.store.ts` les projets : l'API met la wishlist à jour avec le projet, le store la relit ensuite.
    Soute et casier (27/12/2026) : le journal donne souvent `Cargo` et `ShipLocker` sans contenu ; il est alors lu dans `Cargo.json` et
    `ShipLocker.json` (même forme), le relevé le plus récent gagne. Soute lue par `ship/journal/`, casier par
    `commander/journal/inventory.journal.ts`. Les drones sont une marchandise (`drones`).
    Matériaux plafonnés selon leur grade (300, 250, 200, 150, 100), car le journal annonce aussi ce que le jeu perd au maximum (01/01/2027) : le
    catalogue des objets est donc chargé avant la lecture du journal (`useEliteBackgroundSession.ts`).
    Bloc « À bord » (27/12/2026, `ship/components/OnBoardBlock.vue`, dernier du tableau de bord, repliable, pas dans les overlays) : matériaux
    en trois colonnes, sous une ligne pour la soute, drones compris. Quantités en direct du journal (`inventory.store` `materials`, `ship.store` `cargo`) ; noms, types et
    grades par `GET engineering/items` (`shared/store/gameItems.store.ts`).
    Liste de courses (27/12/2026) : `store/shoppingList.store.ts` relit celle de l'onglet choisi tant que la page ou l'overlay est affiché.
    Ordre de passage (01/01/2027, décision de l'utilisateur) : `VisitsBlock.vue`, en haut de la liste de courses et selon son onglet, plus dans « Ingénieurs ».
    Il est lu avec la liste, sur le même stock. Prêt ou non : `ReadinessLabel.vue` et `readinessView` (`utils/readiness.ts`), communs à la wishlist,
    à l'ordre de passage et à l'assistant IA ; aucun calcul au front. Nom de système à copier : `CopySystemButton.vue`.
    Une ligne s'écrit partout « module : amélioration » (`lineLabel`), effet expérimental en rose derrière (classe `experimental`), noms français par `blueprintLabel` et `improvementLabel` (l'anglais reste l'identifiant, en infobulle) ; l'ordre de passage met devant le grade à atteindre, à sa couleur.
    Cocher une ligne de l'ordre de passage la retire de la wishlist, comme la croix (02/01/2027, décision de l'utilisateur) : `useWishlistRemoval.ts`, commun aux deux.
    Overlay `elite-shopping-list` (`overlay/`, contenu calculé par `utils/shoppingOverlay.ts`, testé ; échanges par courtier communs à la page : `utils/traderFamilies.ts` ; ligne de chaque matériau chez le courtier : `utils/traderLines.ts`) : courtiers utiles, échanges et ce qu'il
    restera à trouver, pour l'onglet choisi ; libre au départ, peut se coller à « Système courant ».
    Courtier le plus proche (27/12/2026) : `journal/materialTraders.journal.ts` le demande au lancement et à chaque arrivée en direct,
    `store/shoppingList.store.ts` quand les familles à échanger changent sur place ; l'API ne cherche que ces familles.
    Bouton « suivant » (02/01/2027, décision de l'utilisateur), page et overlay : `showNext` du store passe au courtier d'après parmi les 5 reçus, puis reboucle.
    Les courtiers passés le restent d'un saut à l'autre, rien n'est enregistré : tout est oublié à la fermeture de Tools.
    Briques communes de `components/`, à réutiliser avant d'en écrire une autre : `DialogFrame.vue` (fenêtre : croix, Échap, clic sur le fond),
    `BlueprintOptions.vue` (choix d'un plan ou d'un expérimental), `ModuleRow.vue` (emplacement, module, amélioration, grade),
    `ShipButton.vue` (entrée d'une liste de vaisseaux), `GradeLevel.vue`, `engineering.scss` (couleurs des grades et des états, `.option`).
    « Mes vaisseaux » (29/12/2026, décision de l'utilisateur) : même éditeur que les projets (`BuildEditor.vue`, `build` null et `source` = le vaisseau).
    Tout s'y change, emplacements vides compris, sans rien enregistrer ; « Copier en projet » est mis en avant dès qu'il y a une modification,
    « Annuler les modifications » revient au vaisseau réel. Un vaisseau relu en jeu remplace l'affichage, sauf modification en cours. La wishlist ne se remplit
    plus d'ici, seulement par un projet ; `BlueprintDialog.vue` modifie une ligne existante. Fiche indisponible : `ShipModulesBlock.vue`, à lire seulement.
    « Comparer ce vaisseau » est désactivé pendant une modification, projets compris : la comparaison relit ce qui est enregistré.
    La page lit l'état de l'éditeur ouvert par sa référence (`ready`, `changed`, `save`).
    Écarts d'un projet : `statisticGroups(statistics, baseline)`, comparé au vaisseau copié (`sourceShipOf`), sinon à celui d'usine.
    Nouveaux modules d'un projet (28/12/2026) : `NewModulesBlock.vue` sous les modules, avec « non enregistré » pendant une modification, calcul `newModules` (`utils/newModules.ts`), même vaisseau de
    comparaison. Comparés en nombre : un module déplacé ou amélioré autrement n'y est pas. « Déjà possédé » vient de `moduleStorage.store` : `StoredModules`
    donne toute la réserve à l'ouverture de l'équipement, `ship/utils/moduleStorage.ts` la suit entre deux relevés.
    Où les acheter (30/12/2026) : `ModuleSellersBlock.vue` dans ce bloc, ce que chaque station vend ou non par `utils/moduleSellers.ts` (commun à l'outil IA
    `elite_module_sellers`). Cherché une fois à l'ouverture d'un projet, position connue ; ensuite au bouton seulement, avec un avertissement si la liste a changé.
    « Voir sur … » (01/01/2027, décision de l'utilisateur) : un seul bouton et une seule pop-up, chaque site (Inara, Spansh) implémente `SearchSite` dans
    `searchSites/` et s'ajoute à `SEARCH_SITES`. Vaisseau d'un projet parti de l'usine cherché avec ses modules (`shipToBuy`) ; système à permis jamais visité en dernier.
    Disposition (27/12/2026, demande de l'utilisateur) : statistiques en bandeau au-dessus de la liste et des modules
    (`StatisticsBlock.vue`), sous les modules sur téléphone. Lignes `detail` (résistances, dégâts par type) derrière « Détails », choix en local
    storage. Modules sur deux colonnes s'il y a la place (`.module-groups` de `engineering.scss`), une seule sinon.
    Wishlist (31/12/2026, décision de l'utilisateur) : dans « Mes projets » seulement, sous les modules, limitée au projet ouvert ; plus dans « Mes vaisseaux ».
    Essais par grade (31/12/2026) : automatiques, calculés par l'API selon le rang chez l'ingénieur ; aucun calcul au front. `defaultRolls` ne dit que les
    grades voulus. Un + ou − dans `BlueprintDialog.vue` rend la ligne manuelle (`manualRolls`), « Remettre en automatique » relit l'API. La liste de
    courses affiche les essais de son onglet (`ShoppingLine.rolls`), un projet les siens. Assistant IA : `elite_update_wishlist`, action `setRolls`.
    Blocs de hauteurs inégales (31/12/2026, demande de l'utilisateur) : colonnes CSS (`columns`), jamais une grille, qui laisse un trou sous le bloc court ;
    un bloc n'est jamais coupé. L'ordre remplit les deux colonnes : `EQUIPMENT_GROUPS` (modules), fabriqués en dernier (matériaux), famille
    la plus longue en premier (échanges).
    « Comparer » (27/12/2026) : `CompareBlock.vue`, deux ou trois vaisseaux possédés, projets ou vaisseaux d'usine ; choix en mémoire
    (`store/shipComparison.store.ts`), calcul `comparisonGroups` (écarts avec le premier) et `comparedSlots`, modules seulement pour un même
    modèle. Une statistique s'ajoute à un seul endroit, `MEASURE_GROUPS` (`utils/shipStatistics.ts`) : bandeau, écarts et comparaison la lisent.
    Améliorations d'un ingénieur (27/12/2026) : `EngineerWorks.vue` et `engineerWorks` (`utils/engineerWorks.ts`), tirées des plans et des
    recettes déjà chargés, sans route de plus.
    Recherche (`searchEngineers`) : les deux listes d'ingénieurs, pas les déblocages ; tri par état de déblocage, puis grade.
    Vaisseau ou projet d'une ligne : `lineShipLabel` (`utils/shipBuild.ts`). « Manquants seulement » est en local storage, vue et liste ouvertes
    en mémoire (Pinia).
  - `search/` (25/12/2026, US-10 de `api/Modules/EliteDangerous/README.md`) : page Recherche. Un sous-onglet = une route enfant dans
    `search.routes.ts`, `SearchPage.vue` les affiche tous. `store/bodySearch.store.ts` porte critères (local storage), résultats, choix et vérification
    du ×5 ; `journal/visits.journal.ts` et `store/visits.store.ts` gardent systèmes visités, astres scannés et prélevés. Valeurs acceptées
    par Spansh : `utils/bodyChoices.ts`. Un champ de saisie vidé vaut '' : `cleanCriteria` le remet à null, seul endroit qui le fait.
    Champ d'un nom de système, avec suggestions : `components/SystemNameField.vue`, à réutiliser pour les autres recherches.
    Systèmes (01/01/2027) : `SystemSearchPage.vue`, `store/systemSearch.store.ts`, valeurs de Spansh dans `utils/systemChoices.ts`. Onglets génériques, rien de propre à un
    usage (règle de l'utilisateur). Commun aux recherches : `useSearchPage.ts`, `store/savedSearches.ts`, `store/searchOrigin.ts`, `ResultsFrame.vue`,
    `SystemRow.vue` ; un store de recherche respecte `SearchPageStore`.
    Trajet (26/12/2026, US-12) : `travel/TravelPlannerPage.vue` et `travel/travelPlanner.store.ts` (lance le calcul puis le relit, continue si on change de
    page). `itinerary.store.ts` efface à l'arrivée un trajet dont la source est `PLANNED_TRAVEL_SOURCE`. Points des prochaines étoiles :
    `system/components/StarDots.vue`, commun à l'overlay du système et à celui des trajets.
    Ouvrir une recherche système depuis le site : `?search=<code>` ; ouvrir un itinéraire tout juste créé : `itineraries?open=<id>`.
  - `gameTexts/` (02/01/2027, décision de l'utilisateur) : seul endroit des textes du jeu. `gameText.ts` les garde en mémoire, chargés au lancement
    (site compris) : `gameText(code)` pour un code du journal, `listText(liste, valeur)` pour une liste (planètes, types de module, gouvernements…).
    `journal/` est le seul à lire les `X_Localised`, avant tous les autres adaptateurs, qui demandent ensuite le texte par son code ; exceptions, des
    noms propres : station et pilote. Nouvelle sorte de texte : ses événements dans `EVENTS`. `store/` envoie à l'API ce qui est vu en jeu ;
    `learned` change quand la base en a gagné, les pages affichées se relisent. Un nouveau libellé du jeu s'ajoute par migration dans `game_text`,
    jamais dans le code ; les formulations propres à Tools y restent. Overlay (autre process) : textes reçus en prop (`gameTextsOf`).
    Tests : `tests/gameTexts.setup.ts` charge les textes de la migration.
  - `missions/` (28/12/2026, US-13 de `api/Modules/EliteDangerous/README.md`, sans API) : `journal/missions.journal.ts` traduit les événements de mission,
    les primes et les meurtres ; `utils/missionLog.ts` (suivi) et `utils/missionView.ts` (tri, temps restant), règles pures testées.
    **Un fichier par genre d'objectif** (`objectives/`, 29/12/2026, décision de l'utilisateur) : `killObjective.ts` (cibles), `cargoObjective.ts`
    (marchandise en soute, achetée ou fournie). Chacun implémente `MissionObjective` ; un nouveau genre s'ajoute à la liste de `missionProgress.ts`.
    Une mission sans objectif suivi (données, don, assassinat, type inconnu) n'a pas d'avancement. L'objectif vient des champs du journal
    (`KillCount`, `Commodity`), pas du nom du type. `missions.store` calcule `progress` sur toutes les missions : la soute se partage entre elles.
    `store/missions.store.ts` porte les missions de chaque commandant, `store/missionFilter.store.ts` les décochées (`localStorage`
    `elite.hiddenMissions`). `MissionLines.vue`, props seules, est commun à `MissionsBlock.vue` (tableau de bord) et à l'overlay `elite-missions` (`overlay/`).
  - `shared/components/CollapsibleCard.vue` (28/12/2026) : carte repliable du tableau de bord (missions, astres, à bord), état en `localStorage` (`elite.dashboard.*`).
- **Page d'onglet : une seule racine (23/12/2026)**, sans commentaire HTML avant elle : en développement Vue le compte comme
  une seconde racine, la transition entre onglets (`EliteDangerous.vue`) ne se termine pas et tous les onglets restent vides.
- **Tester sans le jeu (23/12/2026)** : `npm run elite:replay -- <fichier> [--from <date>] [--delay <secondes>]` écrit un
  faux journal dans `.local/elite/journal/` (non versionné), ligne par ligne ; choisir ce dossier dans les paramètres du
  module. Le fichier est un journal du jeu, ou un itinéraire exporté depuis Tools (un saut inventé par étape).
- Prélèvements non vendus (20/12/2026, règle d'Elite Nexus) : `exobiology/store/unsold.store.ts`, règles
  `utils/unsoldSamples.ts` (testées). + chaque `ScanOrganic` Analyse (valeur, ×5 attendu comme la prédiction), − chaque
  `SellOrganicData` (par symbole d'espèce puis nom, ×5 apparié), vidée au `Died`. Vérifié identique à Nexus sur tout
  l'historique réel (19 analyses, 1 375 596 400 cr). Rappel `UnsoldReminder.vue` dans l'overlay à quai d'une station
  qui a le service `vistagenomics` (`DockedStation.services`, lu dans `StationServices`). Une vente sans détail
  d'espèces ne retire rien (absente de l'historique ; pas de bouton « vider la liste »).
- Historique d'exobiologie (20/12/2026, US-5a de `api/Modules/EliteDangerous/README.md`) : `sampling.journal.ts` envoie
  aussi chaque `ScanOrganic`, chaque ligne de `SellOrganicData` et chaque `Died` (perte = prélèvements non vendus avant
  la remise à zéro), rangés par commandant (FID lu dans `commander.store` ; rien n'est envoyé avant lui), au store
  `exobioHistory.store.ts` : envoi groupé 2 s après le dernier événement, un lot de 500 au plus par commandant, sous
  le nom du commandant en jeu, sinon le dernier vu pour ce FID (`fetch/exobiology.fetch.ts`, corps `{ commander, items }`),
  seulement avec le rôle User du module. Tout l'historique est renvoyé à chaque démarrage, l'API ignore les doublons ;
  un échec n'est pas retenté (le démarrage suivant le refait).
- `statistics` (20/12/2026, US-5b, refaite en v0.2 le même jour) : onglet « Statistiques », avant-dernier, une suite de
  blocs (le premier : « Exobiologie », `components/ExobioStatisticsBlock.vue`). Lit l'API (`GET /elite-dangerous/exobiology/history`,
  tout l'historique en un appel), donc visible aussi sur le web. Règles pures `utils/exobioStats.ts` (testées : cumuls,
  ×5 attendu via `payout`, tranches heure / jour / mois en heure locale selon la fenêtre, totaux de la fenêtre visible).
  Préréglages 24 h → Tout, zoom libre, case « Afficher les Log et Sample » (décochée par défaut), vue tableau.
- **Graphiques : Apache ECharts** (20/12/2026, décision de l'utilisateur : une librairie fiable plutôt qu'un graphique
  maison qui s'alourdit). Seul `src/components/charts/TimeSeriesChart.vue` importe ECharts (modules importés un par un,
  locale FR déclarée dans `vite-env.d.ts`) : panneaux superposés qui partagent l'axe du temps et le zoom, séries `step` /
  `points` / `bars` décrites par `timeSeriesChart.types.ts`, infobulle en lignes de texte, fenêtre visible en
  `v-model:window`, axes verticaux recalés sur la fenêtre (`zeroBased` pour les barres), couleurs relues dans les
  variables Pico au changement de thème. Palette : celle de la Bourse (validée). Piège de capture headless : le temps
  virtuel fige les transitions de Pico, un bouton actif peut paraître ne pas l'être ; vérifier le DOM.
- `galaxy` (20/12/2026, demande de l'utilisateur) : onglet « Carte galactique », juste après le tableau de bord, une suite de
  blocs comme les statistiques (d'autres viendront). Premier bloc `components/GalaxyRegionMapBlock.vue` : carte des 42 régions
  de klightspeed (`EliteDangerousRegionMap`, MIT, copie et licence dans `galaxy/assets/`), SVG inséré tel quel (une région =
  `path` `Region_NN`, mêmes numéros que `CodexEntry.Region` et les règles de `species.json`), survol entouré, zoom molette
  autour du curseur et boutons, déplacement au glisser, double-clic = vue d'ensemble (`utils/mapView.ts`, testé). Le zoom
  réécrit le `viewBox` du SVG (`toViewBox`) au lieu d'un `transform` CSS : `vector-effect: non-scaling-stroke` ignore le
  zoom CSS et les traits grossissaient à fort zoom. Grille `9rem | carte | 1fr` : points d'intérêt à gauche, carte décalée à gauche pour laisser la place
  au détail d'une région à droite, qui ne la déplace pas en s'ouvrant (demandes de l'utilisateur). Boutons de zoom au-dessus
  de la carte. Piège : Pico agrandit la taille de base (`rem`) avec la largeur de l'écran, une largeur en `rem` grandit avec. Clic sur une région (appui sans glisser de plus de 5 px) : surlignée en blanc, détail à droite
  (`components/RegionDetailPanel.vue`, sous la carte sous 900 px, arrêté au bas de la carte et défilant seul,
  barre fine, demande de l'utilisateur : la page ne s'allonge pas ;
  possibles et impossibles côte à côte s'il y a la place, nom d'espèce sans le genre) ; un clic hors des régions garde la
  région affichée : points d'intérêt de la
  région (`Landmark.region`), puis seulement les espèces qui dépendent de la région (tous leurs jeux de règles en fixent une),
  par genre, possibles / impossibles, valeur de base (règles `exobiology/utils/regionSpecies.ts`, testées sur `species.json` ;
  `regionOk` exporté de `bioPredict.ts`). Choix de l'utilisateur (recommandation) : les 74 espèces possibles partout ne sont pas
  listées. Liste des points d'intérêt à gauche, compacte (nom seul, détail au survol ; sous la carte sous 900 px) : un
  clic y centre la carte (zoom ×6) avec un glissement animé (`flyTo`, interrompu par la molette ou le glisser). Repères en vert
  `#6dff9e` (le beige se voyait mal sur l'orangé), le commandant en bleu, avec un repère façon carte galactique du jeu
  (pyramide renversée au-dessus d'un point lumineux, demande de l'utilisateur). Le SVG
  (2,4 Mo) dépasse la limite du précache PWA (2 Mo) : exclu du précache (`globIgnores` de `vite.config.ts`, sinon le build
  de production échoue, vu le 20/12/2026), chargé à l'ouverture de l'onglet. Repères (`utils/landmarks.ts`, choix de
  l'utilisateur, coordonnées EDSM) : Sol, Colonia, Sagittarius A* et Explorer's Anchorage (un seul repère, 3,7 al), Beagle
  Point, Cœur et Âme, Rosette, NGC 7822 ; repère bleu sur le système courant (`navigation.currentSystem`, passé par la
  page) ; cercle de la bulle (150 al, chiffre officiel d'avant la colonisation, à l'essai) affiché seulement à fort zoom (rayon
  ≥ 12 px, zoom jusqu'à ×40). Projection `utils/galaxyProjection.ts` (testée ; vérifiée : Sol en Inner Orion Spur, Beagle Point
  en The Abyss).
- `exploration` (20/12/2026, règle et formules d'Elite Nexus) : données de découverte non vendues sur tout l'historique.
  `utils/cartographicValue.ts` (valeur d'un astre : k de la classe, masse, cartographie, efficacité, Odyssey, première
  découverte), `utils/explorationLedger.ts` (systèmes scannés : `Scan`, `FSSDiscoveryScan`, `FSSAllBodiesFound`,
  `SAAScanComplete` ; vendus par `MultiSellExplorationData` / `SellExplorationData`, perdus au `Died` ; un système laissé
  de côté par une vente n'est plus compté), testés. Store `exploration.store.ts` hors réactivité (milliers de systèmes,
  compteur `version`). Vérifié identique à Nexus sur l'historique réel (58 systèmes, 41 587 905 cr). Estimation : le
  montant réel n'est connu qu'à la vente.
- Distributeur (`journal/journal.dispatcher.ts`) : `subscribeJournal({ onReset, handlers, stateFiles })`
  abonne un adaptateur aux types d'événements et aux fichiers d'état voulus ; branché tardivement, il reçoit la session
  en cours et la dernière version de chaque fichier. `live` vaut `false` pour un événement relu : ne déclencher aucune
  action (copie, annonce) dans ce cas. `onReset` : lot de l'historique (démarrage de la lecture, autre dossier) ; les fichiers d'état sont relivrés
  après l'historique, car plus récents (25/12/2026 : sinon Tools lancé en pleine partie gardait les crédits du chargement). Tous les adaptateurs s'abonnent au lancement de Tools (`useEliteBackgroundSession`, appelé par
  `App.vue`), avant la lecture, quelle que soit la page ; le distributeur garde tout l'historique pour un abonné tardif.
- `navigation` : où est le commandant (`currentSystem`, `lastArrival`, `nearbyBody`, `dockedStation`), d'où il vient
  (`arrivals`), où il va (`jumpTarget`, `plottedRoute` lue dans `NavRoute.json`, et `nextJump` : étoile, écopable,
  sauts restants, dernier saut, longueur du saut (`jumpLy`, route tracée seulement), destination, son étoile, distance restante en suivant la route (`StarPos` de
  `NavRoute.json`), 2 étapes suivantes, et `ahead` : **toutes** les étapes restantes, cible et destination comprises (route complète gardée pour d'autres usages, la vue coupe) ; règles dans `navigation/utils/nextJump.ts`), `jumpStartedAt` (`StartJump`
  hyperespace jusqu'à l'arrivée ; annulé quand un `Status.json` postérieur n'a plus les bits FSD en charge 1<<17 ni
  saut 1<<30) et `galaxyMapOpen` (`GuiFocus` 6). Le jeu annonce souvent la
  cible suivante avant l'arrivée (`FSDTarget` puis `FSDJump`) : l'arrivée n'efface que la cible atteinte. Pendant le saut, `nextJump` montre le système de `StartJump` (`jumpingTo`), pas la cible
  sélectionnée en plein tunnel (vu le 20/12/2026 : `FSDTarget` suivant 5 s après `StartJump`). `StartJump` n'arrive qu'à la fin de la charge (~15 s).
- `ship` : carburant (`Status.json`, gardé hors du vaisseau) et capacité du réservoir (`Loadout`) ; vaisseau piloté (`info` : modèle via `utils/shipNames.ts`, table reprise d'Elite Nexus, nom, immatriculation, rachat, portée max), d'après le dernier `Loadout`.
- `commander` (20/12/2026, décision de l'utilisateur : **rien en base**, pas d'affichage web) : nom et FID (`Commander`, `LoadGame`), mode de jeu, crédits (`LoadGame` puis `Balance` de `Status.json`), rangs (`Rank`, `Progress`, `Promotion` repart à 0 %). Un `Status.json` antérieur au dernier chargement de partie est ignoré : il appartient au commandant précédent. Noms des rangs en anglais (ceux du jeu, tables d'Elite Nexus) : `utils/ranks.ts`. Colonne `components/CommanderPanel.vue` à gauche du tableau de bord (20/12/2026, demande de l'utilisateur : le reste de la page commence en haut ; collante au défilement, repasse au-dessus sous 900 px ; exploration et exobiologiste mis en avant, autres rangs avec leur barre de progression), absent de l'overlay.
- `system` : contenu du système courant (`Scan`, `FSSDiscoveryScan`, `FSSBodySignals`, `SAASignalsFound`,
  `FSSAllBodiesFound`) : astres triés par distance, type, signaux biologiques et géologiques, genres après le DSS,
  déjà découvert / cartographié. Ceintures d'astéroïdes ignorées ; événements d'un autre système ignorés.
  Garde aussi les détails du scan utiles à l'exobiologie (`details` : parents, atmosphère, gravité, température,
  pression, volcanisme, matériaux, période, `WasFootfalled`), les genres en symboles (`genera` : `symbol` + `label`),
  les échantillons `ScanOrganic` (`organics` : Log = 1, Sample = +1, Analyse = 3), `StarPos` et habité ou non.
- Astres connus avant le scan FSS (20/12/2026, US-7 de `api/Modules/EliteDangerous/README.md`) : à une arrivée en
  direct, et une fois au démarrage pour le système courant (`onHistoryLoaded` du distributeur, fin du lot de l'historique), `currentSystem.store.loadKnownBodies` appelle l'API (`system/fetch/galaxy.fetch.ts` : Spansh, EDSM
  en secours, puis foulé par EDGalaxyData). Règles `system/utils/knownBodies.ts` (testées) : astre ajouté avec
  `knownFrom` (source) tant que le commandant ne l'a pas scanné, astre déjà scanné jamais touché, signaux du
  commandant prioritaires, foulé demandé pour 6 astres atterrissables et biologiques au plus, sinon « probablement pas »
  si la base n'a rien depuis Odyssey. Nuage gris `mdi-cloud-outline` à côté du nom (page et overlay).
- `exobiology` (20/12/2026) : prédiction des espèces par astre, portage TypeScript du moteur d'Elite Nexus
  (`bio_predict.rs`, `exobio.rs`) et de ses données (`data/species.json`, `genera.json`, copiées telles quelles).
  Règles « telles quelles » pour commencer (décision de l'utilisateur), à améliorer ensuite.
  `utils/exobioKnowledge.ts` (chargement, recherche par nom ou symbole, régions), `utils/bioPredict.ts` (notation
  souple par jeu de règles, présence des genres bornée par le nombre de signaux, plafond 0,97, bonus ×5),
  `utils/bodyExobiology.ts` (astre du store → lignes : échantillonnées / analysées, genre confirmé au DSS, probables).
  Vérifié identique à l'original sur 4 106 lignes (426 astres avant DSS, 232 après) tirées des journaux réels.
  Région galactique (20/12/2026) : celle du système courant, calculée comme le jeu par `galaxy/utils/galacticRegion.ts`
  (`regionOfSystem` : coin de la case de génération lu dans `SystemAddress`, puis grille `galaxy/data/regionMap.json` de
  klightspeed, MIT) ; identique à `CodexEntry.Region` sur les 116 systèmes du codex du journal réel (la position exacte se
  trompait sur 1). Avant : règles régionales en probabilité neutre.
  Boussole de prélèvement (20/12/2026, V2, modelée sur Elite Nexus) : `exobiology/journal/sampling.journal.ts`
  (ScanOrganic + position de `Status.json` : `Latitude`, `Longitude`, `Heading`, `BodyName`, `PlanetRadius`),
  `store/sampling.store.ts` (série en cours, position), règles `utils/sampling.ts` (haversine, points tournés selon le
  cap, testées). Un Log ouvre la série, l'analyse la ferme ; comme dans le jeu (vérifié sur les journaux réels le 20/12/2026), une seule série entamée existe : tout nouveau Log (autre espèce, ou même espèce sur un autre astre) jette les espèces entamées du système (`dropUnfinishedOrganics`, `system/utils/currentSystem.ts`, les analysées restent), `Died` vide la série et les espèces entamées ; quitter l'orbite ne jette rien (le jeu garde la série). Boussole affichée seulement près de l'astre de la série (`compassSeries`, `navigation.nearbyBody`), page et overlay ; un prélèvement relu (`live` faux) compte sans position.
  `components/SamplingCompass.vue` (page et overlay) : commandant au centre, devant en haut, nord qui fait le tour du cadran (rotation par le plus court chemin, `nearestTurn`), cercles de
  colonie rouges dedans / verts dehors, « encore N m » ou « Assez loin ». Mesuré le 20/12/2026 : le jeu ne réécrit la
  position que toutes les 1 à 3 s à pied (rien à l'arrêt) ; `GameStateFileReader` relit donc les fichiers d'état toutes
  les 100 ms pour ne rien ajouter, et les points glissent en 1 s d'une position à l'autre (pas d'estimation).
  `components/ExobioLines.vue` : toutes les espèces visibles sans survol (état, %, valeur ×5 comprise, couleur),
  grisées sous 5 M ; liste en colonnes lues de haut en bas. En `compact` (overlay) : une ligne par genre
  (son espèce la plus rentable), autant que de signaux. Montant moyen estimé (valeur × probabilité) retiré partout le
  20/12/2026 (jugé inutile par l'utilisateur) ; le ×5 est affiché à côté de chaque espèce concernée. Overlay refait le 20/12/2026
  (largeur fixe 470 px, une ligne par astre sans retour, plus de défilement interne : l'utilisateur veut tout voir). Dépôt passé en GPL-3.0-or-later (`LICENSE` à la racine, `license` de `package.json`),
  condition de la reprise de ce code.
- Page « Tableau de bord » (ex-« Système courant », renommée le 20/12/2026 ; `system/`, route `elite_dangerous_current_system`). En haut de la colonne
  de gauche, au-dessus du commandant (28/12/2026), deux petits blocs toujours visibles : prélèvements à vendre et découvertes à vendre (montant, nombre) et overlay
  `elite-current-system` (prochain saut, carburant, astres), ouvert depuis la page. Prochain saut (20/12/2026, modelé sur Elite Nexus) :
  étoile dessinée à sa couleur (`StarGlyph.vue`, règles `system/utils/starLook.ts`), écopable ou non, carburant en barre (`FuelGauge.vue` : vert, orange sous 50 %, rouge sous 25 %),
  étapes suivantes, destination et distance en petit. Barre d'écopage (20/12/2026, modelée sur Elite Intel, demande de l'utilisateur) : `RouteScoopStrip.vue`, les 10 prochaines étoiles de `nextJump.ahead` (prop `max`, 10 par défaut ; 7 au départ, passé à 10 par l’utilisateur) en points reliés par un trait, vert = écopable, cercle rouge = non, bleu = étoile à neutrons (`starWord`), nom au survol ; à droite de « Prochain saut » dans l'overlay, après le nom dans `NextJumpBand` ; la liste des 2 étapes est gardée. Dans l'overlay, affiché en permanence dès qu'un système est
  sélectionné (20/12/2026, comme Elite Nexus ; avant : seulement pendant le saut, carte galactique ou 10 s après la sélection).
  Page refaite le 20/12/2026 (vue en capture sur un vrai journal) : en-tête du système (étoile principale, chiffres
  clés, bouton Overlay compact), prochain saut en bandeau d'une ligne sous l'en-tête
  (`NextJumpBand.vue`, absent sans saut prévu), astres en pleine largeur (traces de pas `mdi-shoe-print` en pastille en tête des pastilles si atterrissable, fond violet `#bf5af2` d'Elite Nexus si personne n'y a débarqué, grise sinon ; colonne SRV retirée le 20/12/2026 ; valeur de l'astre en colonne, `system/utils/bodyValue.ts` testé : après DSS pour une planète, bonus compris, scan pour une étoile, pastille « DSS » si personne ne l'a cartographiée (ex-« 1er DSS », raccourcie le 20/12/2026), page et overlay ; le ×5 n'est plus une pastille de l'astre mais un petit « ×5 » doré à côté de chaque espèce qui le touche (`ExobioLine.bonus` : prédite, ou prélevée hors codex), page et overlay (décision de l'utilisateur, 20/12/2026) ;
  espèces sous chaque astre biologique). Filtre des astres (20/12/2026, décision de l'utilisateur : sur la page, pas dans les
  Paramètres) : cases Biologie / Géologie / Terraformables / Mondes notables (un astre passe s'il en coche une ; rien
  coché = tout) et pop-up « Plantes » (`SpeciesFilterModal.vue`, par genre ou par prix, valeur et ×5) ; une espèce
  décochée sort des listes et des totaux, une espèce scannée reste. Case « Afficher les éléments masqués » (20/12/2026, page seulement, décochée par défaut, non mémorisée) : aperçu de tout ce que les filtres cachent sans les modifier, astres estompés (`filtered-out`) et espèces décochées estompées avec un œil barré (`ExobioLines` `hiddenSpecies`, la page passe `allExobiology` sans exclusion) ; compteur et totaux inchangés. Espèce masquée favorite (20/12/2026, demande de l'utilisateur) : par genre, l'espèce décochée la plus probable, si elle l'est plus que les espèces affichées du genre, s'affiche grisée sous la dernière ligne de son genre (page et overlay, `BodyExobiology.maskedFavourites`, règle `maskedFavourites` de `exobiology/utils/bodyExobiology.ts`, testée) ; hors totaux ; rien pour un genre dont aucune espèce n'est cochée ; disparaît au premier scan au sol du genre. Origine : Cucumisis 11 % affiché, Araneamus décoché trouvé. Biologie **sans seuil** de probabilité (ne rater
  aucune espèce suivie) ; astre pas encore scanné gardé. Règle `system/utils/bodyFilter.ts`, store
  `bodyFilter.store.ts` (`localStorage` `elite.bodyFilter` ; tri de la pop-up : `elite.speciesSort`). L'overlay applique le même filtre (`shownBodyIds`) et
  plafonne sa hauteur aux deux tiers de l'écran, la liste des astres défilant au-delà, et lui garde au moins trois lignes (57 px, 20/12/2026, demande de l'utilisateur) même sous la boussole et le prochain saut ; en bas, une ligne toujours affichée : rond vert « En jeu » ou rouge « Hors ligne » selon le processus du jeu (`gameRunning`), puis prélèvements et découvertes non vendus, chacun masqué à zéro (US-6, props `atStake`) ; un clic sur une barre de
  défilement ne déplace plus un overlay (`OverlayView.vue`) (`SystemBodiesTable.vue` : groupés par étoile,
  lunes sous leur planète, règles `system/utils/bodyGroups.ts`, `PlanetGlyph.vue`).
  L'overlay garde la liste compacte `SystemBodiesView`. Aperçu sans Electron : une page HTML temporaire qui rejoue un
  journal dans les stores, capturée par `google-chrome --headless --screenshot`, supprimée ensuite. Les composants d'affichage
  (`NextJumpView`, `SystemBodiesView`) ne lisent que leurs props : la page et l'overlay les partagent. Libellés
  français des classes de planètes et d'étoiles : `system/bodyLabels.ts` (planètes lues dans `gameTexts/`). Première découverte (20/12/2026, règle d'Elite Nexus) :
  étoile jaune devant le nom du système (page et overlay) dès qu'un astre scanné a `WasDiscovered: false`
  (`isFirstDiscovery`, `system/utils/currentSystem.ts`) ; même règle pour l'étoile de chaque astre. Bonhomme bleu (`mdi-account`) sur l'astre
  dont le commandant est proche (`navigation.nearbyBody`, de `ApproachBody` à `LeaveBody`), page et overlay. Étoile unique
  nommée comme le système (« Eafots CW-E d11-8 », sans lettre) : groupe « Étoile principale » (`starKey`, `bodyGroups.ts`).
  Étoile d'arrivée du système courant (25/12/2026) : classe et écopable ou non après le nom (`ArrivalStar.vue`, overlay et page), même quand le
  filtre masque les étoiles ; classe donnée par `StartJump`, sinon l'étoile scannée à 0 Ls (`arrivalStarClass`).
- Démarré par `useEliteBackgroundSession` (`App.vue`) pour un compte qui a le module. Dossier réglable dans
  l'onglet « Paramètres » du module (`EliteDangerous/settings/`, route `elite_dangerous_settings`), plus dans la page
  Paramètres générale (20/12/2026).
- Tests : `tests/electron/` (hors de `electron/`, qui est embarqué dans l'application) et les `*.spec.ts` du module.

**Écran de démarrage (27/12/2026)** : `src/components/ui/StartupScreen.vue`, monté dans `App.vue`, fenêtre principale de l'application seulement
(`useEnv().isMainWindow`). Logo et spinner, pendant la vérification de la session au lancement ou au rafraîchissement, puis 2 s fixes après
chaque connexion (demande de l'utilisateur). Il n'attend aucun traitement ; il pourra plus tard couvrir une liste de tâches de démarrage.

### IPC Pattern

All IPC goes through the preload context bridge. The renderer calls `window.electron.<method>()`, which maps to `ipcRenderer.invoke()` or `ipcRenderer.on()`. Handlers in `electron/ipc/*.ipc.cjs` register with `ipcMain.handle()`.

Key channels:
- `sniffer:*` — start/stop packet capture, detect game clients, stream captured data back via `sniffer:data`
- `proxy:*` — start/stop MITM proxy, update active modules, stream results via `proxy:hdv-prices`, `proxy:bank-items`, `proxy:scan-progress`
- `switcher:*` — open switcher window, hotkey binding
- `autofocus:*` — monitor and redirect window focus between game accounts
- `capture:*` — capture tshark Dofus 3 : état, sniffer de prix (`capture:price-list`, `capture:item-offers`)
- `update-available` / `apply-update` — electron-updater flow
- `overlay:*` — ouvrir, mettre à jour, fermer un overlay ; `overlay:event` / `overlay:closed` reviennent à la fenêtre principale

## Serveur MCP et outils pour assistant IA (25/12/2026)

Trajet d'un appel : `api/docs/ARCHITECTURE.md` (« Serveur MCP »).

- `electron/mcp/McpServer.cjs` : HTTP sur `127.0.0.1:47815`, sans rien connaître des outils. `McpPrefs.cjs` : réglages et
  jeton dans `mcp-prefs.json` (dossier `userData`, lisible par le seul utilisateur).
- `src/modules/Core/AiTools/` : `useAiToolServer` (monté dans `App.vue`, avec la liste des modules) répond aux demandes
  d'Electron ; `AiToolDispatcher` lance l'outil si le module est ouvert à l'utilisateur.
- `src/modules/<Module>/aiTools/` : outils du module, un fichier par sujet. Elite : `eliteAiTools.ts` ; Dofus : `dofusAiTools.ts` ;
  Todolist : `todolistAiTools.ts` ; Health : `healthAiTools.ts`.
- Dofus : `dofusTool` (`dofusGame.ts`) entoure chaque outil. Il charge le jeu et le serveur choisis en haut de Tools (pas le
  jeu qui tourne) et les rappelle dans la réponse ou l'erreur. Un outil ne change jamais de jeu ni de serveur.
- Dofus, coûts et ressources d'un atelier : `summarizeWorkshop` (`workshop/utils/workshopSummary.ts`), commun à la page et aux
  outils ; `useWorkshopSummary` lui passe l'atelier ouvert.
- La recherche de corps ou de systèmes par un assistant utilise le store de la page Recherche : ses critères et résultats s'y voient.
- Réglages : Paramètres, « Assistants IA » (`Settings/sections/AiAssistantsSection.vue`), dans l'application seulement.

Règles d'un outil :

- Il répond à une vraie question du joueur ; il ne recopie pas une route de l'API.
- Aucun calcul métier : mêmes stores, `fetch` et utilitaires que les pages. Un calcul manquant va dans l'API ou un utilitaire partagé.
- Lire ne change pas la page ouverte (appels `fetch` directs) ; écrire passe par le store, pour que la page reste à jour.
- Réponse courte, limite par défaut, noms lisibles plutôt que codes.
- Une erreur dit quoi corriger et cite les choix (`findByName`).
- `readOnly: false` dès qu'il modifie quelque chose. Pas de suppression d'itinéraire, de projet ni d'atelier.
  Exception : les listes et tâches de Todolist (26/12/2026), sur leur nom complet ou leur id seulement.
- Afficher une page : un seul outil commun, `tools_show_page` (`Core/AiTools/showPageTool.ts`). Le module déclare ses pages dans
  `pages` (`elitePages.ts`, `dofusPages.ts`) ; la page lit l'élément à ouvrir dans l'adresse, puis la vide. Un élément peut avoir sa
  propre page (`route` et `params`), et `check` refuse d'ouvrir une page sans rien à montrer (banque hors Retro).
- Une page où quitter ferait perdre une saisie le signale avec `useUnsavedWork` ; les fenêtres (`aria-modal="true"`) sont détectées.
- Nom préfixé par le module (`elite_`, `dofus_`, `todolist_`). Un module n'utilise pas les outils d'un autre.

## Capture Dofus 3 (tshark) — autofocus, sniffer HDV et détection des fenêtres

Écoute **passive** du serveur de jeu Dofus 3 (port 5555) : un seul `tshark`, partagé par l'autofocus
et le sniffer de prix, allumé dès que l'un des deux est activé et arrêté quand plus aucun ne l'est.
Rien n'est intercepté — c'est l'opposé du MITM, qui ne concerne que **Dofus Retro**.

- **Activation :** bouton « Capture Dofus 3 » du header Dofus (`modules/Dofus/capture/components/CaptureConfigButton.vue`),
  trois toggles mémorisés (autofocus, sniffer HDV, détection des fenêtres) (`localStorage` `dofus.capture`, repris de l'ancien `switcher:hotkeys.autofocus`).
  La capture tourne **en tâche de fond**, indépendamment de la fenêtre switcher et de la page HDV :
  `useDofusBackgroundSession` (appelé dans `App.vue`) la démarre à la connexion d'un compte qui a le
  module Dofus, la coupe et ferme la fenêtre switcher à la déconnexion.
- **Electron :** `electron/capture/`
    - `Dofus3CaptureService.cjs` — le process tshark, ses abonnés, l'état envoyé au front (`capture:status`).
    - `AnkamaMessages.cjs` — noms obfusqués des messages (`MESSAGES`) et décodage protobuf.
    - `StreamReassembler.cjs` — recolle le flux TCP serveur → client de chaque connexion et livre les messages complets (le message des prix fait ~70 Ko). Les messages sans valeur (pas de champ `12` après le nom) sont ignorés : c'est normal.
    - `Dofus3PriceSniffer.cjs` — abonné `prices`, émet `capture:price-list` / `capture:item-offers`.
    - `CharacterNameDetector.cjs` — abonné `names` : à chaque connexion de personnage, lit son nom (`ksb`), retrouve le process Dofus par le port local de la connexion (`ss -tpnH sport = :<port>`) et le transmet au `SwitcherService`.
    - **Piège** : lire `tcp.payload`, jamais `data`. Quand une heuristique de tshark croit reconnaître un autre protocole dans un segment, `data` reste vide : il manquait ainsi ~6 Ko au milieu du message des prix, perdu à chaque connexion (vu le 13/11/2026).
    - `electron/sniffer/AutofocusService.cjs` — abonné `autofocus`, lit des messages complets (StreamReassembler) : lus paquet par paquet, un message coupé entre deux segments donnait des noms tronqués (« Gamama »).
- **Messages** (`type.ankama.com/<nom>`, relevés le 13/11/2026) :
    - `jxh` : mapping ID réseau → nom du personnage (avant : `jbl`). Vu à la connexion, **plus envoyé au changement de map** (constaté le 14/11/2026).
    - `jnj` / `jns` : acteurs de la map au changement de map / acteur qui apparaît. Chaque entrée : `#1` ID, nom plus profond. L'autofocus y apprend **uniquement tes personnages** : nom d'une fenêtre Dofus ouverte (`xdotool search --class Dofus.x64 getwindowname %@`, relu toutes les 5 s) ou ID déjà connu — jamais les autres joueurs de la map.
    - `jvu` : ordre d'initiative (avant : `iyw`) — ne sert plus qu'à réordonner les fenêtres du switcher.
    - `jvj` : **début de tour** d'un combattant → focus xdotool de la fenêtre de ce personnage après 150 ms. Monstres et invocations ont un ID négatif (sans `e082`) : focus inchangé, la fenêtre de l'invocateur reste devant pendant que ses invocations jouent. Avec plusieurs comptes, chaque message arrive une fois par connexion : un même début de tour reçu dans les 3 s est ignoré.
    - `jug` : fin de tour (avant : `jac`). N'est plus utilisé par l'autofocus depuis le 14/11/2026 : réagir à la fin de tour obligeait à connaître l'ordre (`jvu`), qui n'arrive qu'au début du combat ou à l'apparition d'une invocation, et faisait passer au personnage suivant pendant les tours d'invocation.
    - `isr` : prix moyens de tous les objets de l'HDV (~7 600), **reçu une fois à la connexion d'un personnage**. Reconnu par sa **forme** (milliers d'entrées `{id, prix}`) et non par son nom : il survit à un renommage, un avertissement est logué.
    - `jzs` : prix des lots x1/x10/x100/x1000 d'un objet, reçu **au clic** dans l'HDV (pas au cochage d'une catégorie). Chaque clic produit aussi un second `jzs` de 5 octets, `{#2 type, #3 id}` de l'objet consulté juste avant, sans prix : c'est lui qui déclenche l'avertissement « illisible » à chaque clic, sans conséquence (décodé le 17/11/2026). Aucun message du clic ne porte de prix moyen ni de médiane.
    - `ksb` : personnage de la connexion (sert aussi à compléter le mapping de l'autofocus, en plus de `jxh`) (ID réseau, date, nom), reçu **une fois à la connexion du personnage**, et seulement lui (contrairement à `jxh` qui liste tous les joueurs de la map). Le nom est dans un champ texte dont le numéro n'est pas figé (champ 6 en 3.7.13) : l'extraction cherche n'importe quel champ texte de la longueur du nom.
    - Ankama renomme ces messages à chaque mise à jour du client, et les numéros de champs peuvent bouger avec. Pour les retrouver : capturer le port 5555 pendant une connexion, un changement de map, un combat ou un clic HDV, puis chercher les ID `e082…`, les noms de personnages ou des prix connus encodés en varint.
- **Envoi des prix :** `hdvSniffer.store.ts`, en tâche de fond, par paquets de 500 (`metadata/batch` puis `PUT prices/batch?source=capture`, ~1 s pour 7 600 prix mesuré en local). `source=capture` : l'API les enregistre au nom du compte de capture et non de l'utilisateur, pour ne jamais écraser un prix saisi à la main (les écrans de saisie appellent `useMutationItemPrices` sans option). Le jeu renvoie la liste des prix moyens **toutes les heures** sans reconnexion (02:29, 03:30, 04:30 le 14/11/2026). Rangés sous le **jeu et le serveur du sélecteur du header** (intercepteur Dofus de `clientCoreDofus`). Seule garde : un prix Dofus 3 n'est jamais envoyé si le sélecteur est sur Retro, ni l'inverse. Une liste identique reçue à moins de 60 s (plusieurs comptes) est ignorée. Prix unitaire d'un objet cliqué : le prix moyen reçu à la connexion s'il est connu, sinon `calculateAverageUnitPrice` sur les lots x1/x10/x100/x1000.
- **Détection des fenêtres (switcher) :** toggle activé, `SwitcherService` scanne les fenêtres `Dofus.x64` toutes les 2 s (sans la lecture mémoire du résolveur, refusée par `ptrace_scope=1`) et pousse la liste à la fenêtre switcher (`switcher:windows-updated`) : nouvelles fenêtres ajoutées à la fin, fermées retirées, ordre conservé. Un personnage détecté renomme sa fenêtre (titre X11 compris, l'autofocus en dépend), même renommée à la main avant. Le bouton refresh d'une ligne retire la fenêtre si elle est fermée, sinon lui redonne le dernier nom détecté (ou son titre actuel). Le refresh du haut reste pour le mode manuel et conserve l'ordre.
- **Ordre de combat et épinglage (switcher) :** à chaque combat, l'autofocus transmet l'ordre de passage (`jvu`) à `SwitcherService.applyFightOrder` : fenêtres épinglées en tête, puis celles du combat dans l'ordre de passage, puis les autres. Désactivable dans les paramètres du switcher (« Ordre de combat », activé par défaut). L'épinglage (icône 📌) est rattaché au **nom du personnage**, suit un renommage, et s'impose aussi au glisser-déposer. Ces deux préférences vivent côté process principal dans `userData/switcher-prefs.json` (`SwitcherPrefs.cjs`), pas en `localStorage` : la fenêtre principale (`app://`) et la fenêtre switcher (`file://`) n'ont pas la même origine en production.
- **Page HDV sniffer :** simple journal des prix reçus (Retro et Dofus 3). Une ligne par objet, une ligne par liste de prix moyens dont le détail s'affiche par pages de 50.
- **Persistance du mapping autofocus :** IndexedDB store `autofocus_mapping`, alimenté depuis la fenêtre principale ; gestion dans `Settings > Modules > Dofus`.
- **Détection de connexion (proxy MITM) :** `ss -tpn` sans `-4` — Dofus se connecte via des sockets IPv6 en IPv4 encapsulé (`::ffff:`).
- **Dépendances système :** `tshark` (avec accès non-root aux interfaces : groupe `wireshark`), `xdotool`.

### API Clients

Clients exported from `src/services/axiosInstance.ts`: `clientCore`, `clientCoreDofus` (API Core), `clientV1`, `clientV2`, `clientV3` (API Java, no longer called by any screen) and `clientInit` (no interceptor). `clientCoreDofus` adds the `X-Game-Version-Id` and `X-Game-Serve-Id` headers. All clients except `clientInit` share the same 401-refresh-retry interceptor logic.

### Panneau latéral au doigt (28/12/2026)

- Un seul geste pour tous les panneaux : `src/composables/useDrawerSwipe.ts` (`side` : `left` ou `right`). Branché sur le menu principal (`BurgerMenu.vue`, glisser à droite) et sur les panneaux To-do (`TodoSidePanel.vue`, glisser à gauche) : ceux des modules et « Mes listes ». Panneau ouvert, seul son geste de fermeture répond. Aucun écouteur `touch` propre à un panneau.
- Le panneau suit le doigt ; au lâcher il finit sa course après un tiers du chemin ou sur un geste rapide, sinon il revient.
- Geste ignoré : 20 px de chaque bord (geste « retour » du téléphone), départ vertical, appui long, élément qui défile de côté, champ, `canvas`, `touch-action: none`, `.drag-handle`, et ouverture quand une fenêtre (`role="dialog"` ou `position: fixed`) couvre la page.
- Un nouvel élément qui se manipule au doigt porte `touch-action: none`, il est alors ignoré sans rien ajouter au composable.
- Sur téléphone, le menu prend 85 % de la largeur : toucher à côté le ferme.

### Messages d'erreur (28/12/2026)

Toute erreur de l'API C# porte `code` et `message` ; `axiosInstance` la rejette en `ApiException`, même pour un fichier demandé en blob.

- Un écran affiche **toujours** `errorMessage(error, 'texte de repli')` (`src/services/errorMessage.ts`) : message de l'API, sinon le repli.
  Jamais `error.message` ni `error.response.data.message` directement (texte anglais d'axios, ou vide).
- Message écrit par Tools et destiné à l'utilisateur : lever une `DisplayableError` (`src/services/DisplayableError.ts`), pas une `Error`.
- Chargement d'une page : un texte fixe suffit.
- Outils IA : l'erreur est levée telle quelle, son message part à l'assistant.

### `clientCore` — l'API Core

Deux APIs coexistent, et la frontière est **la capacité, pas la technologie** :

| Client | Sert | Contenu |
|---|---|---|
| `clientCore` | API Core | identité, profil, administration, notifications (liste/lu/suppression), realtime (SignalR, `/hub`), et les modules métier : Elite Dangerous, Riot, Temtem, Traduction, Todolist, Health, Palworld, Dofus (`clientCoreDofus`, migré le 11/12/2026) |
| `clientV3` (et v1/v2) | API Java | plus aucun écran ne l'appelle (l'API Java ne sert plus que l'ancienne route Health) |

`auth.fetch.ts` et les trois `fetch` du module Admin (`adminUsers`, `adminModules`,
`adminStats`) passent par `clientCore`. Aucune vue, aucun store n'a bougé : ils ne connaissent
que les fonctions de ces fichiers.

**Le front ignore ce qui sert le Core.** En QA et en production, les deux APIs sont derrière la
même origine et le reverse proxy route par chemin (`/api/v3` → Java, `/api/core` → Core, qui
reçoit les requêtes débarrassées du préfixe). Le langage, la version ou la machine derrière
`/api/core` peuvent changer sans qu'une ligne du front bouge — c'est pour ça que le client est
nommé d'après une capacité (`Core`) et jamais d'après une implémentation.

En développement, le Core est un process séparé sur son propre port et **sans le préfixe
`/api/core`** (il n'a pas de `UsePathBase`). D'où `VITE_TOOLS_CORE_BASE_URL` :

```bash
# .env local
VITE_TOOLS_CORE_BASE_URL=http://localhost:5090
```

Variable absente → repli automatique sur `${VITE_TOOLS_API_BASE_URL}/api/core`, le cas de QA et
de production. Les workflows CI n'ont donc rien à passer.

Le realtime (notifications, et à terme tout autre événement temps réel) est passé sur le Core :
point de connexion WebSocket unique `CoreHub` (SignalR) sur `${VITE_TOOLS_CORE_BASE_URL}/hub`.
Le token voyage en query string (`access_token`) car un navigateur ne peut pas poser de header
custom sur la poignée de main WebSocket. Plus rien ne dépend du STOMP/WebSocket Java.

Donnée utile à une page ouverte seulement : `coreHubConnection.followTopic(sujet)` à l'ouverture,
`unfollowTopic(sujet)` à la fermeture, en plus de `on` / `off` pour l'event. La connexion reste ouverte et
les sujets suivis sont redemandés après une reconnexion. Exemple : `EliteDangerous/eddn/store/eddn.store.ts`.

### `refreshSession()` — renouvellement de session

Toute reprise de session passe par cette fonction : le démarrage de l'app (`router.beforeEach`)
comme le 401 rattrapé par l'intercepteur. Elle fait **deux** choses, dans cet ordre :

1. `POST /auth/refresh` → `auth.setToken(...)`
2. `GET /users/me` → `auth.setUser(...)`

Le second appel est le point important. Les droits affichés (`isAdmin`, `hasModuleAccess`)
viennent tous de `/me`, jamais du JWT — que le front ne décode nulle part. Sans ce rappel, ils
restaient figés depuis le chargement de la page pendant que le token, lui, était réémis toutes
les 10 minutes avec des rôles relus en base : un droit accordé restait invisible jusqu'au F5, et
un droit retiré laissait une interface permissive que l'API refusait ensuite.

**Un seul refresh à la fois.** La promesse en cours est mémorisée dans `refreshPromise` : les
appels concurrents s'y raccrochent au lieu d'en déclencher un second. Cinq requêtes qui prennent
un 401 en même temps (retour d'onglet, page qui charge plusieurs ressources) ne produisent donc
qu'un `POST /auth/refresh` et un `GET /user/me`. Le verrou est relâché par
`promise.then(release, release)` — les deux handlers, pour qu'un refresh en échec le libère
aussi et que le rejet ne remonte pas en `unhandledRejection`.

Deux règles à ne pas casser en modifiant cette fonction :

- **Elle utilise `clientInit`**, le client sans intercepteur. Passer par `clientV3` ferait qu'un
  401 sur le refresh ou sur `/me` redéclencherait un refresh, en boucle — le garde-fou `_retry`
  ne protège pas, chaque tour étant une requête neuve.
- **Un `/me` en échec ne déconnecte pas.** Le token vient d'être renouvelé, la session est
  valide ; on conserve le profil connu. Seul le démarrage traite l'absence de profil comme une
  session inexploitable et repart déconnecté.

Les URLs `/auth/refresh` et `/users/me` sont deux constantes en tête de fichier. Elles sont
servies par `clientInit`, qui vise l'API Core au même titre que `clientCore`.

### Compte désactivé en cours de session

`auth.store.armRealtimeSync()` écoute `Core.UserActiveChanged` (charge `{ active: boolean }`),
poussé par l'API quand un administrateur ouvre ou ferme un compte. Sur `active: false`, le store
émet `auth:deactivated` et `App.vue` fait le reste : `POST /auth/logout`, purge du store, toast
et retour sur `/login`. Sur `active: true`, un simple `refreshUser()`.

Le déroulé est celui de `auth:expired`, seul le message change — « votre session a expiré »
enverrait la personne se reconnecter pour rien. La déconnexion vit dans `App.vue` parce qu'elle
demande le routeur, que le store n'a pas.

**Le bus `window` est assumé, ne pas le « corriger ».** Un état de store observé par `watch`
serait plus idiomatique en Pinia — typé, testable sans DOM — et l'import direct du routeur dans
le store est de toute façon exclu (`router.ts` importe déjà `useAuthStore`, ce serait un cycle).
Migration proposée le 07/09/2026 et écartée : `auth:expired` préexistait, et une seconde
convention pour le même besoin coûterait plus cher que la première appliquée partout. Les trois
events du front — `auth:expired`, `auth:deactivated`, `access:forbidden` — suivent donc le même
schéma, et tout nouveau besoin de ce type aussi.

**Ce n'est pas un contrôle de sécurité.** Le claim `isActive` est figé à l'émission de l'access
token : un client qui ignore l'event garde son jeton jusqu'à expiration (10 min) et n'est bloqué
qu'au premier `/auth/refresh`. L'event ne fait qu'écourter l'attente.

### Accès aux modules — deux barrières

Une route de module déclare `meta: { requireModule: '<code>' }`, avec le code de
`tools_core.module.code`. La meta se pose sur la route **parente** : vue-router fusionne les meta
de tous les records d'une navigation, une déclaration couvre donc tous les enfants. Tous les
modules la portent (`dofus`, `riot`, `elite_dangerous`, `palworld`, `temtem`, `translation`, `todolist`, `bourse`, `health`).

- **Le routeur prévient.** `router.beforeEach` appelle `isModuleAllowed(to)`
  (`src/router/moduleAccess.ts`), qui délègue à `auth.hasModuleAccess(code, READ_ONLY)` : refus →
  toast + retour sur `/`. Sans ça, la page s'ouvrait et ses requêtes partaient pour rien, l'écran
  affichant ses 403 une par une sans jamais dire que le module était fermé.
- **Un `watch` sur `authStore.user` rejoue le contrôle** quand les droits changent en cours de
  session (`App.vue`). Sans lui, une page déjà chargée qui n'appelle plus rien — l'Atelier Dofus —
  restait ouverte après une révocation : `beforeEach` ne tourne qu'à une navigation, et
  l'intercepteur ne voit que ce qui part sur le réseau. Ses onglets se grisaient bien, puisqu'ils
  observent les droits, mais la route n'était jamais re-testée. Observer `user` couvre du même
  coup l'accès révoqué, le module désactivé globalement et le rôle abaissé.
- **L'intercepteur alimente ce `watch`.** Sur un 403, `attachInterceptors` émet
  `access:forbidden` et `App.vue` se contente de relire le profil — la redirection appartient au
  `watch`, décider aux deux endroits produirait deux toasts. L'event passe par `window` pour
  éviter d'importer le routeur dans `axiosInstance` (cycle : `router.ts` importe déjà
  `refreshSession`). Il reste utile malgré le temps réel : le hub peut être déconnecté.

**L'intercepteur ne redirige jamais de lui-même** : un 403 sur une action — un bouton, un envoi
de formulaire — éjecterait la personne de sa page et lui ferait perdre sa saisie, pour un refus
qui ne concernait que ce bouton. Il n'y a redirection que si le profil relu montre que le module
lui-même a disparu.

Le seuil du routeur est `READ_ONLY`, soit « ce module m'est ouvert ». Une action plus exigeante à
l'intérieur reste l'affaire de l'API : le routeur ouvre la page, il ne prétend pas connaître le
droit de chaque bouton. Et comme `hasModuleAccess` ignore le rôle global — même règle que
`UseCaseAuthorizer` —, **un administrateur du site absent d'un module en est redirigé comme tout
le monde**.

## Sous-menu des modules et paramètres par module (20/12/2026, décision de l'utilisateur)

- **En-tête commun à tous les modules** (décision de l'utilisateur, 26/12/2026), même sans onglet (Traduction, To-do) :
  - `src/components/ui/ModuleTabs.vue` : le design, à un seul endroit. Props `tabs: ModuleTab[]` (`moduleTabs.types.ts` :
    `key`, `label`, `icon` mdi et `disabled` facultatives) et `active`, événement `select(key)`. De gauche à droite :
    slot `start` (choix propre au module : jeu et serveur Dofus, joueur Palworld, compte Valorant), onglets, slot `end`
    (boutons du module), bouton To-do. Écran étroit : `start` passe sur sa propre ligne.
  - **Place insuffisante (31/12/2026)** : les derniers onglets passent dans un menu « Plus » (`ModuleTabsMenu.vue`), à toutes
    les largeurs ; le bouton prend le nom de l'onglet ouvert s'il est dans le menu. Rien à régler en ajoutant un onglet ou un
    bouton : les largeurs sont mesurées (`moduleTabs.layout.ts`).
  - `src/components/ui/ModuleNav.vue` : un onglet par route enfant (`meta.label`, `meta.icon`), dans l'ordre des routes ;
    prop `disabled-tabs`, événement `reselect` (clic sur l'onglet déjà ouvert), mêmes slots. Un module à plusieurs pages
    l'utilise directement (Temtem) ou dans son `<Module>Nav.vue` s'il a ses propres boutons.
  - Onglets d'Elite, dans l'ordre : Tableau de bord (par défaut), Fleet carrier, Carte galactique, Recherche, Itinéraires
    planifiés, Ingénierie, Statistiques, Paramètres.
- **Les paramètres d'un module vivent dans son propre onglet « Paramètres », toujours le dernier à droite**, plus dans
  la page Paramètres générale. Fait pour Elite. Les autres modules (Dofus : mapping autofocus) restent
  à migrer au fil de l'eau.
- **Contenu de cet onglet : `<ModuleSettings module-code="…">`** (`src/modules/Settings/moduleSettings/`, 30/12/2026). Les
  paramètres déclarés dans l'API s'affichent seuls, groupés par section, dans le bloc de leur rôle : tout le monde, modérateurs
  (bordure orange), administrateurs (rouge). Un bloc vide ou hors de portée n'apparaît pas. Réglage local ou bouton propre à la
  page : slot `everyone`, `moderator` ou `admin`. Règles de l'API : `api/docs/SETTINGS.md`.
- **Cadre commun `src/components/ui/ModuleLayout.vue`** (26/12/2026, décision de l'utilisateur) : en-tête sur toute la
  largeur (slot `header`), puis la page avec les mêmes marges partout (1rem 1.5rem). Une page ne pose donc ni marge
  extérieure ni largeur maximale. Slot par défaut pour un module à page unique (Bourse) ; sinon il affiche les routes
  enfants, dont la largeur vient de `meta.pageWidth` sur la route enfant directe du module :
  - absente : centrée, 1300 px ;
  - `wide` : tout l'écran, mêmes marges (Almanax, Catalogue et Banque Dofus, Catalogue, Marchands et Élevage Palworld,
    skins Valorant, Tableau de bord et Recherche Elite) ;
  - `full` : ni marge ni défilement commun, la page gère ses volets (Atelier et Logs Dofus, simulateur Temtem, Itinéraires
    planifiés Elite).
  `meta.pageFit: true` : la page tient dans la hauteur de l'écran, avec les marges communes (Traduction, Marchands,
  Élevage). Pour une page unique, ces deux réglages se posent sur la route du module. Écran étroit : marges de 1rem.
- **Cadre de l'application** (`src/router/Page.vue`, 27/12/2026) : accroché aux bords de l'écran (`absolute`, `inset: 0`), pas de
  `100dvh` : après un rafraîchissement, la PWA du téléphone peut l'annoncer trop grand, et le footer passait sous l'écran.
  Pas `fixed` non plus : il créerait une couche qui change l'ordre des fenêtres.

## Key Configuration

- `vite.config.ts` — Vue plugin, PWA (workbox), `@/` path alias
- `tsconfig.json` — ESNext, strict mode, `@/*` alias maps to `src/*`
- `.env` — `VITE_TOOLS_API_BASE_URL`, `VITE_TOOLS_CORE_BASE_URL` (aucune clé : la connexion Google passe entièrement par l'API)
- `package.json` `build` key — electron-builder config (Linux AppImage, Windows NSIS)
- `.releaserc.json` — semantic-release for CI versioning

## Module Admin (`src/modules/Admin/`)

Panel réservé aux utilisateurs avec le rôle ADMIN, TECH ou OWNER.

### Accès et sécurité

- Bouton "Admin" dans le header principal (`src/components/Header/Header.vue`), visible uniquement si `auth.isAdmin`. Stylisé comme les boutons de thème (hauteur 2.25rem, border, sans icône).
- Route guard dans `src/router/router.ts` : `if (to.meta.requireAdmin && !auth.isAdmin) return '/'`
- `isAdmin` getter dans `src/modules/Auth/auth.store.ts` : vérifie que le rôle global actif de l'utilisateur est `ADMIN`, `TECH` ou `OWNER`. Un utilisateur n'a **qu'un** rôle global (`user.role`, nullable) — plus de tableau.

### Structure

```
src/modules/Admin/
├── admin.routes.ts              # /admin → redirect dashboard, children: dashboard + users + modules
├── Admin.vue                    # Layout avec AdminNav
├── shared/components/
│   └── AdminNav.vue             # Génère les onglets depuis route.matched (ancien en-tête, hors modules)
├── dashboard/
│   ├── fetch/adminStats.fetch.ts   # GET /api/v3/admin/stats
│   ├── types/adminStats.types.ts
│   └── views/AdminDashboard.vue    # KPIs (totalUsers, activeUsers, newUsersThisWeek) + modules
├── users/
│   ├── fetch/adminUsers.fetch.ts   # GET /users, GET /roles, PUT /users/:id/role
│   ├── types/adminUsers.types.ts   # AdminUser, AdminRole, AdminUserColumn, AdminSortDir, AdminPageSize
│   ├── store/adminUsers.store.ts   # Tri/filtre/pagination côté client
│   ├── views/AdminUsers.vue
│   └── components/
│       ├── AdminUsersHeader.vue    # En-têtes colonnes triables
│       ├── AdminUsersRow.vue       # Ligne utilisateur avec popup édition de rôle inline
│       └── AdminUsersToolbar.vue   # Recherche, sélecteur colonnes, pagination
└── modules/
    ├── fetch/adminModules.fetch.ts  # GET/POST /modules, PUT /modules/:id, GET /modules/:id/users,
    │                                # POST /modules/:id/users/:userId, PUT /modules/:id/users/:userId/role,
    │                                # DELETE /modules/:id/users/:userId
    ├── types/adminModules.types.ts  # AdminModule, ModuleUser, CreateModulePayload, UpdateModulePayload
    ├── store/adminModules.store.ts  # modules, roles, allUsers, moduleUsers, memberIds, availableUsers
    ├── views/AdminModules.vue       # Split view sidebar + DnD panneau détail
    └── components/
        ├── ModuleCreateModal.vue    # Formulaire création module (émet created)
        ├── ModuleEditModal.vue      # Formulaire édition module (prop module, émet updated)
        └── ModuleRolePickerModal.vue # Sélection de rôle après drop (props user+roles, émet confirm)
```

### Page Clés d'API (`apiKeys/`, 11/11/2026)

Onglet « Clés d'API » juste après Modules, route `admin-api-keys`, client `clientCore`
(`/admin/api-keys`). Spec, stories et décisions : `api/Modules/Core/ApiKeys/README.md`.

- **Tableau** : même mécanique que la page VPN (toolbar, header, row, colonnes masquables,
  `gridTemplateColumns`). Un seul tableau pour toutes les clés : le filtre de statut de la
  toolbar (`statusFilter` : Actives par défaut, Révoquées, Toutes, chacun avec son compteur)
  choisit ce qu'il montre. Une révocation passe la ligne en `isRevoked` dans le store, sans
  recharger ni supprimer. Une clé révoquée est estompée, porte le badge « Révoquée » (date au
  survol) et n'a plus de bouton de révocation.
- **Rafraîchissement** (12/11/2026) : `src/components/ui/AutoRefreshControl.vue`, partagé avec le
  journal applicatif. Il contient un bouton de rafraîchissement et le délai de l'auto-refresh, en
  secondes (0 = désactivé), gardé en localStorage par tableau (`admin.apiKeys.autoRefreshSeconds`,
  `admin.appLogs.autoRefreshSeconds`). L'auto-refresh recharge sans skeleton (`load(true)`).
- **Création** (`ApiKeyCreateModal`) : nom, description, scopes, expiration. Le bouton « Créer »
  reste grisé tant qu'un champ manque. Les scopes se choisissent dans `ApiKeyScopeSelectorModal`,
  calqué sur `BreedingPassiveSelectorModal` (recherche, compteur, Effacer, Valider) ; ils
  s'affichent ensuite en pastilles, un clic en retire une.
- **Expiration** : `<input type="date">` borné à demain → aujourd'hui + 3 ans, avec raccourcis
  30 j / 90 j / 1 an / 3 ans. La clé vaut jusqu'à la fin du jour choisi, plafonnée à maintenant
  + 3 ans − 1 min : l'API compte les 3 ans depuis l'instant de création et refuserait sinon la
  toute dernière journée.
- **Clé créée** (`ApiKeyCreatedModal`) : la clé en clair et un bouton copier (demande explicite,
  exception assumée à la règle « pas de bouton copier » des listes). **Pas de fermeture au clic
  sur le fond** : un clic de travers perdrait la clé pour toujours.

### Tableau utilisateurs — points clés

- **Colonnes** : avatar (fixe 36px), nom, email, rôle, statut, date d'inscription. Même système de `gridTemplateColumns` dynamique que le catalogue Dofus.
- **Avatar** : affiche `<img>` si `avatarUrl` existe et se charge correctement, sinon initiales (2 premières lettres du nom). `@error` sur l'img bascule sur les initiales (URLs Google qui expirent). Clic → `openPreview(url, name, 200)` (min 200px dans la modale).
- **Rôle** : l'API retourne `roleId: number | null` (un seul rôle global par utilisateur). Le store charge `GET /roles` séparément et expose `roleOf(user)` pour résoudre l'identifiant en `AdminRole`. La hiérarchie vient de `ROLE_HIERARCHY` / `roleRank` dans `@/modules/Auth/types/auth.types` — source unique, **ne pas en recopier une locale** : les anciennes copies plaçaient TECH au-dessus d'ADMIN, à l'inverse de l'API.
- **Édition de rôle** : clic sur la colonne rôle → popup inline (même pattern que les tags workshop). `store.editingRoleUserId` gère "un seul popup ouvert à la fois". Clic sur un rôle → `PUT /users/:id/role` + mise à jour locale + fermeture.
- **`updateUserRoleLocally`** : stocke le `roleId` (number) dans `user.roleId` après un changement.

### Page Modules — points clés

- **Layout** : sidebar 240px (liste des modules avec point actif/inactif + bouton Créer) + panneau droit (header module + zone DnD).
- **Drag & drop natif HTML5** : deux colonnes "Disponibles" / "Membres". Glisser vers Membres → `ModuleRolePickerModal` pour choisir le rôle → `POST /modules/:id/users/:userId` puis `PUT /modules/:id/users/:userId/role { roleId }`. Glisser vers Disponibles → `DELETE /modules/:id/users/:userId`.
- **Rôle inline** : clic sur le badge rôle d'un membre → popup avec la liste des rôles → `PUT /modules/:id/users/:userId/role { roleId }`. Fermeture au clic extérieur et au scroll (listeners sur `document`).
- **Types** : `ModuleUser` → `{ userId: number, name, email, roleId, roleCode }`. Les utilisateurs disponibles viennent de `GET /users` typé `AdminUser[]` (plus de `SimpleUser` — type supprimé). `AdminRole` importé depuis `users/types/adminUsers.types.ts`.
- **Création module** : `POST /modules` — toujours créé inactif. Activer via `PUT /modules/:id` en envoyant **le module complet** avec `active: true`, et non le seul champ modifié : côté API Core c'est un vrai PUT, un payload partiel écraserait les champs absents et se ferait refuser sans `code` ni `name`. `ModuleEditModal.vue` envoie déjà `{ ...props.module }`, donc l'objet entier. Le code doit correspondre à l'enum `ModuleCode` côté Java.

## Module Riot (`src/modules/Riot/`)

**Depuis le 29/08/2026, tout le module passe par `clientCore`** : Riot a été migré sur l'API C#
(`api/Modules/Riot/`) et le module Java a été supprimé. Les URLs n'ont pas changé, seul le client
a bougé — les trois `fetch` et `ValorantSkinCatalog.vue` sont les seuls fichiers touchés.

### Valorant — comptes liés

Un utilisateur peut lier plusieurs comptes Valorant. Le refresh token se relève dans les cookies
du client Riot (`__Secure-refresh_token`, **HttpOnly** donc invisible pour `document.cookie` —
`ValorantAuthCard.vue` guide l'utilisateur vers DevTools → Application → Cookies), et n'est jamais
échangé depuis le navigateur : Riot bloque l'appel en CORS. `POST /riot/valorant/accounts` le fait
côté API, qui le chiffre et le persiste ; la réponse porte le compte créé et un access token
immédiatement utilisable.

Toutes les routes qui lisent des données propres à un compte prennent `?accountId=`. Un
`accountId` qui n'appartient pas à l'appelant rend 404, jamais 403 : le compte d'un autre est
introuvable, pas refusé.

### Valorant — architecture des fichiers

```
valorant/
  fetch/valorantShop.fetch.ts         # boutique, version, skin par level, armes
  fetch/valorantAccounts.fetch.ts     # comptes liés (liste, liaison, renommage, suppression)
  fetch/valorantUserSkins.fetch.ts    # skins possédés, liste de suivi, historique boutique
  composables/useValorantShop.ts      # logique métier de la boutique (état, timers, renewal)
  composables/useValorantAccounts.ts  # sélection et gestion des comptes liés
  components/ValorantAuthCard.vue     # formulaire de liaison (état de formulaire interne)
  components/ValorantBundleCard.vue   # carte pack (props: bundle, now)
  views/ValorantDailyShop.vue         # orchestrateur (branche composable + composants)
  views/ValorantSkinCatalog.vue       # catalogue complet des skins
  valorant.types.ts                   # miroir des vues de l'API
```

`ValorantAuthCard` gère tout son état de formulaire en interne et émet `submit(...)`.
`ValorantBundleCard` reçoit `bundle` + `now` (mis à jour chaque seconde par le composable) et
calcule son timer en interne.

### Valorant — le front ne parle plus jamais à Riot

Ni à `valorant-api.com`, ni au storefront. `GET /riot/valorant/store` rend une `ValorantStoreView`
déjà résolue contre le catalogue local : offres du jour, packs et marché nocturne, chaque offre
portant le skin complet et son prix. Le front n'a donc aucun parsing de la réponse Riot à faire,
et `valorant.types.ts` est un simple miroir des vues de l'API.

**Point critique — UUIDs de levels :** le storefront Riot ne désigne les skins que par l'UUID de
leur *niveau* (`EquippableSkinLevel`), jamais par celui du skin racine. C'est l'API qui fait le
pont ; `GET /riot/valorant/skins/by-level/{levelUuid}` l'expose pour les cas où le front a un
UUID de level isolé à résoudre.

`GET /riot/valorant/skins` inclut `levels[]` et `chromas[]` embarqués, ainsi que `owned`,
`watched` et leurs dates quand un `accountId` est fourni.

### Valorant — historique du shop (Store History)

Archivage **en bloc** : toute la rotation du jour part en un appel.

- **Flux de sync** : dans `useValorantShop.ts`, `addToStoreHistory(skinIds, shopDate)` est
  `awaité` avant un `fetchStoreHistory()` qui rafraîchit l'UI.
- **Calcul de date stable** : `shopDate` est calculée sur le **milieu** de la rotation
  (`expirationMs - 12h`), pour que la même journée de boutique porte la même date pendant ses 24 h
  et ne saute pas à minuit UTC. L'API applique exactement le même calcul dans sa passe de fond.
- **Popup d'historique** : `ValorantShopHistoryPopup.vue` (`@floating-ui/vue`), skins groupés par
  date (format « J mois AAAA »), grille de miniatures sans interactivité, fermeture au scroll ou
  au clic extérieur. Placée à gauche du bouton « Changer de token » dans `ValorantDailyShop.vue`.

## Module Temtem (`src/modules/Temtem/`)

Deux écrans sur trois sont livrés (30/08/2026). Spec, décisions et état d'avancement complets :
**`api/docs/TEMTEM.md`** — le lire avant de reprendre.

Client HTTP : `clientCore`. Le module naît en C#, il n'a jamais existé côté Java.

| Écran | Route | État |
|---|---|---|
| Temtemdex | `temtem_temtemdex` (`/temtem/temtemdex`) | **livré** |
| Mes équipes | `temtem_teams` (`/temtem/teams`) | **livré** |
| Simulateur de combat | `temtem_simulator` (`/temtem/simulator`) | **livré** ; état éphémère |

### Arborescence

```
src/modules/Temtem/
├── Temtem.vue              nav + router-view ; charge le catalogue à l'entrée
├── temtem.routes.ts        route racine nommée « temtem »
├── shared/
│   ├── components/         TemtemContextTrigger, TemtemContextFloating
│   ├── temtem.helpers.ts   dexNumber(), typesOf()
│   └── types/              TemtemSummary, TemtemDetail, TemtemTechnique, TemtemTrait…
├── temtemdex/              store + fetch du catalogue, vue, popup « ajouter à une équipe »
└── teams/                  store + fetch des équipes, vue, TeamCard, sélecteurs
```

**Le nom de la route racine doit valoir le code du module** (`tools_core.module.code` = `temtem`).
`BurgerNav.vue` teste `router.hasRoute(module.code)` pour décider d'afficher l'entrée de menu : un
autre nom et le module reste invisible sans qu'aucune erreur ne le signale.

### Ce qui est partagé, et pourquoi

- **`TemtemSummary`** est la vue du catalogue, reprise telle quelle par la vignette d'équipe et,
  demain, par le simulateur. Consigne explicite de l'utilisateur : **pas de DTO par page**. Si un
  écran semble réclamer sa propre forme, c'est presque toujours qu'il faut enrichir celle-ci.
- **L'infobulle vit dans `shared/components/`** parce qu'elle sert aux deux écrans. C'est la
  logique de positionnement de `PalContextTrigger.vue` (Palworld) et `ItemContextTrigger.vue`
  (Dofus) à l'identique : mêmes décalages, mêmes marges de bord, même bascule au-dessus / à gauche
  quand la place manque. Elle se remplit du seul `TemtemSummary` — donc instantanée et
  correctement mesurée. **Y mettre les techniques ou les traits demanderait un appel au survol**,
  et l'infobulle changerait de taille après coup : à traiter explicitement si le besoin revient.
- **`shared/temtem.helpers.ts`** porte `typesOf()` : `type2` est nul pour 79 Temtem, et le
  `.filter(t => t !== null)` inline ne suffit pas à convaincre TypeScript.

### Les stores

`temtemdex.store.ts` charge les 165 Temtem et les 12 types **une fois**, à l'entrée sur `/temtem`
(dans `Temtem.vue`), comme le Paldex côté Palworld. Il garde aussi un cache des fiches par slug
(`ensureDetail`) : le sélecteur de techniques en demande une par membre.

Son getter **`maxStatValue`** est l'échelle des barres de statistiques : la plus haute valeur du
catalogue entier (125), pas celle du Temtem affiché. Mesurer chaque Temtem contre lui-même
remplissait la barre de sa meilleure statistique quelle qu'elle soit — une attaque à 55
paraissait maximale.

`teams.store.ts` : **chaque écriture de l'API rend l'équipe entière**, donc le store substitue la
ligne reçue (`replace`) au lieu de rejouer la modification de son côté. Ne jamais recharger la
liste après une écriture. Seul `DELETE /temtem/teams/{id}` rend 204 sans corps.

Le réordonnancement persistant passe par `PUT /temtem/teams/{id}/members/order` avec la liste
complète des `memberIds` issue du drag-and-drop. La réponse est l'équipe entière ; les techniques
restent liées au membre et ne bougent donc pas avec son slot.

### Détails d'interface qui ont demandé plusieurs passes

- **Popup « ajouter à une équipe »** (Temtemdex) : le bouton `+` de la carte reste invisible
  jusqu'au survol, comme sur les cartes de skins Valorant. La popup montre les six places sous
  forme de cercles — image du Temtem à sa place, cercle pointillé pour une place libre —
  **indexés par slot** : un trou au milieu doit rester visible, c'est celui que le prochain ajout
  rebouchera.
- **Ajout depuis Mes équipes** : le clic sur une place vide transmet son numéro (`slot`) à l'API,
  pour y poser le Temtem sélectionné. La popup Temtemdex, elle, n'en transmet pas : elle conserve
  le comportement historique de première place libre.
- **Sélecteur de techniques** : calqué sur `BreedingPassiveSelectorModal.vue` (Palworld). **Pas de
  cases à cocher, pas de toast** : arrivé à quatre, les autres options passent en grisé et
  deviennent inertes — il n'y a rien à refuser, donc rien à signaler. Les valeurs sont
  **étiquetées `ATQ` et `END`** : deux nombres nus ne se distinguaient pas. Le bord gauche et la
  légende du haut colorent la catégorie (Physique orange, Spéciale violet, État gris).
- `damage: null` désigne une technique de statut, pas 0 dégât — afficher `—`, jamais `0`.

### Pièges rencontrés

- **`vue-tsc` ne voit pas les erreurs de template.** Un `:alt=""` (v-bind sans expression) passait
  le typecheck au vert alors que la modale ne s'affichait pas du tout. Contrôle qui les attrape :
  demander le fichier au serveur Vite et vérifier que la réponse ne contient pas `ErrorOverlay` —
  `curl -s localhost:5173/src/modules/…/Foo.vue | grep -c ErrorOverlay`.
- **`dotnet watch` ne sait pas ajouter un enregistrement DI à chaud.** Après avoir câblé un use
  case dans `TemtemModule.cs`, la route répond 500 `No service for type …UseCase` tant que le
  process n'est pas relancé (`curl -X POST localhost:4488/restart/api`).
- L'`eslint` du dépôt est cassé (config `@vue/prettier/@typescript-eslint` introuvable), sans
  rapport avec ce module.

### Ce qui reste

Le **simulateur** : choisir une équipe, désigner les deux Temtem adverses et lire les indications
de type. La matrice est chargée une fois à l'entrée du module par
`GET /temtem/types/effectiveness` ; le front applique le produit pour les doubles types au lieu
de recopier ces 144 données synchronisées en TypeScript. La sélection est volontairement
éphémère ; aucune donnée n'est encore écrite dans le localStorage.

Le **trait** d'un membre d'équipe n'est pas encore choisissable : la table
`team_member_technique` n'a pas d'équivalent pour les traits, ce sera une migration.

## Module Bourse (`src/modules/Bourse/`, 18/12/2026)

Une page, `/bourse` (route `bourse`, `requireModule: 'bourse'`), client `clientCore`. API, règles, front et
décisions : `api/Modules/Bourse/README.md`. Store vidé à la déconnexion (`resetSessionStores`, `clearAll`).
Pièges : un `input type="number"` avec `min` et `step` refuse en silence toute valeur hors du pas (mettre
`step="any"`) ; dans un tableau, le reset global met padding et interligne à zéro (à remettre dans le style scopé du composant ;
pas de `.scss` partagé : un style commun se factorise en composant, sinon il reste répété et scopé).

## Module Health (`src/modules/Health/`, 27/12/2026)

Route racine `health` (`requireModule: 'health'`), client `clientCore`. API et règles : `api/Modules/Health/README.md`.

- Trois pages : `/health/poids` (par défaut), `/health/repas`, pensées pour le téléphone, et `/health/suivi` (graphique,
  calendrier, pesées). En local storage : `health.trackingView`, `health.chartPeriod`, `health.calendarHidden`.
- **Un store par métier, seul propriétaire de ses données** : `weightLogs/store/weightLogs.store.ts` et `meals/store/meals.store.ts`.
  Dernière pesée, écarts, moyennes, suggestions et calendrier s'en déduisent (`utils/`, testés). Vidés à la déconnexion.
- `tracking/` croise les deux sans rien garder : `HealthCalendar` (repas, poids, moyenne par semaine et écart avec la précédente ;
  un clic sur un jour en montre le détail ; sur téléphone, un trait par repas). `shared/` : dates, `useEntryAction`, `EditEntryModal`.
- Un seul formulaire pour créer et modifier (`WeightLogForm`, `MealForm`), une seule fenêtre de modification par métier.
- Repas : après un enregistrement, le formulaire passe au suivant (midi, soir, lendemain midi, sans dépasser aujourd'hui).
  Suggestions : repas déjà notés, les plus fréquents puis les plus récents.
- Sans changement de date, `logDate` n'est pas envoyée : l'API date la pesée du moment de l'enregistrement.
- Les bornes de saisie (20 à 400 kg, 30 à 300 cm) n'arrêtent que les fautes de frappe ; l'API ne refuse que zéro et moins.
- Assistant IA : `health_weight_logs` et `health_meals` (lire), `health_add_weight_log` et `health_add_meals` (ajouter). Ni
  modification ni suppression.
- Piège : `.grid` et `role="group"` sont stylés par Pico (espacement, pleine largeur).

Fenêtre commune : `src/components/ui/BaseModal.vue` (croix, Échap, clic sur le fond), partagée avec la Bourse.

## Module Traduction (`src/modules/Translation/`, 11/11/2026)

Une seule page, `/translation` (route racine nommée `translation`, `requireModule: 'translation'`),
client `clientCore`. API, accès et limites : `api/Modules/Translation/README.md`.

- **`TranslatorView.vue`** : deux volets comme les traducteurs en ligne. La traduction part après
  650 ms de pause dans la frappe, ou tout de suite avec Ctrl+Entrée ; une frappe plus récente
  **annule** la requête en cours (`AbortController`). Inversion des langues (reprend la langue
  détectée si la source était en auto), compteur jusqu'à 5 000 caractères (le champ bloque à la
  limite et signale un collage coupé), copie et lecture à voix haute (`speechSynthesis`).
- **Hauteur et défilement** : la page remplit la zone de contenu de `Page.vue` (`height: 100%`,
  chaîne `flex: 1` / `min-height: 0`) et **chaque volet défile seul** (champ et `.target-body` en
  `overflow-y: auto`), sans double défilement de la page. Ne pas revenir à un champ qui s'agrandit
  avec son texte : avec `overflow: hidden`, la molette n'avait plus rien à faire défiler. Sur
  mobile, volets empilés à `46dvh` chacun, et c'est la page qui défile.
- **`LanguagePicker.vue`** : panneau flottant (`@floating-ui/vue`) avec recherche ; « Détecter la
  langue » côté source. Noms de langues en français via `Intl.DisplayNames` (`utils/languageName.ts`) :
  le moteur les donne en anglais.
- **`translation.store.ts`** : la liste des langues est chargée une fois ; les cibles proposées
  dépendent de la source. Les dernières langues choisies sont gardées dans `localStorage`
  (`translation.languages`), jamais le texte.
- **Rien dans l'interface ne nomme le moteur** (LibreTranslate) : détail technique.
- Piège rencontré : `--pico-background-color` vaut l'accent **dans un bouton** (même mécanisme que
  `--pico-color`, voir plus bas) ; le bouton d'inversion utilise `--pico-card-background-color`.

## Module Todolist (`src/modules/Todolist/`, 29/11/2026)

Une seule page, `/todolist` (route racine nommée `todolist`, `requireModule: 'todolist'`), client
`clientCore`. API, règles et codes d'erreur : `api/Modules/Todolists/README.md`.

```
Todolist/
├── todolist.routes.ts
├── todolist.store.ts          listes + todos de toutes les listes (compteurs), modifications optimistes
├── fetch/todolist.fetch.ts
├── types/todolist.types.ts    miroir de TodolistView / TodoView
├── utils/todolist.utils.ts    logique pure testée (.spec.ts) : saisie rapide, filtres, tri, ordre
│                              (recherche : normalizeSearchText de @/utils/searchNormalize)
├── aiTools/                   outils pour assistant IA : listes (list.aiTools.ts), tâches (task.aiTools.ts)
├── views/TodolistView.vue     colonne des listes + panneau
└── components/                TodolistSidebar, TodolistPanel, TodoItem ; ModuleTodoButton et ModuleTodoPanel (autres modules) ;
                               TodoSidePanel (panneau latéral) et TodolistCreateForm (nouvelle liste), communs aux deux
```

- **Listes** (colonne de gauche) : rangées sous le nom de leur module (`groupByModule`, ordre alphabétique, « Sans
  module » à la fin ; décision de l'utilisateur, 26/12/2026), favorites (étoile) en tête de leur module, le
  glisser-déposer reste dans un module (le module se change dans l'en-tête de la liste) ; archivées repliées ; compteur
  de tâches restantes ; glisser-déposer qui renumérote `displayOrder`. Création : nom seul, couleur
  tirée d'une palette (changeable ensuite par la pastille de l'en-tête, `input type="color"`
  invisible posé dessus). Dernière liste ouverte gardée en localStorage (`todolist.selected`).
- **Panneau** : nom cliquable pour renommer, favori, archiver (envoie aussi `favorite: false` : une
  liste inactive ne peut pas être favorite côté API), suppression avec confirmation en ligne,
  barre de progression à la couleur de la liste.
- **Ajout rapide** : Entrée ajoute et garde le focus. `!` en tête = priorité haute, `!!` = urgente
  (aperçu pendant la saisie) ; seulement en tête, un `!` final reste de la ponctuation.
- **Tâches** : case carrée, nom cliquable, badge de priorité qui tourne Normale → Haute → Urgente
  au clic, bord gauche coloré par priorité, description dépliable (enregistrée en quittant le
  champ ou Ctrl+Entrée, Échap annule ; chaîne vide = effacée). Filtres À faire / Terminées /
  Toutes avec compteurs, recherche sans accents ni ligatures, tri manuel (glisser-déposer, poignée
  masquée sinon) ou par priorité (gardé en localStorage `todolist.sort`), « Nettoyer » supprime
  les terminées après confirmation (un `DELETE` par tâche, l'API n'a pas de suppression groupée).
- **Store** : les créations répondent `201` sans corps, la liste concernée est donc relue ; tout
  le reste est optimiste avec retour arrière en cas de refus. Vidé à la déconnexion
  (`resetSessionStores`).
- **Dans les autres modules** (26/12/2026) : `ModuleTodoButton`, posé par `ModuleTabs`, trouve le module par
  `meta.requireModule` et ouvre `ModuleTodoPanel`, qui réutilise `TodolistPanel` (`hide-module`). Dernière liste ouverte
  gardée par module (`todolist.module.<code>`). À la fermeture, le champ en cours est quitté, donc enregistré. Le lien se
  choisit sur la page To-do ; `null` y part en chaîne vide (`updateTodolist`).
  Ajout de liste en haut du panneau, sous son titre (27/12/2026, demande de l'utilisateur). Les blocs du panneau gardent
  leur hauteur naturelle (`flex: none`) : écrasée, une longue liste recouvrait ce qui la suivait. Largeur réglable en
  tirant le bord gauche, 24 rem à 90 % de la fenêtre (100 % jusqu'à 1024 px), gardée pour tous les modules
  (`todolist.module.width`) ; jusqu'à 768 px, toujours tout l'écran.
- **Assistant IA** (26/12/2026) : 9 outils `todolist_*`, lire, créer, modifier, cocher, réordonner et supprimer listes et
  tâches. Une écriture relit d'abord le store, puis reconnaît tout avant de changer quoi que ce soit ; créer une liste ne
  change pas celle affichée. Noms identiques : id « #12 ».
- **Mobile et tablette** (27/12/2026, demande de l'utilisateur) : pas de colonne, un bouton « Mes listes », l'icône à
  droite du header (28/12/2026, `TodoHeaderButton`, celle des modules) ou un glissement à gauche l'ouvrent en panneau à droite (`TodoSidePanel`, celui des autres modules ; critère : `isCompact` de
  `useScreen`) ; choisir ou créer une liste le referme. Au doigt, une liste se déplace après un appui long (400 ms, la liste
  s'encadre) ; un glissement simple fait défiler. Sur PC, colonne et déplacement direct à la souris.

**Pièges rencontrés** :
- Pas de `<nav>` autour des listes : Pico met `nav ul`/`nav li` en ligne avec des marges négatives.
- Pas de `type="search"` : Pico y ajoute sa propre loupe, en double avec l'icône du champ.
- L'aide de la saisie rapide garde sa place quand elle est masquée (`visibility`, pas `display`) :
  la faire apparaître décalait la page entre l'appui et le relâchement du clic suivant, qui
  tombait alors à côté.
- Mobile : `grid-template-columns: minmax(0, 1fr)`, sinon la rangée de pastilles impose sa
  largeur et toute la page déborde.
- Description en Markdown : édition par `MarkdownEditor`, affichage par `MarkdownContent`
  (composants partagés, voir la section « Markdown » plus bas).

Vérifié le 29/11/2026 dans Chrome headless piloté par CDP, sur un faux backend local reproduisant
les réponses de l'API (bureau clair et sombre, mobile 390 px, 26 vérifications de parcours), puis
nettoyé. Pas encore essayé contre la vraie API par l'utilisateur.

## Markdown — composants et utilitaires partagés (29/11/2026)

Transverse, donc **hors des modules** : tout module qui veut du texte mis en forme les réutilise,
rien n'est recopié. Premier utilisateur : la description des tâches (Todolist).

```
src/components/ui/MarkdownEditor.vue    champ + barre (gras, italique, barré, code, lien, puces,
                                        numéros, cases), Ctrl+B/I/K, Entrée continue une liste,
                                        Ctrl+Entrée = submit, Échap = cancel ; v-model
src/components/ui/MarkdownContent.vue   rendu nettoyé + styles du contenu ; liens dans un nouvel
                                        onglet, cases cochables (`toggle-task` rend le texte modifié)
src/utils/markdown/renderMarkdown.ts    adaptateur : seul fichier qui importe marked et DOMPurify
src/utils/markdown/markdownEditing.ts   logique pure testée (.spec.ts) : opérations de la barre,
                                        continuation de liste, toggleTask
```

- Le texte reste du **Markdown brut** côté API et en base ; le rendu est toujours fait au front.
- **Jamais de `v-html` sur du Markdown sans `renderMarkdown`** : c'est lui qui passe DOMPurify.
- Les opérations de la barre passent par `document.execCommand('insertText')` pour garder le Ctrl+Z
  du champ ; repli sur une affectation du `v-model` si le navigateur refuse.
- Un clic dans `MarkdownContent` hors lien et hors case remonte au parent (`@click` sur le
  composant) ; lien et case l'arrêtent par `stopImmediatePropagation`, le `@click` du parent étant
  posé sur le même élément.
- **Pièges** : `src/assets/styles/reset.scss` (reset Meyer) remet `font: inherit` sur `strong`/`em`
  et retire le trait de `del`, et Pico colore `del` en rouge : `MarkdownContent` rétablit graisse,
  italique et barré. Un double-clic sélectionne l'espace après le mot ; `toggleWrap` le laisse hors
  des marqueurs, sinon `**mot **` n'est pas du gras.

## `useImagePreview` — taille minimale

`src/composables/useImagePreview.ts` accepte un troisième paramètre optionnel `minSize` (en px) :

```typescript
open(url: string, alt?: string, minSize?: number)
```

`ImagePreviewModal.vue` applique `min-width` et `min-height` en style inline quand `minSize` est défini. Utilisé pour les avatars admin (200px) sans impacter les autres usages (images catalogue Dofus en taille naturelle).

## Workshop — Prix du résumé (15/11/2026)

Tout est calculé dans le front ; l'API ne renvoie que les quantités, déjà multipliées sur toute la
chaîne (objet → ingrédient → sous-ingrédient). Fonctions pures et testées :
`src/modules/Dofus/workshop/utils/workshopCost.ts` (+ `.spec.ts`), appelées par `useWorkshopSummary.ts`.

- **Craft** : seules les ressources de base (feuilles de l'arbre) sont payées ; un ingrédient crafté
  compte par ses sous-ingrédients, jamais en plus de son prix d'achat (double comptage corrigé le 15/11).
  Total = quantités requises, ajusté = quantités restantes.
- **Mixte** (« Meilleur prix »), objet par objet : total = min(achat, craft total), ajusté =
  min(achat, craft restant), où le craft est lui-même optimisé à **chaque niveau** (`bestCraftCost`) :
  un ingrédient que l'utilisateur crafte est pris au moins cher entre son achat et son craft. Les
  lignes « Prix craft » restent le plan tel que prévu, sans optimisation.
- **Piège** : choisir de crafter un ingrédient le passe à 1/1 côté API (`CraftIngredientUseCase`).
  Ce 1/1 veut dire « je le crafte », pas « je l'ai » : sa quantité obtenue est ignorée partout,
  l'acheter coûte son prix plein et ce qui reste à payer, ce sont ses ressources. Les données de test
  doivent reproduire ce 1/1 (un test à 0/1 a laissé passer un bug le 15/11).
  Les deux sont **indépendants** : un objet peut être en achat dans le total et en craft dans l'ajusté
  (ressources déjà récoltées), jamais l'inverse. Crafter un ingrédient change la recette, donc les deux.
  Prix à 0 = inconnu (ne gagne jamais), égalité → achat. L'étiquette Achat/Craft de la carte
  (`WorkshopItemCardHeader.vue`) affiche le choix de l'**ajusté**, le seul qui dit quoi faire.
- **Achat ajusté** : un objet en sort quand il est terminé (`isComplete`), c'est-à-dire quand toutes
  ses ressources de base sont obtenues, sous-ingrédients craftés compris (avant le 15/11, ceux-ci
  étaient ignorés). Libellés du résumé : « Meilleur prix » / « Meilleur prix ajusté » (ex-« mixte »).
- **Prévisions** (`utils/workshopPreview.ts` + `.spec.ts`) : bouton œil sur les lignes de ressources
  du résumé (absent des lignes complètes et des ingrédients craftés). La ressource compte « comme
  complète » dans une **copie** de l'atelier (`applyPreview`), sur laquelle on relance les mêmes
  calculs (`adjustedPrices`, aussi utilisée pour les vrais prix ajustés) ; le résultat s'affiche entre
  parenthèses à gauche des trois prix ajustés. Rien n'est enregistré : `previewedItemIds` du store,
  vidé à l'ouverture et à la fermeture d'un atelier. Pas de soustraction : le meilleur prix est un
  minimum à chaque niveau, une soustraction donnerait faux.
- L'ancien champ `strategy` (choix manuel achat/craft) n'a jamais été rempli nulle part : supprimé.

## Dofus — Icône boss (16/11/2026)

`Monster.boss` (type `item.types.ts`) vient de `tools_dofus.monster.is_boss`, rempli par la synchro
Dofus 3 (toujours false en Retro). Icône : `BOSS_ICON_URL` (`modules/Dofus/item/utils/bossIcon.ts`),
`dofus3/img/misc/guildrank/58-28.png` sur l'hôte des assets — exportée par doduda, donc pas écrasée
à la mise à jour du jeu (tout `tools_dofus/dofus3/` est vidé puis recopié). Affichée à côté du nom des
monstres boss dans l'infobulle des ressources (`ItemContextFloating.vue`). Atelier : icône à côté des
ressources qui ne tombent **que** sur des boss (résumé `WorkshopResourceItem.vue`, cartes
`WorkshopItemCardIngredients.vue`), via `isBossOnlyDrop(item)` (même fichier, testé) : au moins un
monstre dans les `farmZones`, tous boss. Calcul volontairement côté front, sur les zones comme
l'infobulle, et pas une propriété ajoutée au type `Item` (donnée dérivée) ni un champ de l'API (voir
api-java/AGENTS.md, entrée Dofus/Boss).

## Workshop — Ordre des objets (16/11/2026)

`sortItems` (`workshopDetail.store.ts`) : objets **derniers ajoutés en premier** (`id` de `workshop_item`
décroissant : il suit l'ordre d'ajout et ne change jamais, donc rien ne bouge en cours d'édition ; l'objet
ajouté arrive sous la barre de recherche), ingrédients par quantité requise puis nom. Appliqué
au chargement (`getItems`) **et à l'ajout** (`addItems`). Avant, l'ajout faisait un `push` en fin de liste et
le premier rechargement (quantité, ressource obtenue, craft) retriait : l'objet sautait à sa place et le
champ sous le curseur devenait celui d'une autre carte. Tout nouvel ordre doit passer par cette fonction. Cartes et colonne d'objets lisent `store.items` tel quel, sans tri propre.

## Workshop — Navigateur d'objets (16/11/2026)

`WorkshopItemNavigator.vue` (`components/workshopdetail/`), monté dans `WorkshopDetailPage.vue` : colonne
des images des objets principaux (`store.items`, pas les sous-crafts), toujours visible, en
`position: fixed` à droite et centrée verticalement, z-index 900 (sous les popups à 1000). Pas de bouton
d'ouverture (jugé moche, retiré le 16/11). Survol d'une image → un encart en `position: fixed` recouvre
exactement l'entrée et s'étend vers la gauche avec nom · type · niveau (calculé sur le rectangle de
l'entrée : la colonne ne s'élargit pas et son scroll ne le coupe pas ; `pointer-events: none` pour que
le clic atteigne l'entrée). Clic → `scrollIntoView` sur la carte portant `data-workshop-item-id` (posé
par `WorkshopItemsList.vue` sur les seules cartes principales). Le scroll s'arrête un peu au-dessus de la
carte (`scroll-margin-top` sur `[data-workshop-item-id]`, dans `WorkshopItemsList.vue`).
Masqué quand l'atelier est vide ; présent en lecture seule. Pas de mise en évidence de la carte (refusée).
Pour que la colonne ne recouvre pas le contenu : `margin-right: 1.5rem` sur `.workshop-detail`
(`WorkshopDetailPage.vue`), et la sidebar des ateliers passée de 250 à 220 px pour compenser.

## Workshop — Sidebar repliée dans le détail (16/11/2026)

`WorkshopSidebar.vue` : sur la route `dofus-workshop-detail` uniquement, la sidebar est repliée sur
l'ampoule du lien « Ateliers ». Un conteneur `.sidebar-host` l'enveloppe : `display: contents` partout
ailleurs (la page `/workshop` est inchangée), colonne de 56 px avec la bordure droite dans le détail.
La sidebar y est `position: sticky` (l'ampoule reste visible au scroll) et z-index 950 (au-dessus du
contenu et de la colonne d'objets à 900, sous les popups à 1000). Au survol, elle passe à 220 px
**par-dessus** le contenu, sans le pousser ; elle se replie 150 ms après la sortie de la souris (évite
le clignotement) et à chaque changement de route. Survol uniquement : le clic sur l'ampoule mène
toujours à la liste.

Style refait le 19/11/2026 (fonctionnement inchangé, demande explicite) : entrées arrondies avec icône dans une
pastille (`.nav-icon`), entrée active teintée de l'accent avec un liseré à gauche et pastille pleine, titre de
section « Épinglés » suivi d'un trait, épinglés plus petits avec une épingle et le nom tronqué (nom complet au
survol). En mode replié, le liseré de l'ampoule est masqué ; l'icône tient dans la colonne de 56 px. Rien de spécial pour « Modifier les tags » (décision : on verra à l'usage).

## Workshop — Chantier en cours (18/11/2026, reprendre ici)

Travail découpé **étape par étape à la demande de l'utilisateur** : il valide chaque étape (« go ») avant
qu'on code, et fait ses commits lui-même.

**Fait** : filtres de la liste (tri + tags multi-sélection) et mise en avant de l'atelier tout juste
créé (sections ci-dessous) ; côté API, tables et synchro des classes et métiers Dofus 3 (état détaillé,
décisions et points ouverts : `api-java/AGENTS.md`, entrée « Dofus/Classes et métiers »).

**Reste, dans l'ordre prévu** :
1. **Routes classes et métiers** (Java) — **codées et vérifiées le 19/11/2026**, voir `api-java/AGENTS.md` : liste par version du jeu, ajout/retrait sur un atelier,
   classes et métiers dans `WorkshopDto`, entrées Bruno. Le `sex` écrit à l'ajout
   d'une classe vient d'une liste en dur du module atelier (voir `api-java/AGENTS.md`).
2. **Front classes et métiers** — **codé et vérifié le 19/11/2026** (voir la section « Workshop — Classes et métiers » plus bas) : sur un atelier, ils se comportent **presque comme des tags sans en
   être** : icônes, nom au survol, présélectionnables, filtrables dans la barre de filtres. Ce sont des
   icônes système, non modifiables par les utilisateurs.
3. ~~Tags système~~, ~~recherche par nom~~, ~~grandes cartes avec la classe en pied~~ : **abandonnés** par
   l'utilisateur le 19/11/2026, ne pas les reproposer.

## Workshop — Carte d'atelier (19/11/2026, premier jet)

`WorkshopCard.vue`, rendu par `WorkshopList.vue` (qui garde la navigation, les actions et les popups). Inspirée
des stuffs de Huzounet (huzounet.fr/equipments) : bannière en haut, grille d'icônes d'objets sur fond sombre.
L'utilisateur juge sur pièce : si ça ne va pas, on recommence de zéro.

- **Bannière** : une seule classe → grande tête (48 px) et la même tête agrandie et estompée en décor à
  droite ; plusieurs classes → petites têtes. Nom, puis métiers, tags et bouton « + » **en haut** (l'utilisateur
  ne veut pas les tags au milieu ni en bas). Épingle en haut à droite.
- **Chiffres** : niveau min–max, nombre d'objets, « meilleur prix ajusté / meilleur prix total » (`₭`).
  Calcul pur `utils/workshopCard.ts` (+ `.spec.ts`), sur `Workshop.items` et les mêmes fonctions que le résumé
  (`mixedCost`), avec le prix unitaire du mode d'affichage choisi (`useWorkshopPriceCalculator`). Les prix de
  tous les objets et ingrédients sont chargés à la fin de `fetchWorkshops` (`useItemPrices().load`, seuls ceux
  absents du cache partent).
- **Objets** : 12 icônes au plus, puis « +N ». Nom et niveau au survol.
- **Pied** : liens à gauche ; modifier, archiver, supprimer à droite, estompés jusqu'au survol de la carte.
  La suppression passe par une popup de confirmation (`WorkshopDeleteConfirm.vue` : nom de l'atelier,
  « Annuler » / « Supprimer » en rouge, clic en dehors = annuler).
- Grille de la liste : colonnes de 340 px minimum.

## Workshop — Filtres de la liste (18/11/2026)

`WorkshopListFilters.vue`, monté en tête de `WorkshopList.vue` (liste et archive), calqué sur la
toolbar et les onglets de `PaldexView.vue` : tri (`select` + bouton asc/desc, seule clé « Nom » pour
l'instant), compteur visibles / total, tags en sélection multiple (un atelier passe s'il porte **au
moins un** des tags) et « Effacer les filtres ». Les épinglés restent toujours en tête, le tri choisi
s'applique ensuite.

- **Tri** : persisté en localStorage (`dofus.workshop.sort`), lu à la création du store, écrit par `setSort`.
- **Tags sélectionnés** : `selectedTagIds` du store, **en mémoire seulement** (demande explicite) :
  la sélection survit aux changements de page et de module, pas à un F5. `pruneSelectedTags` retire
  les tags disparus (suppression, rechargement de la liste des tags).
- Les tags ne sont plus dans la sidebar, ni sur la liste ni dans le détail, et la route
  `dofus-workshop-tag` (`/workshop/tag/:tagId`) a été supprimée.
- **Atelier tout juste créé** : `newWorkshopId` du store, posé par `createWorkshop`. Affiché en
  **premier**, avant les épinglés et quels que soient les filtres, avec un contour jaune et un badge
  « Nouveau ». Remis à `null` au démontage de `WorkshopList` : ouvrir un atelier, passer sur Archive
  ou changer de module lui rend sa place (et un F5 aussi, l'état n'étant qu'en mémoire).
- `sortWorkshops` du store est conservé : la sidebar (épinglés) et `AddToWorkshopModal` lisent
  `store.workshops` dans cet ordre.

## Workshop — Import d'un atelier en lecture seule (19/11/2026)

Bouton « Importer dans mes ateliers » du bandeau de lecture seule (`WorkshopReadonlyBanner.vue`) → popup
`workshopdetail/WorkshopImportModal.vue`. Route et règles côté API : `api-java/AGENTS.md`, entrée « Dofus/Import d'un
atelier ».

- **Préremplissage** depuis le détail ouvert (`workshopDetail.store` garde maintenant `name`, `breeds`, `jobs` de la
  réponse) : nom d'origine, classes et métiers du propriétaire cochés. **Mes tags** affichés, aucun coché (ceux du
  propriétaire ne sont jamais montrés). Liens d'origine repris et modifiables dans la popup (modifier, retirer,
  ajouter, 3 au plus) ; un lien ajouté sans libellé prend celui que l'API déduit de l'URL.
- **Objets** : tuiles comme sur la carte, avec niveau et multiplicateur (×N), et le rappel qu'ils repartent de zéro.
- **Rien n'est envoyé avant « Importer »** ; un clic en dehors ferme sans importer. Refus de l'API (nom déjà pris,
  lien Dofusbook invalide…) : message dans le pied, à gauche d'« Importer », popup laissée ouverte, effacé à la
  moindre modification. Pas sous le champ Nom : les deux refus arrivent sans code qui dise lequel est en cause
  (un lien refusé y faisait accuser le nom, corrigé le 19/11/2026).
- **Après l'import** : `workshop.store.importWorkshop` ajoute l'atelier à la liste comme un atelier tout juste créé
  (`newWorkshopId`), charge les prix de ses objets, et la popup emmène directement sur le nouvel atelier.

## Workshop — Idée : ajout d'objets en vrac depuis un texte collé (19/11/2026, rien de codé)

Besoin : coller dans un textarea une liste d'objets prise n'importe où (site web, message…), noms tronqués ou mal
orthographiés (« coife du bouftu »), et ajouter tous les objets en une fois à un atelier, existant ou à créer, sans
les chercher un par un.

Discuté avec l'utilisateur hors du dépôt (Claude web). Principe : **la recherche est déterministe, l'IA ne sert qu'à
comprendre le texte** (même conclusion que son moteur de recherche de documents chez Distrilog, et que la règle du Job
Tracker : l'IA n'est jamais seule source de vérité). IA envisagée : un **modèle local (Ollama)**, avec sortie forcée
sur un schéma JSON.

Pipeline :
1. **Extraction des noms** (quantités ignorées, saisies dans la popup). Le texte est sale : bruit (« ★ », « niv 10 »,
   « 1.2k kamas »), plusieurs objets par ligne, fautes.
   - Un objet par ligne : simple découpage, sans IA.
   - En vrac : **IA, un seul appel pour tout le texte**, consigne « extrais uniquement les noms d'objets » + 2 ou 3
     exemples texte sale → liste propre (le levier le plus efficace sur un petit modèle). Elle **recopie les fautes
     sans les corriger** : corriger risquerait d'inventer un nom qui n'existe pas, et c'est l'étape 2 qui les absorbe.
   - Alternative sans IA à comparer : balayer le texte par groupes de 1 à 5 mots consécutifs et chercher chaque
     groupe à l'étape 2 ; déterministe et rapide, mais plus de faux positifs sur les mots courts ou communs.
2. **Recherche floue en base** : `tools_dofus.item.name` (nom français déjà traduit, vérifié le 19/11/2026 : 11 415
   objets en Retro, 22 382 en Dofus 3), filtrée sur la version du jeu. `pg_trgm` (`similarity`, trigrammes : tolère
   les fautes, les mots manquants, l'ordre ; Levenshtein gère mal les noms partiels comme « coiffe bouf ») + index
   trigramme sur `name`, et `unaccent`. Top 3 à 5 candidats par nom avec leur score, quelques millisecondes pour
   20 noms. Probablement limitée aux objets craftables, comme la recherche de l'atelier
   (`SearchCraftableItemsUseCase`). Extensions : migration `V2.83.0__pg_trgm_unaccent.sql` (créée le 19/11/2026,
   **pas encore appliquée**, ni en local ni en QA/prod) ; `unaccent` existait déjà en local, en QA et en prod (schéma
   `public`), créée à la main hors migration ; `pg_trgm` est disponible sur le serveur du NAS (PostgreSQL 16.11),
   et Flyway s'y connecte en superutilisateur (`huiitre`), vérifié le 19/11/2026. L'index trigramme sur `name` reste à faire avec la fonctionnalité.
3. **IA, second passage, optionnel** : pour chaque nom, elle choisit le plus probable **parmi les candidats fournis**
   (tâche fermée, elle ne peut pas inventer d'objet), tous les noms en un seul appel. À n'ajouter que si le meilleur
   score de `pg_trgm` se trompe souvent, ce qui se mesure sur de vrais copier-coller.
4. **Popup de confirmation** : meilleur candidat présélectionné si son score est élevé, sinon choix parmi les
   candidats ; quantité à saisir pour chacun ; croix pour retirer une erreur (une ligne de bruit n'a de toute façon
   aucune bonne correspondance) ; même barre de recherche que dans l'atelier pour ajouter un oubli. Rien n'est écrit
   avant validation, l'ajout passe ensuite par le use case d'ajout existant.

**À ne pas faire** : un appel au LLM par objet, ou un LLM qui « cherche » lui-même en base (outils ou SQL) : il ne
ferait qu'appeler la même recherche trigramme en plus lent (un tour de génération par objet, de dizaines de secondes
à quelques minutes en local), les petits modèles oublient ou doublent des appels, et un accès SQL brut est exclu
(requêtes fausses, sécurité).

Durée attendue : instantané sans IA ; avec IA, un appel de quelques secondes à ~10 s pour un modèle 7-8B (GPU ou CPU).

Variante : coller un lien **Dofusbook / DofusDB** d'un stuff → objets retrouvés **par identifiant**, sans IA ni
recherche floue (ce que chaque site expose n'a pas été vérifié).

Découpage envisagé : use case `ProposeWorkshopItems` qui renvoie les candidats **sans rien écrire** ; ports
`ItemListParser` (implémentations interchangeables : découpage par ligne, Ollama) et `ItemMatcher` (SQL trigramme) ;
`DofusDbStuffProvider` pour les liens. Domaine inchangé.

Ordre conseillé : d'abord **sans IA** (textarea, découpage par ligne, recherche floue, popup), puis le parseur IA
seulement si les vrais copier-coller sont trop en vrac pour le découpage simple.

**Orientation retenue en R&D (19/11/2026)** : un module LLM **générique** dans l'API C# (port → adaptateur, l'adaptateur
actuel étant Ollama sur le NAS, sur le modèle de Traduction → LibreTranslate). Le module Dofus (en C# depuis le
11/12/2026) l'appelle directement et **possède le prompt, les exemples, le schéma JSON attendu et la validation de la
réponse** ; le module LLM ne connaît rien de Dofus.

Constat NAS (19/11/2026, lecture seule) : un Ollama tourne déjà (`ollama_llm`, réseau `network_tools`, modèles
`qwen2.5:1.5b`, `qwen2.5:7b`, `qwen2.5vl:7b`, `nomic-embed-text`…). Le GPU est une GT 1030 de 2 Go, inutilisable pour
un 7B : l'inférence se fera sur le CPU (Ryzen 7 5700X, 62 Go de RAM). Un 7B sur CPU, c'est plutôt de l'ordre de
30 s à 1 min pour une liste de 20 objets, un 1.5B bien moins mais moins fiable : **à mesurer sur de vrais
copier-coller** avant de choisir, et prévoir des délais d'attente longs côté Java et côté C# (`HttpClient` coupe à
100 s par défaut).

Points ouverts, à trancher avec l'utilisateur avant de coder : quel modèle (et qui le choisit : configuration du
module C#, ou l'appelant), seuils de score, et si le second passage IA sert à quelque chose.

## Workshop — Popup « Modifier les tags » (19/11/2026)

`WorkshopTagEditor.vue` (lien de la sidebar), refaite dans le même style que la popup d'édition d'atelier, sans
changer son fonctionnement : en-tête « Mes tags » + croix ; création avec pastille de couleur, champ compact et
bouton « Ajouter » (grisé tant que le nom est vide) ; une ligne par tag avec pastille, nom, nombre d'ateliers qui
le portent (version du jeu affichée, actifs et archivés), modifier, supprimer (visible au survol). Édition en
ligne : pastille de couleur cliquable, champ, valider / annuler (Entrée / Échap). Les sélecteurs de couleur sont
des `input type="color"` invisibles posés sur la pastille (`.swatch`).

## Workshop — Popup d'édition d'un atelier (19/11/2026)

`WorkshopEditor.vue`, refaite (l'ancienne était jugée illisible : champ énorme, coche minuscule). Même
comportement, autre présentation : en-tête « Modifier l'atelier » + croix, champ « Nom » compact (`.field`,
2,2 rem : les champs Pico sont trop hauts par défaut), liste des liens en lignes (badge Dofusbook / Perso,
libellé et URL, icônes modifier / supprimer), formulaires d'ajout et d'édition avec boutons « Annuler » /
« Valider » lisibles, « Enregistrer » en pied pour le nom. Les liens restent enregistrés immédiatement ; le nom
seulement à « Enregistrer » ou Entrée. Un clic en dehors ferme la popup.

## Workshop — Liens et popup de visualisation

Chaque atelier peut avoir jusqu'à 3 liens (source `DOFUSBOOK` ou `CUSTOM`).

### Composants liés aux liens

- **`LinkViewer.vue`** (`src/components/ui/`, commun, aussi employé par Elite) — popup plein écran (overlay `position:fixed`, popup 85vw×85vh) pour visualiser un lien. En Electron : balise `<webview>` (contourne `X-Frame-Options`). En web : message de fallback + lien "ouvrir dans un nouvel onglet". Se ferme au clic sur l'overlay (`@click.self`). La balise `<webview>` nécessite `webviewTag: true` dans `electron/main.cjs` et est déclarée comme custom element natif dans `vite.config.ts` (`isCustomElement: tag === 'webview'`).

- **`WorkshopList.vue`** — les liens des cartes sont des `<span>` qui ouvrent `LinkViewer` (plus de `<a target="_blank">`).

- **`WorkshopLinksButton.vue`** (`src/modules/Dofus/workshop/components/workshopdetail/workshopsummary/`) — bouton icône dans la barre de filtres du détail atelier. Ouvre un floating panel (`@floating-ui/vue`, `placement: bottom-end`) avec la gestion complète des liens (add/edit/delete), cachée en lecture seule (`isOwner`) : il ne reste alors que les liens, cliquables. Les liens sont lus dans `useWorkshopDetailStore().links`, rempli par `GET /workshops/{id}` (renvoyés à tout lecteur) — jamais dans `useWorkshopStore().workshops`, qui ne contient que les ateliers de l'utilisateur connecté (bug du 15/11/2026 : panneau vide en lecture seule). Chaque modification est reportée dans les deux stores, la liste affichant aussi les liens sur ses cartes. L'API refuse de toute façon add/edit/delete à un non-propriétaire (`existsByIdAndUserId`). Le clic sur un lien (mode lecture) ouvre `LinkViewer` et ferme le panel. Le scroll ferme le panel sauf si le scroll vient de l'intérieur du panel (fix coller/paste).

### Fetch liens

Les fonctions `useAddWorkshopLink`, `useUpdateWorkshopLink`, `useDeleteWorkshopLink` sont dans `src/modules/Dofus/workshop/fetch/workshopLink.fetch.ts`.

## Deployment

- **Web** : image `registry.huiitre.fr/tools/tools-app/web:{qa,latest}` + `sha-<commit>` (+ `vX.Y.Z` en
  prod), construite par la CI GitLab, déployée par Watchtower sur le NAS.
- **Electron** : publié sur la release GitLab, recopié sur la release GitHub (`huiitre/Tools-app`, dépôt
  public, miroir de GitLab), que lisent electron-updater (`provider: github`) et la page Téléchargements ;
  uniquement en prod, à chaque nouvelle version. Nom de l'installeur Windows fixé
  (`Tools-Setup-${version}.${ext}`) : il doit rester celui qu'annonce `latest.yml`.
- Contrôles avant tout build : `scripts/ci/check.sh web` (vue-tsc + vitest).

## Module Palworld — Breeding Calculator (ÉTAT RÉEL au 2026-08-05 — 3/4 vues construites, UI pas satisfaisante)

**Cette section datait du démarrage du chantier (spec pure) — elle est maintenant dépassée par l'implémentation réelle.** Avant de retoucher quoi que ce soit ici, lire la mémoire projet `palworld-breeding-frontend-spec` (état exact, fichiers touchés, ce qui reste à faire) et `palworld-breeding-engine` (décisions backend). Résumé :

- **Construit** : Calculateur d'élevage, Recherche de combinaisons (enfant/parent), Path Finder (sélection manuelle de Pals possédés + arbre récursif). Routes imbriquées sous `palworld-breeding`, store partagé `breeding.store.ts`.
- **Pas construit** : vue "Arbre d'élevage" autonome (sans contrainte de possession) — seul le composant de rendu d'arbre existe, utilisé par Path Finder.
- **L'utilisateur a explicitement dit que l'UI du Path Finder "va pas trop" après deux passes de correctifs CSS à l'aveugle (jamais vérifiées dans un vrai navigateur).** Ne pas repartir sur une 3ème passe de devinettes CSS — lancer l'app et regarder avant de retoucher, cf. mémoire `feedback-test-ui-in-browser-before-commit`.
- Backend étendu avec `GET /breeding/as-parent` et `GET /breeding/path?target=&owned=` (algorithme `BreedingPathBuilder`, point fixe ET/OU, pas d'optimisation de profondeur).

### Objectif

Nouvelle page Palworld avec plusieurs vues, accessible via une URL qui porte un Pal en paramètre (ex. `?pal={palId}`, exact nom du param au choix de l'implémenteur mais rester cohérent partout). Ça permet à **n'importe quelle page qui affiche des Pals** (Paldex, Tierlist, futures pages) de rediriger vers cette page avec le Pal cliqué déjà pré-sélectionné.

Références visuelles (structure UI à reproduire dans nos codes/conventions, pas à copier tel quel) :
- https://palworld.gg/fr/breeding-calculator (vue par défaut)
- https://palworld.gg/fr/breeding-path?own=flyingmanta,lazydragon (vue path finder, note l'URL avec `?own=` liste de Pals possédés)

### Ordre de travail demandé par l'utilisateur (ne pas paralléliser)

1. **D'abord** : construire la page avec uniquement la vue par défaut (Calculateur d'élevage).
2. **Ensuite** : ajouter le lien de redirection depuis les autres pages qui affichent des Pals (au minimum Paldex `PaldexView.vue`, Tierlist) vers `/palworld/breeding?pal={id}` — probablement un item dans un menu contextuel au clic sur une carte Pal (attention : `PalContextTrigger`/`PalContextFloating` dans `paldex/components/` sont un **tooltip au survol**, pas un menu au clic — il faudra un nouveau mécanisme, pas réutiliser ce composant tel quel).
3. **Ensuite seulement** : peaufiner/étendre aux 3 autres vues.

### Structure de la page

Nouvel onglet top-level dans la nav Palworld (même pattern que Server/Tier list/Paldex) :
- Nouveau fichier `web/src/modules/Palworld/breeding/breeding.routes.ts`, importé dans `web/src/modules/Palworld/palworld.routes.ts` (`...breedingRoutes`), route `name: 'palworld-breeding'`, `meta: { label: 'Élevage', requireAuth: true }` → apparaît automatiquement dans les onglets (`ModuleNav.vue`).
- À l'intérieur de cette page, **une barre de boutons en haut** pour switcher entre 4 vues (état local `ref`, ou sous-routes enfants `palworld-breeding-calculator` etc. si on veut des URLs distinctes par vue — au choix de l'implémenteur, mais le param `?pal=` doit survivre au changement de vue) :
  1. **Calculateur d'élevage** — vue par défaut.
  2. **Trouver toutes les combinaisons pour l'enfant** — vue inverse.
  3. **Path finder** — cible + Pals possédés.
  4. **Arbre d'élevage**.

### Vue 1 — Calculateur d'élevage (à faire en premier)

Reproduit `palworld.gg/fr/breeding-calculator` :
- 3 carrés centraux : `[Parent A] + [Parent B] = [Résultat]`.
- Clic sur le carré Parent A → un panneau de sélection apparaît juste en dessous : barre de recherche + select (filtre) + bouton tri asc/desc — **copier exactement le pattern de `PaldexView.vue`** (`.paldex-toolbar`, `searchQuery`/`sortKey`/`sortDir` refs, bouton `mdi-sort-ascending`/`mdi-sort-descending`) — puis en dessous la grille de cartes Pal (`.pal-grid`/`.pal-card`, mêmes classes/structure que Paldex, réutilisables telles quelles ou en composant partagé si ça vaut le coup de factoriser).
- Clic sur une carte → remplit le carré Parent A, **avance automatiquement** la sélection sur le carré Parent B.
- Sélection de Parent B → calcule immédiatement le résultat via `GET /palworld/breeding/result` et remplit le carré résultat.
- Prévoir un petit toggle de genre optionnel par parent (Mâle/Femelle/indifférent) — n'a d'effet que sur les 2 exceptions sexe-dépendantes du jeu (Katress/Wixen), sinon ignoré par l'API.
- Si le pal est passé en URL (`?pal=`), pré-remplir le carré Parent A au chargement.
- Source des données du picker : réutiliser `usePaldexStore`/`fetchPals()` (`web/src/modules/Palworld/paldex/`) — même liste de Pals que le Paldex, pas besoin d'un nouveau fetch.

### Vue 2 — Trouver toutes les combinaisons pour l'enfant

- Sélection d'un Pal cible (même picker que la vue 1, ou pré-rempli si `?pal=` + vue active).
- Appelle `GET /palworld/breeding/parents?child={palId}`, affiche la liste des couples (avec contraintes de sexe et règle exception/formule).

### Vue 3 — Path finder

Reproduit `palworld.gg/fr/breeding-path` :
- Un Pal cible (target).
- Une liste "Pals que je possède" — **pour l'instant sélection manuelle côté front** (pas de source serveur). Le brancher plus tard sur les Pals réellement possédés (`pal_instance` via `modules/palworld/server-data` côté API) est un TODO explicite de l'utilisateur, pas à faire maintenant — `pal_instance` n'a même pas encore de colonne `gender` (cf. mémoire `palworld-breeding-engine`).
- Calcule un chemin d'élevage depuis les Pals possédés vers la cible. **Aucun endpoint API dédié n'existe pour ça** — soit ça se calcule côté front en enchaînant des appels à `/breeding/result`/`/breeding/parents`, soit ça nécessite un nouvel endpoint API (à évaluer avec l'utilisateur, ne pas décider seul si c'est gros).

### TODO Path Finder — suivi demandé le 2026-08-06

- Ajouter une étoile sur la route principale pour la distinguer rapidement des routes alternatives.
- Rafraîchir le front avec les dernières données serveur des Pals.
- Lors d'un changement d'utilisateur, réinitialiser les sélections dépendantes et retirer automatiquement les passifs indisponibles pour le nouvel utilisateur.

### Vue 4 — Arbre d'élevage

Visualisation en arbre des combinaisons menant à (ou partant de) un Pal. Pas de détail UI fourni par l'utilisateur au-delà du nom — à clarifier avec lui avant de coder cette vue (poser la question plutôt que deviner).

### Points d'architecture à respecter

- Suivre le pattern modulaire existant : `web/src/modules/Palworld/breeding/{fetch,types,components,views}/` + `breeding.store.ts` (Pinia), même sous-structure que `paldex/`.
- Types de réponse API (`BreedingResultView`, `BreedingParentPairView` côté Java) à retranspiper en interfaces TS dans `breeding/types/breeding.types.ts`, camelCase (Jackson par défaut, pas d'annotation — vérifier le JSON réel une fois l'endpoint appelé plutôt que deviner les noms de champs).
- Client HTTP : `clientCore` (`@/services/axiosInstance`), comme partout ailleurs dans Palworld (API C# depuis le 29/11/2026).

## Module Notifications — COMPLÈTE (2026-05-10, entièrement sur l'API Core depuis 2026-08-17)

- **API** : les trois appels du store (`GET /notifications`, `PATCH /notifications/read`,
  `DELETE /notifications`) passent par `clientCore` — l'API Java ne sert plus les notifications
  (voir `api-java/AGENTS.md` §11). Le contrat n'a pas changé : `ids` reste une liste séparée par des
  virgules, paramètre absent = « tout ». Réponses en 204 sans corps pour le marquage et la
  suppression.
- **Store** : `useNotificationStore` (Pinia) dans `src/modules/Core/Notification/store`.
- **Transport** : `SignalRNotificationTransport` (connexion à `CoreHub` sur le Core, voir section
  `clientCore` ci-dessus) gère le flux temps réel.
- **Reconnexion du hub — deux pièges corrigés le 2026-08-17**, après un hub resté mort une heure
  en production suite à une mise à jour Watchtower :
  1. `connect()` reçoit désormais **une fonction** (`hubAccessToken`) et non un jeton. Passer la
     valeur figeait le jeton de la connexion initiale : toute reconnexion survenant plus de dix
     minutes plus tard se prenait un `401 INVALID_ACCESS_TOKEN` définitif. Le hub est le seul
     appel du front à ne traverser aucun intercepteur axios — personne d'autre ne renouvelle son
     jeton. `hubAccessToken` appelle `refreshSession()` au plus une fois par minute et ne décode
     jamais le JWT.
  2. `withAutomaticReconnect()` sans argument abandonne après quatre essais (0, 2, 10, 30 s), soit
     moins que le redémarrage d'un conteneur. Remplacé par
     `{ nextRetryDelayInMilliseconds: () => 5000 }` : toutes les cinq secondes, sans limite. `SseNotificationTransport` et
  `WebSocketNotificationTransport` (STOMP côté Java) restent dans `notification.transport.ts`
  mais ne sont plus instanciés — à supprimer si aucun retour arrière n'est prévu.
- **Auto-Sync** : Chargement historique au boot + connexion SignalR auto selon l'auth.
- **Types** : Utilise l'interface `AppNotification` pour éviter le conflit avec `window.Notification`.
- Batch : `markAsRead([ids])` et `remove([ids])` gèrent le mode global si tableau vide.
- OS Push : Déclenche une notif système si l'onglet n'a pas le focus.
- UI : Affichage complet des messages (multi-lignes) avec support des sauts de ligne (white-space: pre-wrap).

## Module Palworld — Marchands (Shop) — COMPLÈTE (2026-08-07)

### Objectif

Page marchands : liste des marchands à gauche (portrait + nom), clic → offres au centre, quantité + ajout au panier, panier multi-marchands persisté en localStorage (pas de DB — presets nommés type "j'ai besoin de matériaux de pal"), aide au choix du marchand le moins cher pour un item donné.

### Source des données (spec finale, différente de la version explorée le 06/08)

L'extracteur produit deux fichiers plats déjà résolus (pas de jointure brute à faire) dans
`/data/docker/tools/tools_assets/tools_palworld/palworld/` :
- `shop_items.json` (267 entrées) : `id` (StaticItemId, clé de jointure), `nameStringId` (→ `strings.json`),
  `icon` (chemin relatif ou `null` sur 88/267 — équipements/cartes de compétence sans icône dans le jeu, pas
  un bug), `price` (référence hors contexte marchand), `maxStackCount`.
- `merchants.json` (25 entrées) : `id` (externalId stable), `code`, `nameStringId` (`null` sur 22/25 — vendeurs
  génériques `male_trader_v04`→`v25` sans nom individuel réel dans le jeu, vérifié), `portrait`, `restockMinute`
  (`null` pour `bounty_trader`), `currencyItemId` (`Money` pour les 22 génériques ; `BattleTicket`/`DogCoin`/
  `BountyProof_1` pour les 3 marchands nommés — ces 3 devises n'ont **aucune** entrée dans `shop_items.json`),
  `offers[]` (`itemId`, `price` déjà résolu — peut différer du prix de référence, 4/267 items concernés —,
  `quantityPerPurchase`, `productType`: `"Normal"` | `"OnlyPurchaseOne"`, `stock` toujours à `0` donc ignoré).

Vérification empirique complète faite avant codage (comptes, jointures, cas `egg`/`Egg`, prix variables,
devises) — cf. conversation du 2026-08-07. Un seul écart trouvé dans le spec initial : `img/item/` contient
313 fichiers réellement, pas 225 (sans impact, les 267 icônes référencées sont toutes vérifiées présentes).

### Backend (Java)

- **DB** : `database/sql/V2.63.0__palworld_shop.sql` — réutilise `tools_palworld.item` existant (déjà alimenté
  par les drops de Pals, même espace d'identifiants `StaticItemId`) en lui ajoutant `price`/`max_stack_count`,
  plutôt qu'une table d'items parallèle. Nouvelles tables `tools_palworld.merchant` (`external_id` UNIQUE,
  `name` nullable, `currency_item_id` VARCHAR sans FK car 2/3 devises spéciales absentes de `item`) et
  `tools_palworld.merchant_offer` (`price`, `quantity_per_purchase`, `product_type` CHECK `NORMAL`/`ONLY_PURCHASE_ONE`,
  UNIQUE `(merchant_id, item_id)`).

- **Catalogue complet d'items — refonte architecturale du 2026-08-07 (retour utilisateur négatif sur la V1)**.
  La toute première version ne synchronisait que les 267 items vendus par un marchand (`shop_items.json`),
  laissant `tools_palworld.item` alimenté uniquement de façon incidentielle par les drops de Pals — qui,
  eux, n'ont **jamais résolu le nom via `strings.json`** (`PalworldLocalPalDataProvider.drops()` stockait le
  slug brut comme nom). Résultat concret repéré par l'utilisateur : des minerais bien réels (`IronOre`,
  `WorldTreeOre`) totalement absents, et d'autres (`Coal`, `ManganeseOre`, `SkyIslandOre`, `Sulfur`) affichés
  avec leur slug brut ("Coal") alors que la vraie traduction FR existait ("Charbon"). Consigne explicite de
  refonte : **`SyncItemsUseCase` synchronise TOUT le catalogue en premier** (source de vérité unique sur
  `name`/`icon_url`/`price`/`max_stack_count`), et les autres sync (drops, offres marchands) ne font plus
  que résoudre un lien vers ce catalogue déjà peuplé — jamais créer ni dégrader un item eux-mêmes.
  - `SyncItemsUseCase` (`modules/palworld/sync/`, tout premier appel dans `SyncPalworldUseCase.execute()`,
    avant même les éléments) : lit **`item_data.json` en entier** (2466 lignes brutes du jeu, pas
    `shop_items.json` qui n'était qu'un sous-ensemble pré-filtré par l'extracteur) via
    `PalworldLocalItemDataProvider`. Résout le nom via `languageDataProvider.getString("ITEM_NAME_" + slug)`
    (comportement standard du provider si absent : `"[missing-string:...]"`, jamais masqué — ex. `IronOre`
    n'a réellement aucune traduction FR dans les données du jeu, c'est transparent, pas une régression) et
    l'icône via `assetsReader.preferredImageFileNameByBaseName("item")` (même pattern de résolution
    case-insensitive que les images de Pals, PAS le champ `Icon.AssetPathName` brut d'`item_icon_data.json`
    qui pointe vers une texture-atlas moteur non exploitable telle quelle — seuls les fichiers réellement
    rippés dans `img/item/` sont utilisés, ~311/2466 en ont un). Aucun filtre appliqué sur les 2466 lignes
    (pas de flag fiable pour distinguer "vrai item" d'entrée technique sans deviner) : tout est synchronisé
    tel quel, upsert uniquement (jamais de suppression, un item disparu d'un extract ne doit pas casser les
    FK `pal_drop`/`merchant_offer` existantes). Retourne `Map<String, Long> itemIdBySlugUpper` (clé
    MAJUSCULE — au moins un cas de casse connu, offre marchand `"egg"` vs catalogue `"Egg"`, résolu par
    lookup insensible à la casse plutôt qu'une normalisation risquée des données sources, même pattern que
    `palIdByTribeUpper` ailleurs dans ce module).
  - `PostgresPalSyncRepository.findOrCreateItem` (drops de Pals) : changé en `INSERT ... ON CONFLICT (slug)
    DO NOTHING RETURNING id` + `SELECT id WHERE slug = ?` en repli — ne touche plus jamais `name`/`icon_url`
    d'un item déjà présent (donc jamais de régression du catalogue par un drop), l'insert ne sert qu'au cas
    résiduel (théorique) d'un slug de drop absent d'`item_data.json`.
  - `SyncMerchantsUseCase` : résout `offers[].itemId` contre `itemIdBySlugUpper` (lookup `.toUpperCase()`),
    ne crée plus jamais d'item lui-même.
  - Tables/fichiers supprimés dans cette refonte : `ShopItemSyncData`, `ShopItemDataProvider`/`Repository`,
    `PalworldLocalShopItemDataProvider`, `PostgresShopItemSyncRepository`, `SyncShopItemsUseCase` — tous
    remplacés par les équivalents génériques `Item*` ci-dessus, `shop_items.json` n'est plus lu du tout.
  - `SyncMerchantsUseCase` (upsert merchant + `deleteOffers`/réinsertion complète par marchand + suppression
    des marchands disparus de la source) tourne après. `PalworldLocalMerchantDataProvider` résout les noms via
    `PalworldLanguageDataProvider` (strings.json) et les URLs d'assets via `assetsBaseUrl`.
  - **Vérifié en conditions réelles (sync complet exécuté directement sur `tools_dev`, 2026-08-07)** :
    2466/2466 items upsertés, 311 avec icône, 1843 avec nom résolu (623 sans traduction dans le jeu lui-même,
    transparent). `IronOre` présent avec nom non résolu (vraie lacune jeu), `WorldTreeOre` présent
    ("Paloxite"), `Coal`/`ManganeseOre`/`SkyIslandOre`/`Sulfur` avec leur vraie traduction FR (plus de slug
    brut). 25 marchands / 326 offres re-synchronisés, **0 skip** (confirme le fix de casse `egg`/`Egg`).
    Pas de nouvelle migration SQL nécessaire (schéma déjà en place depuis V2.63.0) — sync à relancer sur
    QA/prod via `POST /palworld/sync` (Bruno).

- **Catalog** (lecture) : `GET /palworld/shop/merchants` (READ_ONLY) → `List<MerchantView>` avec `offers[]`
  imbriquées (1 requête groupée anti-N+1, pattern `PostgresPalCatalogRepository`, inclut `itemMaxStackCount`
  par offre pour le slider d'achat côté front). `GetMerchantsUseCase` résout le libellé de devise : pour les
  3 devises spéciales, un libellé français est **codé en dur en priorité, avant même de regarder
  `tools_palworld.item`** (`BattleTicket`→"Ticket de combat", `DogCoin`→"Médaille de chien",
  `BountyProof_1`→"Preuve de prime") — nécessaire car `DogCoin` existe par ailleurs dans le catalogue complet
  (drop de Pal réel), mais un nom de devise de marchand n'a rien à voir avec le nom d'affichage de l'item.

### Frontend (Vue 3)

`web/src/modules/Palworld/shop/` — pattern standard (`fetch/`, `types/`, `views/`, `components/`,
`shop.routes.ts` ajouté à `palworld.routes.ts`) :
- `shop.store.ts` (Pinia, `useShopStore`) : catalogue en lecture seule, `ensureLoaded()` fetch une fois,
  getter `merchantsSellingItem(itemSlug)` (triée par prix croissant, sert à l'indicateur "moins cher
  ailleurs"), favoris marchands (`favoriteMerchantIds`, `toggleFavorite`/`hydrateFavorites`, localStorage clé
  `palworld.shop.favoriteMerchants` — indépendant du panier).
- `shopCart.store.ts` (Pinia, `useShopCartStore`) : **100% localStorage, aucune DB** — `current: ShopCartLine[]`
  (`{ merchantId, itemSlug, quantity }`) + `presets: Record<string, ShopCartLine[]>`, clé `palworld.shopCart`,
  hydratation/persist manuelle (pattern `palworldConfig.store.ts`). Les prix/noms ne sont **jamais** stockés
  dans le panier — toujours résolus en live depuis `shop.store` au rendu, pour que charger un preset ancien
  reflète le prix catalogue actuel (estimation de coût à jour), avec gestion du cas "item plus vendu par ce
  marchand" (ligne marquée indisponible plutôt que crash).
- `MerchantList.vue` : portrait + nom (fallback "Marchand ambulant #NN" via le suffixe numérique de
  `externalId` pour les 22 sans nom), étoile favori à gauche (n'intercepte pas le clic de sélection, favoris
  triés en premier), devise du marchand affichée en tout petit en bas à droite de la ligne
  (`pointer-events: none`), barre de recherche fixe en haut (ne scrolle pas avec la liste) qui grise
  (opacity + grayscale) les marchands ne vendant pas l'objet recherché + compteur "X / N marchands". Recherche
  normalisée (`normalizeSearchText`) : ligatures `œ`/`æ` → `oe`/`ae` (non décomposées par `normalize('NFD')`,
  contrairement aux accents) + accents ignorés, pour que "oeuf" trouve "Œuf".
- `MerchantOffers.vue` : grille compacte façon jeu (technique `gap:1px` + fond couleur bordure = séparateurs
  fins façon tableau, pas des cartes flottantes), clic sur un item → `ItemPurchaseModal.vue` (icône, nom,
  contrôle quantité «« ‹ valeur zero-paddée › »», slider 0→`itemMaxStackCount` (ou 1 si `ONLY_PURCHASE_ONE`),
  prix total, bouton ajout panier). Badge "unique" et indicateur "moins cher ailleurs" en overlay sur la carte.
- `ShopCartPanel.vue` : lignes éditables, total groupé par devise, sauvegarde/chargement/suppression de presets.
- Tous les nombres (prix, totaux, bornes de slider) formatés via `@/utils/formatNumber` (`toLocaleString('fr-FR')`,
  espaces en milliers) — utilitaire déjà existant côté Dofus, réutilisé tel quel.
- Layout 3 colonnes à hauteur bornée (scroll interne par panneau, pas de scroll de page) : chaîne CSS
  `height:100%`/`min-height:0`/`overflow:hidden` reprise du pattern qui marche déjà dans
  `PalworldBreedingPathView.vue` (Path Finder) — un `max-height: calc(100vh - Xrem)` approximatif avait été
  essayé en premier et débordait légèrement, corrigé par retour utilisateur.
- `vue-tsc --noEmit` passe sans erreur sur tout le module.

### Fix transverse (pas spécifique au shop, découvert pendant ce module)

PicoCSS applique son anneau de focus (`box-shadow`) sur `:focus` au lieu de `:focus-visible` pour les
boutons/inputs/selects (`public/themes/pico*.min.css`, framework chargé en `<link>` runtime, pas compilé
depuis les sources Sass) : il restait visible après un clic souris jusqu'au prochain focus, sur tout le site
(pas que le shop). Corrigé globalement dans `web/src/assets/styles/main.scss` :
`*:focus:not(:focus-visible) { box-shadow: none !important; outline: none !important; }` — `!important`
nécessaire pour gagner sur des `box-shadow:focus` locaux à certains composants (même bug reproduit ailleurs,
ex. `WorkshopCreateBar.vue`) sans avoir à les corriger un par un. Ne touche pas la navigation clavier
(`:focus-visible` non affecté).

### Pas fait / hors scope

- Pas de test dans le vrai navigateur authentifié par l'agent (pas de credentials/navigateur côté agent) —
  vérifications faites en base + requêtes SQL directes + exécution directe du code de sync hors HTTP.
  L'utilisateur teste lui-même dans son navigateur (serveurs dev déjà lancés) et donne son retour au fil de
  l'eau — plusieurs itérations déjà faites sur ce retour (scroll, grille, devise, focus, recherche, catalogue).
- Pas de géolocalisation des marchands (abandonné, cf. recherche du 06/08 : position hors DataTable,
  mécanisme spawner non percé).

## Module Core/GameServers — widget et dashboard serveur (2026-08-29, live en WebSocket depuis le 16/09/2026)

`src/modules/Core/GameServers/` sert deux écrans : le **widget** de la home (liste des serveurs)
et le **dashboard**, une popup centrée ouverte au clic sur la bannière d'une carte — il n'y a
**aucune route front**, la popup est montée par `GameServersWidget`.

**Les données live (online, joueurs, position, journal) ne sont plus obtenues par polling HTTP.**
Côté API, `PollGameServersUseCase` interroge tous les serveurs de jeu toutes les 10 s et pousse le
résultat à tout le monde via SignalR (event `Core.GameServersLiveUpdated`, hub `CoreHub`) — aucun
composant front ne rappelle plus jamais un serveur de jeu lui-même. `gameServers.store.ts` fait un
seul fetch de cold-start (`GET /gameservers/live-state`) à l'abonnement puis écoute cet event pour
toujours ; home et dashboard lisent le même store, aucun des deux ne fait sa propre boucle. Détails
complets, pièges rencontrés (skeleton du dashboard resté câblé sur le mauvais état de chargement,
reconnexion initiale de `coreHubConnection` jamais retentée) : mémoire projet
`project_gameservers_websocket_push`. Ce qui reste en HTTP classique : la liste statique
(`GET /gameservers` — nom, image, mods, une fois par session) et les mods/modpack.

```
components/  GameServerCard.vue            boutons « Dashboard » (hasDashboard) et « N mods » (modCount/hasModpack)
             GameServerDashboardModal.vue  la popup : details une fois (HTTP), live lu depuis le store (push)
             GameServerModsModal.vue       liste des mods et téléchargement du modpack
             GameServerActionCard.vue      un formulaire par action déclarée
             GameServerRawCommandConsole.vue console RCON libre (rôle ADMIN), historique persisté
map/         GameServerMapPanel.vue        onglets, colonne latérale, marqueurs
             GameServerMapFrame.vue        rendu canvas (zoom/pan), déplacé depuis Palworld
             GameServerMapSidebar.vue      colonne repliable, idem
             GameServerMapLayerSection.vue calques décochables, idem
             mapAdapter.ts                 le contrat que remplit chaque jeu
             mapRegistry.ts                gameCode → adaptateur
store/       gameServers.store.ts          static (sync) + live (push WebSocket) fusionnés, journaux cumulés par slug
```

**Le front ne connaît aucun jeu, sauf en un point.** `hasDashboard` vient de l'API (elle sait quels
providers existent), les actions sont décrites par l'API et rendues telles quelles, et les KPI
manquants s'affichent « Indisponible » plutôt que de masquer une tuile — le dashboard a la même
forme pour tous les jeux, Ark laissant simplement la plupart des tuiles vides. L'en-tête fait
exception depuis le 05/11/2026 : version, description et identifiant du monde n'apparaissent que
s'ils existent, et les `infos` libres du manifest (`GET /gameservers`, voir `api/docs/GAME_SERVERS.md`)
s'y affichent en pastilles cliquables qui copient leur valeur.

L'exception est `mapRegistry.ts`, **seul endroit du Core qui importe un module de jeu** :
`@/modules/Palworld/server/map/palworldMapAdapter`. L'adaptateur y implémente `resolve()` (bornes
des deux cartes Palworld, projection en pourcentage) et `loadGroups()`, qui appelle
`/palworld/server-data/guilds` pour connaître les membres d'une guilde **même déconnectés** — le
direct ne donne que les connectés. Il y fait aussi la conversion d'identifiant de guilde entre les
deux sources (`8B72…` sans tirets côté direct, UUID canonique côté snapshot) : sans elle, aucune
base ne retrouve ses joueurs. Cet import disparaîtra quand `serverdata` sera migré en C#.

`loadGroups()` part dans le **même `Promise.all`** que `fetchGameServerDetails` à l'ouverture du
dashboard (le live n'y est plus : il vient du store, pas d'un fetch propre à ce composant).

**Le journal serveur est cumulé côté front (11/09/2026, alimenté par le push depuis le
16/09/2026).** `GetGameLog` vide celui d'Ark à la lecture : chaque snapshot poussé par le
scheduler (10 s, tous les serveurs, dashboard ouvert ou non) ne porte que les lignes apparues
depuis le précédent. Le store les accumule dans `logs` (indexé par slug), garde les **500
dernières**, et survit à la fermeture de la popup ; le bouton « Vider » de l'en-tête de section le
remet à zéro, et `$reset()` le purge à la déconnexion. Contrat qui en découle côté API : un
provider ne met dans `log` que des lignes nouvelles, jamais un instantané, sinon elles seraient
dupliquées à chaque tick.

**Mods et modpack (11/09/2026).** Le bouton « N mods » de la carte n'apparaît que si l'API
annonce `modCount > 0` ou `hasModpack` ; il ouvre `GameServerModsModal`, qui appelle
`GET /gameservers/{slug}/mods` à l'ouverture, une seule fois — aucune donnée n'est rafraîchie,
le sync de l'API ne tourne qu'à la minute. La liste est celle du manifest (pour Minecraft,
l'export de Prism côté client), dans l'ordre du fichier ; recherche sur le nom et les auteurs.
Le bouton de téléchargement pointe **directement sur les assets** (`modpackUrl`, versionnée par
`?v=<sha>`) : le fichier ne transite jamais par l'API. Sans `modpackUrl` (jeu qui installe ses
mods à la connexion), la liste s'affiche seule. Les icônes sont servies par le CDN de l'hébergeur
(Modrinth, CurseForge) ; une icône absente ou cassée retombe sur un pictogramme. Décisions et
contrat : `api/docs/GAME_SERVERS.md`, section « Mods et modpack ».

**Demande de réouverture (11/11/2026).** Hors ligne, la carte masque Dashboard et affiche
« Demande de réouverture » (fond légèrement teinté de l'accent, sur deux lignes si la carte a trois boutons) : `POST /gameservers/{slug}/reopen-request`
notifie les administrateurs. Une demande par serveur et par heure : `reopenRequestedAt` arrive
avec l'état live, le bouton devient « Demandée », grisé, et se réactive seul à la fin de l'heure
(horloge locale rafraîchie chaque minute). Délai partagé avec l'API :
`GAME_SERVER_REOPEN_COOLDOWN_MS`. Détails : `api/docs/GAME_SERVERS.md`, section « Demande de
réouverture ». Piège rencontré : `--pico-muted-background-color`, utilisée par le fond des
boutons de la carte, n'est pas définie par le thème ; un `color-mix` qui l'utilise est invalide,
d'où un mélange avec `transparent`.

**La page `/palworld/server` a été supprimée le 29/08/2026** au profit de cette popup, avec ses
composants (`PalworldServerDashboard`, `PalworldOverviewMap`, `PalworldPlayerDetailsModal`),
`palworldServer.fetch.ts`, ses types et `utils/palworldMap.ts`. **Rien de tout `serverdata` n'a
bougé** : `serverData.store`, `palworldServerData.fetch` et `PalworldServerPlayerSelector` (qui vit
dans la nav, pas dans le dashboard) alimentent toujours l'élevage, le Paldex et « Mes Pals ».
`/palworld` redirige désormais vers `palworld-inventory`.

Deux manques assumés par rapport à l'ancienne page : pas de popup de détails au clic sur un joueur,
et les **bases n'affichent que les pals du direct** — le décompte vient de `game-data`, pas du
snapshot.

## Piège PicoCSS — `var(--pico-color)` dans un bouton (29/08/2026)

PicoCSS **réassigne la variable** à l'intérieur de tout élément-bouton :

```css
button, [role=button], [type=button], [type=submit], [type=reset] {
  --pico-color: var(--pico-primary-inverse);
}
```

`var(--pico-color)` n'a donc pas le même sens selon l'endroit où on l'écrit : au niveau du
document c'est la couleur du texte, **dans un `<button>` c'est la couleur lisible sur fond
primaire**. Sur les thèmes à accent clair elle vaut `#000` (`pico.amber`, `pico.grey`,
`pico.yellow`), d'où du texte noir sur un fond sombre, même en mode sombre — c'est la couleur
d'**accent** qui décide, pas le thème clair/sombre.

**Dans un `<button>`, écrire `color: inherit`** : le bouton reprend la couleur de son conteneur.
`--pico-primary-inverse` reste réservé aux états qui posent réellement un fond primaire, typiquement
un `&:hover { background: var(--pico-primary-background); color: var(--pico-primary-inverse); }`.

23 règles étaient touchées dans tout le projet (sélecteur de joueurs Palworld, bannière du widget
serveurs, boutons de fermeture des modales, cartes de Pal, options de passifs…). Ce n'est pas un
défaut visible partout : il ne se voit que sur les thèmes dont l'accent est clair.
