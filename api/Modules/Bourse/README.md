# Bourse

Suivi d'un compte titres (PEA, CTO) à partir des relevés du courtier : gain et rendement annualisé
par titre et par achat, comparaison avec les livrets réglementés et avec d'autres instruments,
fiscalité du PEA, prévisions. Ce que le site du courtier n'affiche pas.

## État

| Chantier | État |
|---|---|
| Migration `V2.87.0__bourse_module.sql` | appliquée en local |
| API (US-1 à US-6) | livrée en local, testée sur le serveur de dev |
| Front (`web/src/modules/Bourse/`) | livré en local, testé dans Chrome (clair, sombre, mobile 390 px) sur le serveur de dev |

## User stories

### US-1 — Créer un compte titres

**En tant qu'** utilisateur, **je veux** déclarer un compte (courtier, PEA ou CTO, date d'ouverture)
**afin d'** y importer mes relevés.

- [x] Courtier sans lecteur de relevé : `400 BOURSE_BROKER_UNSUPPORTED`.
- [x] Date d'ouverture dans le futur : `400 BOURSE_ACCOUNT_OPENED_ON_FUTURE`.
- [x] Le compte d'un autre est introuvable (`404`), jamais lisible ni supprimable.

### US-2 — Importer un relevé

**En tant qu'** utilisateur, **je veux** importer l'historique téléchargé chez mon courtier (zip ou CSV)
**afin de** ne rien saisir à la main.

- [x] L'aperçu montre les lignes nouvelles, les doublons et les libellés à rattacher, sans rien enregistrer.
- [x] Un libellé non rattaché à un ISIN bloque l'import entier (`400 BOURSE_LABELS_UNMAPPED`).
- [x] Réimporter le même relevé, ou un relevé qui chevauche, n'ajoute aucune ligne.
- [x] Ligne illisible, opération ou devise inconnue : rien n'est importé, le message nomme la ligne.

### US-3 — Suivre des instruments

**En tant qu'** utilisateur, **je veux** ajouter un instrument par son ISIN **afin de** comparer mon
placement avec lui.

- [x] ISIN mal formé : `400 BOURSE_ISIN_INVALID` ; inconnu de la source : `404 BOURSE_ISIN_UNKNOWN`.
- [x] L'historique de cours est chargé à l'ajout, puis mis à jour toutes les 30 minutes.

### US-4 — Synthèse d'un compte

**En tant qu'** utilisateur, **je veux** savoir si je gagne de l'argent et si un livret ou un autre
instrument aurait fait mieux.

- [x] Valeur, gain, frais, rendement annualisé, au total, par titre et par achat.
- [x] Les mêmes versements, aux mêmes dates, sur chaque livret et chaque instrument suivi.
- [x] PEA : impôt et net d'une vente totale maintenant et après 5 ans.
- [x] Courbes hebdomadaires : versé, portefeuille, livrets, instruments.

### US-5 — Prévision

**En tant qu'** utilisateur, **je veux** savoir combien deviendrait une somme placée sur un ou plusieurs
instruments dans 1, 2, 3, 5, 10 ans, comparée aux livrets.

- [x] Trois scénarios par horizon (pessimiste, médian, optimiste) tirés de l'historique de l'instrument.
- [x] Moins de 5 ans d'historique : prévision signalée comme peu fiable (`reliable = false`).

### US-7 — Mon plan

**En tant qu'** utilisateur, **je veux** voir l'évolution de mon compte actuel et de versements mensuels
programmés sur les années à venir, sans tout ressaisir.

- [x] Point de départ : un compte (titres à leur valeur du jour), une mise saisie, ou rien.
- [x] Versements mensuels par instrument suivi, enregistrés (chiffrés) et repris à chaque visite ; ne plus
  suivre un instrument retire son versement.
- [x] Courbes mensuelles sur 10 ans et tableau 1, 2, 3, 5, 10 ans : versé, pessimiste, médian, optimiste, livrets.
- [x] Avertissement quand un versement mensuel n'achète pas une part entière.
- [x] Tableau par titre : rendement médian, volatilité, médian à chaque horizon du titre simulé seul avec ses montants.

### US-6 — Taux des livrets

**En tant qu'** administrateur du module, **je veux** ajouter un nouveau taux daté **afin que** les
comparaisons restent justes.

Droits : USER dans le module `bourse` pour tout, ADMIN du module pour US-6.

## Règles métier

- Toutes les données personnelles (comptes, libellés, imports, opérations) sont filtrées par l'utilisateur
  du jeton. Instruments, cours et taux des livrets sont communs.
- Quantité, prix, brut, courtage et net d'une opération sont chiffrés ensemble (AES-GCM, clé serveur
  `TOOLS_ENCRYPTION_KEY`, port Core `ITextCipher`). Aucun calcul en SQL. Le numéro de compte et le
  fichier importé ne sont jamais stockés.
- Anti-doublon : empreinte HMAC de la ligne (compte, date, libellé, type, montants) et de son rang
  parmi les lignes identiques du même relevé.
- Montants toujours positifs, le sens vient du type (`BUY`, `SELL`). Net = argent sorti ou rentré,
  courtage compris.
- Rendement annualisé : TRI (XIRR, base 365), non calculé sous 30 jours de détention.
- Livrets : règle des quinzaines (un versement rapporte à partir du 1er ou du 16 suivant, un retrait
  cesse de rapporter au début de sa quinzaine), capitalisation au 31 décembre. Plafonds ignorés.
- Fiscalité PEA (LFSS 2026) : 31,4 % du gain avant 5 ans, 18,6 % après.
- Prévision : mouvement brownien géométrique (rendement et volatilité de l'historique), déciles 10 / 50 / 90.
- Les ventes ne sont pas imputées aux achats (pas de FIFO) : un achat est évalué comme s'il était encore
  détenu. Aucun libellé de vente Fortuneo n'est encore reconnu.

## Modèle de données

Migration : `V2.87.0__bourse_module.sql`, schéma `tools_bourse`.

### Partagé

| Table | Rôle |
|---|---|
| `instrument` | Titre coté, ISIN unique, `ticker` chez la source de cours. |
| `instrument_price` | Clôture quotidienne (`instrument_id`, `price_date`). Celle du jour suit la séance. |
| `savings_product` | Livret de comparaison (`LIVRET_A`, `LDDS`, `LEP`). |
| `savings_rate` | Taux en % à partir de `effective_from`. Historique officiel depuis février 2020. |

### Par utilisateur (`user_id` → `tools_core.users`, suppression en cascade)

| Table | Rôle |
|---|---|
| `user_instrument` | Instruments suivis. |
| `account` | Compte : `broker`, `kind` (`PEA`/`CTO`), `label`, `opened_on`. |
| `label_mapping` | Libellé d'un titre chez un courtier → instrument. |
| `import` | Trace d'un import : période, lignes lues, lignes ajoutées. |
| `operation` | `type`, `operation_date`, `encrypted_amounts` + `encryption_iv`, `fingerprint` unique par compte. |
| `monthly_contribution` | Versement mensuel prévu (`instrument_id`, `encrypted_amount` + `encryption_iv`), un par instrument. |

## Architecture

| Sous-module | Contenu |
|---|---|
| `Instruments` | ISIN, cours, port `IMarketDataProvider` (adaptateur `YahooFinanceProvider`, API non officielle), tâche `InstrumentPriceSchedulerService` (30 min, sans rattrapage au démarrage en dev). |
| `Accounts` | Comptes, opérations, chiffrement des montants (`OperationAmountsCipher`). |
| `Imports` | Port `IBrokerStatementReader` (un lecteur par courtier, `FortuneoStatementReader`), aperçu et import. |
| `Savings` | Livrets, taux, `SavingsSimulator`. |
| `Contributions` | Versements mensuels prévus, chiffrés (`MonthlyContributionCipher`). |
| `Analysis` | Calculs purs (`Xirr`, `PortfolioValuation`, `PeaTaxation`, `ProjectionModel`, `PlanSimulator`), synthèse, prévision et plan. |

Ajouter un courtier : une classe `IBrokerStatementReader` enregistrée dans `BourseModule`. Changer de source
de cours : une autre implémentation de `IMarketDataProvider`.

Routes : collection Bruno `Tools API Core/Bourse`.

Front : une page `/bourse` (route `bourse`, `requireModule: 'bourse'`), onglets Compte (synthèse, graphique,
comparaisons, fiscalité, titres, achats), Instruments (suivre par ISIN) et Prévision (« Mon plan » `PlanPanel.vue`, calculé à l'ouverture, puis « Et si j'investissais… » pour un calcul rapide). Store `bourse.store.ts`,
vidé à la déconnexion. Graphique `LineChart.vue` en SVG maison (aucune bibliothèque de graphiques dans le
projet) ; les séries identiques (Livret A et LDDS) n'y font qu'une courbe. Styles toujours scopés dans chaque
composant, sans fichier partagé ; chaque tableau remet padding et interligne des cellules, que le reset global retire.

## Décisions

- 2026-12-18 : Yahoo Finance comme source de cours (gratuit, sans clé, recherche par ISIN, historique depuis
  2009 pour CW8). Stooq bloqué par un défi anti-robot, Twelve Data gratuit limité aux marchés US.
- 2026-12-18 : prévision sur l'historique propre de l'instrument, avec avertissement quand il est court
  (WPEA n'a des cours que depuis avril 2024). Un « ticker de référence » plus ancien est écarté pour la v1.
- 2026-12-18 : le chiffrement et le gestionnaire Dapper `DateOnly` sont remontés dans le Core
  (`Core/Common`) ; Riot garde son propre chiffreur.
- 2026-12-18 : champ montant de la prévision en `step="any"` : avec `min=1 step=100`, le navigateur refusait
  10 000 sans message visible.
- 2026-12-18 : v2 prévue (non codée) : catalogue des meilleurs ETF importé en masse, page qui les affiche avec leur
  courbe sur 10 ans ou plus si l'historique existe ; un clic suit l'ETF dans Instruments par son ISIN, la clé
  actuelle. Le modèle v1 (`instrument` partagé par ISIN, suivi par utilisateur) doit l'accueillir sans changement
  cassant.
- 2026-12-18 : plan (US-7) simulé par tirages (5 000 trajectoires mois par mois, graine fixe) et non par formule :
  avec des versements mensuels, chaque versement a sa propre durée. Même choc de marché pour tous les titres
  (corrélation totale) : deux ETF actions bougent presque ensemble, des tirages indépendants donneraient une
  fourchette trop étroite. Courtage ignoré. Versements mensuels par utilisateur et non par compte : le point de
  départ peut ne pas être un compte. Enregistrés à chaque calcul, pas de bouton à part.
