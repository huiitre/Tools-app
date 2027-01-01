-- =========================
-- Textes du jeu Elite Dangerous : une seule table, une ligne par code et par langue.
-- Remplace name_en et name_fr d'item et de ship_module, ainsi que les listes de libellés écrites dans le front.
-- =========================

CREATE TABLE tools_elite_dangerous.game_text (
    key       VARCHAR(150)  NOT NULL,
    language  VARCHAR(2)    NOT NULL,
    text      VARCHAR(255)  NOT NULL,
    origin    VARCHAR(10)   NOT NULL,

    CONSTRAINT pk_elite_game_text PRIMARY KEY (key, language),
    CONSTRAINT ck_elite_game_text_origin CHECK (origin IN ('REFERENCE', 'JOURNAL', 'MANUAL'))
);

COMMENT ON TABLE  tools_elite_dangerous.game_text         IS 'Textes du jeu par code et par langue ; l''anglais s''affiche quand la langue voulue manque';
COMMENT ON COLUMN tools_elite_dangerous.game_text.key     IS 'Code du journal en minuscules (« iron », « special_fsd_heavy ») ; préfixé pour une liste de Tools (« planet.icy body »)';
COMMENT ON COLUMN tools_elite_dangerous.game_text.origin  IS 'REFERENCE : synchro des données de référence ; JOURNAL : lu en jeu, l''emporte sur MANUAL ; MANUAL : saisi dans une migration';

-- Un symbole peut avoir plusieurs versions aux noms différents : seule celle de base porte le code du jeu.
ALTER TABLE tools_elite_dangerous.ship_module ADD COLUMN text_key VARCHAR(150);

UPDATE tools_elite_dangerous.ship_module m
SET text_key = CASE WHEN ranked.rank = 1 THEN m.symbol ELSE m.symbol || '#' || m.fdev_id END
FROM (
    SELECT fdev_id, row_number() OVER (PARTITION BY symbol ORDER BY category = 'mercgear', fdev_id) AS rank
    FROM tools_elite_dangerous.ship_module
) ranked
WHERE ranked.fdev_id = m.fdev_id;

ALTER TABLE tools_elite_dangerous.ship_module ALTER COLUMN text_key SET NOT NULL;
CREATE INDEX ix_elite_ship_module_text_key ON tools_elite_dangerous.ship_module (text_key);

COMMENT ON COLUMN tools_elite_dangerous.ship_module.text_key IS 'Clé de son nom dans game_text : le symbole, suivi de # et du fdev_id pour une variante';

-- Reprise des noms existants.
INSERT INTO tools_elite_dangerous.game_text (key, language, text, origin)
SELECT symbol, 'en', name_en, 'REFERENCE' FROM tools_elite_dangerous.item
UNION ALL
SELECT text_key, 'en', name_en, 'REFERENCE' FROM tools_elite_dangerous.ship_module
UNION ALL
SELECT symbol, 'fr', name_fr, 'JOURNAL' FROM tools_elite_dangerous.item WHERE name_fr IS NOT NULL
UNION ALL
SELECT text_key, 'fr', name_fr, 'JOURNAL' FROM tools_elite_dangerous.ship_module WHERE name_fr IS NOT NULL AND text_key = symbol;

ALTER TABLE tools_elite_dangerous.item DROP COLUMN name_en, DROP COLUMN name_fr;
ALTER TABLE tools_elite_dangerous.ship_module DROP COLUMN name_en, DROP COLUMN name_fr;

-- Lecture d'un objet ou d'un module avec ses noms ; sans nom anglais, son code.
CREATE VIEW tools_elite_dangerous.item_named AS
SELECT i.symbol, i.family, i.category, i.grade, i.fdev_id, i.origins, COALESCE(en.text, i.symbol) AS name_en, fr.text AS name_fr
FROM tools_elite_dangerous.item i
LEFT JOIN tools_elite_dangerous.game_text en ON en.key = i.symbol AND en.language = 'en'
LEFT JOIN tools_elite_dangerous.game_text fr ON fr.key = i.symbol AND fr.language = 'fr';

CREATE VIEW tools_elite_dangerous.ship_module_named AS
SELECT m.fdev_id, m.symbol, m.category, m.mount, m.class, m.rating, COALESCE(en.text, m.symbol) AS name_en, fr.text AS name_fr
FROM tools_elite_dangerous.ship_module m
LEFT JOIN tools_elite_dangerous.game_text en ON en.key = m.text_key AND en.language = 'en'
LEFT JOIN tools_elite_dangerous.game_text fr ON fr.key = m.text_key AND fr.language = 'fr';

INSERT INTO tools_elite_dangerous.game_text (key, language, text, origin) VALUES
    -- Types de module
    ('module_type.armour', 'fr', 'Blindage', 'MANUAL'),
    ('module_type.auto field-maintenance unit', 'fr', 'Unité MAE', 'MANUAL'),
    ('module_type.chaff launcher', 'fr', 'Paillettes', 'MANUAL'),
    ('module_type.collector limpet controller', 'fr', 'Collecteur', 'MANUAL'),
    ('module_type.fragment cannon', 'fr', 'Canon à frag.', 'MANUAL'),
    ('module_type.frame shift drive', 'fr', 'FSD', 'MANUAL'),
    ('module_type.fuel scoop', 'fr', 'Récupérateur de carburant', 'MANUAL'),
    ('module_type.heat sink launcher', 'fr', 'Dissipateur thermique', 'MANUAL'),
    ('module_type.hull reinforcement package', 'fr', 'Renforcement de coque', 'MANUAL'),
    ('module_type.kill warrant scanner', 'fr', 'Détecteur ADR', 'MANUAL'),
    ('module_type.life support', 'fr', 'Systèmes de survie', 'MANUAL'),
    ('module_type.multi-cannon', 'fr', 'Multi-canon', 'MANUAL'),
    ('module_type.point defence', 'fr', 'Tourelle de défense ponctuelle', 'MANUAL'),
    ('module_type.power distributor', 'fr', 'Répartiteur de puissance', 'MANUAL'),
    ('module_type.power plant', 'fr', 'Générateur', 'MANUAL'),
    ('module_type.prospector limpet controller', 'fr', 'Prospecteur', 'MANUAL'),
    ('module_type.pulse laser', 'fr', 'Laser à impuls.', 'MANUAL'),
    ('module_type.refinery', 'fr', 'Raffinerie', 'MANUAL'),
    ('module_type.sensors', 'fr', 'Capteurs', 'MANUAL'),
    ('module_type.shield booster', 'fr', 'Survolteur de bouclier', 'MANUAL'),
    ('module_type.shield cell bank', 'fr', 'Réserve de cellules d''énergie', 'MANUAL'),
    ('module_type.shield generator', 'fr', 'Générateur de bouclier', 'MANUAL'),
    ('module_type.surface scanner', 'fr', 'Détecteur de surface', 'MANUAL'),
    ('module_type.thrusters', 'fr', 'Propulseurs', 'MANUAL'),
    ('module_type.wake scanner', 'fr', 'Détecteur sillage', 'MANUAL'),
    ('module_type.fuel tank', 'fr', 'Réservoir', 'MANUAL'),
    -- Emplacements réservés à un usage
    ('slot.military', 'fr', 'Militaire', 'MANUAL'),
    ('slot.cargo', 'fr', 'Soute', 'MANUAL'),
    ('slot.passenger', 'fr', 'Cabine', 'MANUAL'),
    ('slot.limpetcontroller', 'fr', 'Contrôleur de drones', 'MANUAL'),
    ('slot.fighterbay', 'fr', 'Hangar', 'MANUAL'),
    -- Montures d'arme
    ('mount.fixed', 'fr', 'fixe', 'MANUAL'),
    ('mount.gimballed', 'fr', 'rotatif', 'MANUAL'),
    ('mount.turreted', 'fr', 'tourelle', 'MANUAL'),
    -- Recettes à pied et courtiers en technologie
    ('craft_target.suit', 'fr', 'Combinaison', 'MANUAL'),
    ('craft_target.weapon', 'fr', 'Arme', 'MANUAL'),
    ('craft_target.guardian', 'fr', 'Gardiens', 'MANUAL'),
    ('craft_target.human', 'fr', 'Humain', 'MANUAL'),
    -- Lignes des courtiers en matériaux
    ('trader_line.alloys', 'fr', 'Alliages', 'MANUAL'),
    ('trader_line.capacitors', 'fr', 'Condensateurs', 'MANUAL'),
    ('trader_line.chemical', 'fr', 'Chimie', 'MANUAL'),
    ('trader_line.composite', 'fr', 'Composites', 'MANUAL'),
    ('trader_line.conductive', 'fr', 'Conducteurs', 'MANUAL'),
    ('trader_line.crystals', 'fr', 'Cristaux', 'MANUAL'),
    ('trader_line.heat', 'fr', 'Chaleur', 'MANUAL'),
    ('trader_line.mechanical components', 'fr', 'Mécanique', 'MANUAL'),
    ('trader_line.shielding', 'fr', 'Protection', 'MANUAL'),
    ('trader_line.thermic', 'fr', 'Thermique', 'MANUAL'),
    ('trader_line.data archives', 'fr', 'Données d''analyse', 'MANUAL'),
    ('trader_line.emission data', 'fr', 'Données d''émissions', 'MANUAL'),
    ('trader_line.encoded firmware', 'fr', 'Micrologiciels', 'MANUAL'),
    ('trader_line.encryption files', 'fr', 'Cryptage', 'MANUAL'),
    ('trader_line.shield data', 'fr', 'Données de bouclier', 'MANUAL'),
    ('trader_line.wake scans', 'fr', 'Sillages', 'MANUAL'),
    -- Planètes, telles que le journal puis Spansh les écrivent
    ('planet.metal rich body', 'fr', 'Riche en métaux', 'MANUAL'),
    ('planet.high metal content body', 'fr', 'Haute teneur en métaux', 'MANUAL'),
    ('planet.rocky body', 'fr', 'Rocheux', 'MANUAL'),
    ('planet.icy body', 'fr', 'Glacé', 'MANUAL'),
    ('planet.rocky ice body', 'fr', 'Roche et glace', 'MANUAL'),
    ('planet.earthlike body', 'fr', 'Type Terre', 'MANUAL'),
    ('planet.water world', 'fr', 'Monde aquatique', 'MANUAL'),
    ('planet.ammonia world', 'fr', 'Monde d''ammoniac', 'MANUAL'),
    ('planet.water giant', 'fr', 'Géante d''eau', 'MANUAL'),
    ('planet.water giant with life', 'fr', 'Géante d''eau avec vie', 'MANUAL'),
    ('planet.gas giant with water based life', 'fr', 'Géante gazeuse, vie aquatique', 'MANUAL'),
    ('planet.gas giant with ammonia based life', 'fr', 'Géante gazeuse, vie ammoniaquée', 'MANUAL'),
    ('planet.sudarsky class i gas giant', 'fr', 'Géante gazeuse classe I', 'MANUAL'),
    ('planet.sudarsky class ii gas giant', 'fr', 'Géante gazeuse classe II', 'MANUAL'),
    ('planet.sudarsky class iii gas giant', 'fr', 'Géante gazeuse classe III', 'MANUAL'),
    ('planet.sudarsky class iv gas giant', 'fr', 'Géante gazeuse classe IV', 'MANUAL'),
    ('planet.sudarsky class v gas giant', 'fr', 'Géante gazeuse classe V', 'MANUAL'),
    ('planet.helium rich gas giant', 'fr', 'Géante gazeuse riche en hélium', 'MANUAL'),
    ('planet.helium gas giant', 'fr', 'Géante gazeuse d''hélium', 'MANUAL'),
    ('planet.high metal content world', 'fr', 'Haute teneur en métaux', 'MANUAL'),
    ('planet.metal-rich body', 'fr', 'Riche en métaux', 'MANUAL'),
    ('planet.rocky ice world', 'fr', 'Roche et glace', 'MANUAL'),
    ('planet.earth-like world', 'fr', 'Type Terre', 'MANUAL'),
    ('planet.gas giant with water-based life', 'fr', 'Géante gazeuse, vie aquatique', 'MANUAL'),
    ('planet.gas giant with ammonia-based life', 'fr', 'Géante gazeuse, vie ammoniaquée', 'MANUAL'),
    ('planet.class i gas giant', 'fr', 'Géante gazeuse classe I', 'MANUAL'),
    ('planet.class ii gas giant', 'fr', 'Géante gazeuse classe II', 'MANUAL'),
    ('planet.class iii gas giant', 'fr', 'Géante gazeuse classe III', 'MANUAL'),
    ('planet.class iv gas giant', 'fr', 'Géante gazeuse classe IV', 'MANUAL'),
    ('planet.class v gas giant', 'fr', 'Géante gazeuse classe V', 'MANUAL'),
    ('planet.helium-rich gas giant', 'fr', 'Géante gazeuse riche en hélium', 'MANUAL'),
    -- Étoiles
    ('star.o (blue-white) star', 'fr', 'Étoile O (bleu-blanc)', 'MANUAL'),
    ('star.b (blue-white) star', 'fr', 'Étoile B (bleu-blanc)', 'MANUAL'),
    ('star.b (blue-white super giant) star', 'fr', 'Étoile B (supergéante bleu-blanc)', 'MANUAL'),
    ('star.a (blue-white) star', 'fr', 'Étoile A (bleu-blanc)', 'MANUAL'),
    ('star.a (blue-white super giant) star', 'fr', 'Étoile A (supergéante bleu-blanc)', 'MANUAL'),
    ('star.f (white) star', 'fr', 'Étoile F (blanche)', 'MANUAL'),
    ('star.f (white super giant) star', 'fr', 'Étoile F (supergéante blanche)', 'MANUAL'),
    ('star.g (white-yellow) star', 'fr', 'Étoile G (blanc-jaune)', 'MANUAL'),
    ('star.g (white-yellow super giant) star', 'fr', 'Étoile G (supergéante blanc-jaune)', 'MANUAL'),
    ('star.k (yellow-orange) star', 'fr', 'Étoile K (jaune-orange)', 'MANUAL'),
    ('star.k (yellow-orange giant) star', 'fr', 'Étoile K (géante jaune-orange)', 'MANUAL'),
    ('star.m (red dwarf) star', 'fr', 'Étoile M (naine rouge)', 'MANUAL'),
    ('star.m (red giant) star', 'fr', 'Étoile M (géante rouge)', 'MANUAL'),
    ('star.m (red super giant) star', 'fr', 'Étoile M (supergéante rouge)', 'MANUAL'),
    ('star.l (brown dwarf) star', 'fr', 'Étoile L (naine brune)', 'MANUAL'),
    ('star.t (brown dwarf) star', 'fr', 'Étoile T (naine brune)', 'MANUAL'),
    ('star.y (brown dwarf) star', 'fr', 'Étoile Y (naine brune)', 'MANUAL'),
    ('star.t tauri star', 'fr', 'Étoile T Tauri', 'MANUAL'),
    ('star.herbig ae/be star', 'fr', 'Étoile Herbig Ae/Be', 'MANUAL'),
    ('star.c star', 'fr', 'Étoile C', 'MANUAL'),
    ('star.cj star', 'fr', 'Étoile CJ', 'MANUAL'),
    ('star.cn star', 'fr', 'Étoile CN', 'MANUAL'),
    ('star.ms-type star', 'fr', 'Étoile MS', 'MANUAL'),
    ('star.s-type star', 'fr', 'Étoile S', 'MANUAL'),
    ('star.wolf-rayet star', 'fr', 'Wolf-Rayet', 'MANUAL'),
    ('star.wolf-rayet c star', 'fr', 'Wolf-Rayet C', 'MANUAL'),
    ('star.wolf-rayet n star', 'fr', 'Wolf-Rayet N', 'MANUAL'),
    ('star.wolf-rayet nc star', 'fr', 'Wolf-Rayet NC', 'MANUAL'),
    ('star.wolf-rayet o star', 'fr', 'Wolf-Rayet O', 'MANUAL'),
    ('star.white dwarf (d) star', 'fr', 'Naine blanche (D)', 'MANUAL'),
    ('star.white dwarf (da) star', 'fr', 'Naine blanche (DA)', 'MANUAL'),
    ('star.white dwarf (dab) star', 'fr', 'Naine blanche (DAB)', 'MANUAL'),
    ('star.white dwarf (dav) star', 'fr', 'Naine blanche (DAV)', 'MANUAL'),
    ('star.white dwarf (daz) star', 'fr', 'Naine blanche (DAZ)', 'MANUAL'),
    ('star.white dwarf (db) star', 'fr', 'Naine blanche (DB)', 'MANUAL'),
    ('star.white dwarf (dbv) star', 'fr', 'Naine blanche (DBV)', 'MANUAL'),
    ('star.white dwarf (dbz) star', 'fr', 'Naine blanche (DBZ)', 'MANUAL'),
    ('star.white dwarf (dc) star', 'fr', 'Naine blanche (DC)', 'MANUAL'),
    ('star.white dwarf (dcv) star', 'fr', 'Naine blanche (DCV)', 'MANUAL'),
    ('star.white dwarf (dq) star', 'fr', 'Naine blanche (DQ)', 'MANUAL'),
    ('star.neutron star', 'fr', 'Étoile à neutrons', 'MANUAL'),
    ('star.black hole', 'fr', 'Trou noir', 'MANUAL'),
    ('star.supermassive black hole', 'fr', 'Trou noir supermassif', 'MANUAL'),
    -- Atmosphères
    ('atmosphere.ammonia', 'fr', 'Ammoniac', 'MANUAL'),
    ('atmosphere.ammonia and oxygen', 'fr', 'Ammoniac et oxygène', 'MANUAL'),
    ('atmosphere.argon', 'fr', 'Argon', 'MANUAL'),
    ('atmosphere.carbon dioxide', 'fr', 'Dioxyde de carbone', 'MANUAL'),
    ('atmosphere.helium', 'fr', 'Hélium', 'MANUAL'),
    ('atmosphere.metallic vapour', 'fr', 'Vapeur métallique', 'MANUAL'),
    ('atmosphere.methane', 'fr', 'Méthane', 'MANUAL'),
    ('atmosphere.neon', 'fr', 'Néon', 'MANUAL'),
    ('atmosphere.nitrogen', 'fr', 'Azote', 'MANUAL'),
    ('atmosphere.no atmosphere', 'fr', 'Aucune atmosphère', 'MANUAL'),
    ('atmosphere.oxygen', 'fr', 'Oxygène', 'MANUAL'),
    ('atmosphere.silicate vapour', 'fr', 'Vapeur de silicate', 'MANUAL'),
    ('atmosphere.suitable for water-based life', 'fr', 'Propice à la vie aquatique', 'MANUAL'),
    ('atmosphere.sulphur dioxide', 'fr', 'Dioxyde de soufre', 'MANUAL'),
    ('atmosphere.water', 'fr', 'Eau', 'MANUAL'),
    -- Densité d'une atmosphère
    ('atmosphere_density.thin', 'fr', 'fine', 'MANUAL'),
    ('atmosphere_density.thick', 'fr', 'épaisse', 'MANUAL'),
    ('atmosphere_density.hot', 'fr', 'chaude', 'MANUAL'),
    ('atmosphere_density.hot thin', 'fr', 'chaude et fine', 'MANUAL'),
    ('atmosphere_density.hot thick', 'fr', 'chaude et épaisse', 'MANUAL'),
    -- Volcanisme
    ('volcanism.no volcanism', 'fr', 'Aucun volcanisme', 'MANUAL'),
    ('volcanism.water geysers', 'fr', 'Geysers d''eau', 'MANUAL'),
    ('volcanism.carbon dioxide geysers', 'fr', 'Geysers de dioxyde de carbone', 'MANUAL'),
    ('volcanism.silicate vapour geysers', 'fr', 'Geysers de vapeur de silicate', 'MANUAL'),
    ('volcanism.water magma', 'fr', 'Magma d''eau', 'MANUAL'),
    ('volcanism.ammonia magma', 'fr', 'Magma d''ammoniac', 'MANUAL'),
    ('volcanism.methane magma', 'fr', 'Magma de méthane', 'MANUAL'),
    ('volcanism.nitrogen magma', 'fr', 'Magma d''azote', 'MANUAL'),
    ('volcanism.rocky magma', 'fr', 'Magma rocheux', 'MANUAL'),
    ('volcanism.metallic magma', 'fr', 'Magma métallique', 'MANUAL'),
    -- Allégeances
    ('allegiance.empire', 'fr', 'Empire', 'MANUAL'),
    ('allegiance.federation', 'fr', 'Fédération', 'MANUAL'),
    ('allegiance.alliance', 'fr', 'Alliance', 'MANUAL'),
    ('allegiance.independent', 'fr', 'Indépendant', 'MANUAL'),
    ('allegiance.pilots federation', 'fr', 'Fédération des pilotes', 'MANUAL'),
    ('allegiance.guardian', 'fr', 'Gardiens', 'MANUAL'),
    ('allegiance.thargoid', 'fr', 'Thargoïdes', 'MANUAL'),
    -- États de faction
    ('faction_state.none', 'fr', 'Aucun état', 'MANUAL'),
    ('faction_state.boom', 'fr', 'Essor', 'MANUAL'),
    ('faction_state.expansion', 'fr', 'Expansion', 'MANUAL'),
    ('faction_state.investment', 'fr', 'Investissement', 'MANUAL'),
    ('faction_state.war', 'fr', 'Guerre', 'MANUAL'),
    ('faction_state.civil war', 'fr', 'Guerre civile', 'MANUAL'),
    ('faction_state.civil unrest', 'fr', 'Troubles civils', 'MANUAL'),
    ('faction_state.civil liberty', 'fr', 'Libertés civiles', 'MANUAL'),
    ('faction_state.election', 'fr', 'Élection', 'MANUAL'),
    ('faction_state.outbreak', 'fr', 'Épidémie', 'MANUAL'),
    ('faction_state.famine', 'fr', 'Famine', 'MANUAL'),
    ('faction_state.bust', 'fr', 'Récession', 'MANUAL'),
    ('faction_state.lockdown', 'fr', 'Confinement', 'MANUAL'),
    ('faction_state.retreat', 'fr', 'Retraite', 'MANUAL'),
    ('faction_state.public holiday', 'fr', 'Jour férié', 'MANUAL'),
    ('faction_state.pirate attack', 'fr', 'Attaque de pirates', 'MANUAL'),
    ('faction_state.terrorist attack', 'fr', 'Attaque terroriste', 'MANUAL'),
    ('faction_state.infrastructure failure', 'fr', 'Panne d''infrastructure', 'MANUAL'),
    ('faction_state.natural disaster', 'fr', 'Catastrophe naturelle', 'MANUAL'),
    ('faction_state.drought', 'fr', 'Sécheresse', 'MANUAL'),
    ('faction_state.blight', 'fr', 'Maladie des cultures', 'MANUAL'),
    -- Gouvernements
    ('government.anarchy', 'fr', 'Anarchie', 'MANUAL'),
    ('government.communism', 'fr', 'Communisme', 'MANUAL'),
    ('government.confederacy', 'fr', 'Confédération', 'MANUAL'),
    ('government.cooperative', 'fr', 'Coopérative', 'MANUAL'),
    ('government.corporate', 'fr', 'Entreprise', 'MANUAL'),
    ('government.democracy', 'fr', 'Démocratie', 'MANUAL'),
    ('government.dictatorship', 'fr', 'Dictature', 'MANUAL'),
    ('government.feudal', 'fr', 'Féodal', 'MANUAL'),
    ('government.patronage', 'fr', 'Patronage', 'MANUAL'),
    ('government.prison colony', 'fr', 'Colonie pénitentiaire', 'MANUAL'),
    ('government.theocracy', 'fr', 'Théocratie', 'MANUAL'),
    ('government.none', 'fr', 'Aucun', 'MANUAL'),
    -- Économies
    ('economy.agriculture', 'fr', 'Agriculture', 'MANUAL'),
    ('economy.colony', 'fr', 'Colonie', 'MANUAL'),
    ('economy.extraction', 'fr', 'Extraction', 'MANUAL'),
    ('economy.high tech', 'fr', 'Haute technologie', 'MANUAL'),
    ('economy.industrial', 'fr', 'Industrie', 'MANUAL'),
    ('economy.military', 'fr', 'Militaire', 'MANUAL'),
    ('economy.refinery', 'fr', 'Raffinerie', 'MANUAL'),
    ('economy.service', 'fr', 'Services', 'MANUAL'),
    ('economy.terraforming', 'fr', 'Terraformation', 'MANUAL'),
    ('economy.tourism', 'fr', 'Tourisme', 'MANUAL'),
    ('economy.none', 'fr', 'Aucune', 'MANUAL'),
    -- Sécurité
    ('security.high', 'fr', 'Élevée', 'MANUAL'),
    ('security.medium', 'fr', 'Moyenne', 'MANUAL'),
    ('security.low', 'fr', 'Faible', 'MANUAL'),
    ('security.anarchy', 'fr', 'Anarchie', 'MANUAL'),
    -- Vaisseaux : même nom dans toutes les langues
    ('ship.adder', 'en', 'Adder', 'MANUAL'),
    ('ship.anaconda', 'en', 'Anaconda', 'MANUAL'),
    ('ship.anacondamkii', 'en', 'Anaconda Mk II', 'MANUAL'),
    ('ship.asp', 'en', 'Asp Explorer', 'MANUAL'),
    ('ship.asp_scout', 'en', 'Asp Scout', 'MANUAL'),
    ('ship.belugaliner', 'en', 'Beluga Liner', 'MANUAL'),
    ('ship.cobramkiii', 'en', 'Cobra Mk III', 'MANUAL'),
    ('ship.cobramkiv', 'en', 'Cobra Mk IV', 'MANUAL'),
    ('ship.cobramkv', 'en', 'Cobra Mk V', 'MANUAL'),
    ('ship.corsair', 'en', 'Corsair', 'MANUAL'),
    ('ship.cutter', 'en', 'Imperial Cutter', 'MANUAL'),
    ('ship.diamondback', 'en', 'Diamondback Scout', 'MANUAL'),
    ('ship.diamondbackxl', 'en', 'Diamondback Explorer', 'MANUAL'),
    ('ship.dolphin', 'en', 'Dolphin', 'MANUAL'),
    ('ship.eagle', 'en', 'Eagle', 'MANUAL'),
    ('ship.empire_courier', 'en', 'Imperial Courier', 'MANUAL'),
    ('ship.empire_eagle', 'en', 'Imperial Eagle', 'MANUAL'),
    ('ship.empire_trader', 'en', 'Imperial Clipper', 'MANUAL'),
    ('ship.explorer_nx', 'en', 'Caspian Explorer', 'MANUAL'),
    ('ship.federation_corvette', 'en', 'Federal Corvette', 'MANUAL'),
    ('ship.federation_dropship', 'en', 'Federal Dropship', 'MANUAL'),
    ('ship.federation_dropship_mkii', 'en', 'Federal Assault Ship', 'MANUAL'),
    ('ship.federation_gunship', 'en', 'Federal Gunship', 'MANUAL'),
    ('ship.ferdelance', 'en', 'Fer-de-Lance', 'MANUAL'),
    ('ship.hauler', 'en', 'Hauler', 'MANUAL'),
    ('ship.independant_trader', 'en', 'Keelback', 'MANUAL'),
    ('ship.krait_light', 'en', 'Krait Phantom', 'MANUAL'),
    ('ship.krait_mkii', 'en', 'Krait Mk II', 'MANUAL'),
    ('ship.lakonminer', 'en', 'Type-11 Prospector', 'MANUAL'),
    ('ship.mamba', 'en', 'Mamba', 'MANUAL'),
    ('ship.mandalay', 'en', 'Mandalay', 'MANUAL'),
    ('ship.mediumsmuggler01', 'en', 'Copperhead', 'MANUAL'),
    ('ship.mediumtransport01', 'en', 'Lynx Highliner', 'MANUAL'),
    ('ship.orca', 'en', 'Orca', 'MANUAL'),
    ('ship.panthermkii', 'en', 'Panther Clipper Mk II', 'MANUAL'),
    ('ship.python', 'en', 'Python', 'MANUAL'),
    ('ship.python_nx', 'en', 'Python Mk II', 'MANUAL'),
    ('ship.sidewinder', 'en', 'Sidewinder', 'MANUAL'),
    ('ship.smallcombat01_nx', 'en', 'Kestrel Mk II', 'MANUAL'),
    ('ship.type6', 'en', 'Type-6 Transporter', 'MANUAL'),
    ('ship.type7', 'en', 'Type-7 Transporter', 'MANUAL'),
    ('ship.type8', 'en', 'Type-8 Transporter', 'MANUAL'),
    ('ship.type9', 'en', 'Type-9 Heavy', 'MANUAL'),
    ('ship.type9_military', 'en', 'Type-10 Defender', 'MANUAL'),
    ('ship.typex', 'en', 'Alliance Chieftain', 'MANUAL'),
    ('ship.typex_2', 'en', 'Alliance Crusader', 'MANUAL'),
    ('ship.typex_3', 'en', 'Alliance Challenger', 'MANUAL'),
    ('ship.viper', 'en', 'Viper Mk III', 'MANUAL'),
    ('ship.viper_mkiv', 'en', 'Viper Mk IV', 'MANUAL'),
    ('ship.vulture', 'en', 'Vulture', 'MANUAL'),
    -- Améliorations d'ingénieur relevées en jeu : le journal ne donne que leur code. Les autres gardent leur nom anglais
    ('armour_heavyduty', 'fr', 'Blindage lourd', 'MANUAL'),
    ('shieldbooster_heavyduty', 'fr', 'Survolteur de bouclier lourd', 'MANUAL'),
    ('engine_dirty', 'fr', 'Optimisation de réacteur « détériorant »', 'MANUAL'),
    ('fsd_longrange', 'fr', 'Portée FSD améliorée', 'MANUAL'),
    ('powerdistributor_highfrequency', 'fr', 'Rapide', 'MANUAL'),
    ('powerdistributor_highcapacity', 'fr', 'À capacité accrue', 'MANUAL'),
    ('powerdistributor_priorityengines', 'fr', 'Optimisé moteur', 'MANUAL'),
    ('powerdistributor_prioritysystems', 'fr', 'Optimisé systèmes', 'MANUAL'),
    ('powerdistributor_priorityweapons', 'fr', 'Optimisé armes', 'MANUAL'),
    ('powerdistributor_shielded', 'fr', 'Protégé', 'MANUAL');
