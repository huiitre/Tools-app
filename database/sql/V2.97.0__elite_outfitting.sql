-- =========================
-- Équipement : caractéristiques des vaisseaux et des modules, et projets de vaisseaux du commandant.
-- =========================

CREATE TABLE tools_elite_dangerous.outfitting_reference (
    kind  VARCHAR(30)   NOT NULL,
    key   VARCHAR(150)  NOT NULL,
    data  JSONB         NOT NULL,

    PRIMARY KEY (kind, key),
    CONSTRAINT ck_elite_outfitting_kind CHECK (kind IN (
        'SHIPYARD', 'SHIP', 'SHIP_SLOTS', 'MODULE', 'BLUEPRINT', 'SPECIAL', 'MODIFIER_ACTION', 'MODIFICATION', 'MODULE_MODIFICATIONS'))
);

COMMENT ON TABLE  tools_elite_dangerous.outfitting_reference       IS 'Caractéristiques chiffrées des vaisseaux, modules et plans, écrites par la synchro de l''extracteur';
COMMENT ON COLUMN tools_elite_dangerous.outfitting_reference.key   IS 'Clé de la source : « adder », « internal/cr/01 », « FSD_LongRange »';
COMMENT ON COLUMN tools_elite_dangerous.outfitting_reference.data  IS 'Donnée telle que la source la publie (EDCD/coriolis-data, EDCD/FDevIDs)';

CREATE TABLE tools_elite_dangerous.ship_build (
    id            BIGSERIAL     PRIMARY KEY,
    commander_id  BIGINT        NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    name          VARCHAR(100)  NOT NULL,
    ship          VARCHAR(50)   NOT NULL,
    modules       JSONB         NOT NULL,
    created_at    TIMESTAMPTZ   NOT NULL DEFAULT now(),
    updated_at    TIMESTAMPTZ   NOT NULL DEFAULT now()
);

CREATE INDEX idx_elite_ship_build_commander ON tools_elite_dangerous.ship_build (commander_id);

COMMENT ON TABLE  tools_elite_dangerous.ship_build          IS 'Projets de vaisseaux du commandant : un vaisseau et l''équipement voulu';
COMMENT ON COLUMN tools_elite_dangerous.ship_build.ship     IS 'Symbole du vaisseau dans le journal, en minuscules (« type9 »)';
COMMENT ON COLUMN tools_elite_dangerous.ship_build.modules  IS 'Module et amélioration de chaque emplacement occupé';

ALTER TABLE tools_elite_dangerous.engineering_wishlist_line
    ADD COLUMN build_id BIGINT REFERENCES tools_elite_dangerous.ship_build (id) ON DELETE CASCADE;

COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.build_id IS 'Projet d''où vient la ligne ; NULL pour un vaisseau possédé ou une ligne hors vaisseau';
