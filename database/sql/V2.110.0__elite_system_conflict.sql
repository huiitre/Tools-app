-- =========================
-- Guerres et élections entre factions d'un système, relevées sur EDDN à l'arrivée d'un joueur. Dernier état seulement.
-- Une base Odyssey en jeu dans une guerre est une zone de combat : on ne peut pas s'y poser.
-- Spansh ne donne pas la base en jeu, seulement la faction en guerre : d'où station.faction_at_war.
-- =========================

CREATE TABLE tools_elite_dangerous.system_conflict (
    system_address  BIGINT       PRIMARY KEY,
    conflicts       JSONB        NOT NULL,
    observed_at     TIMESTAMPTZ  NOT NULL
);

ALTER TABLE tools_elite_dangerous.station ADD COLUMN faction_at_war BOOLEAN NOT NULL DEFAULT FALSE;

-- Le prochain import Spansh relit les stations déjà connues.
UPDATE tools_elite_dangerous.station SET details_at = NULL;

COMMENT ON TABLE  tools_elite_dangerous.system_conflict                IS 'Dernier relevé des conflits entre factions d''un système ; un système sans conflit connu n''a pas de ligne';
COMMENT ON COLUMN tools_elite_dangerous.system_conflict.system_address IS 'Identifiant du système dans le jeu (SystemAddress, id64)';
COMMENT ON COLUMN tools_elite_dangerous.system_conflict.conflicts      IS 'Liste de {"Type": "war", "Status": "active", "Factions": [...], "Stakes": ["Thyrrs Hammer"]} ; vide : conflits terminés';
COMMENT ON COLUMN tools_elite_dangerous.system_conflict.observed_at    IS 'Heure du relevé dans le jeu';
COMMENT ON COLUMN tools_elite_dangerous.station.faction_at_war         IS 'La faction de la station était en guerre au dernier relevé (details_at)';
