-- =========================
-- Ingénierie : codes du journal des recettes de vaisseau, et wishlist d'améliorations du commandant.
-- =========================

ALTER TABLE tools_elite_dangerous.recipe ADD COLUMN journal_codes TEXT[] NOT NULL DEFAULT '{}';

COMMENT ON COLUMN tools_elite_dangerous.recipe.journal_codes IS 'Codes du journal (Loadout : BlueprintName, ExperimentalEffect, en minuscules) des plans et expérimentaux de vaisseau ; écrits par la synchro (EDDiscovery)';

CREATE TABLE tools_elite_dangerous.engineering_wishlist_line (
    id            BIGSERIAL     PRIMARY KEY,
    commander_id  BIGINT        NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    ship_id       INTEGER,
    slot          VARCHAR(50),
    module        VARCHAR(100),
    target        VARCHAR(100)  NOT NULL,
    blueprint     VARCHAR(255),
    rolls         SMALLINT[]    NOT NULL,
    experimental  VARCHAR(255),
    created_at    TIMESTAMPTZ   NOT NULL DEFAULT now(),

    CONSTRAINT ck_elite_wishlist_rolls CHECK (cardinality(rolls) = 5 AND 0 <= ALL (rolls)),
    CONSTRAINT ck_elite_wishlist_content CHECK (blueprint IS NOT NULL OR experimental IS NOT NULL)
);

CREATE INDEX ix_elite_wishlist_commander ON tools_elite_dangerous.engineering_wishlist_line (commander_id);

COMMENT ON TABLE  tools_elite_dangerous.engineering_wishlist_line              IS 'Améliorations voulues par le commandant : plan, essais par grade, expérimental';
COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.ship_id      IS 'ShipID du journal ; NULL pour un plan choisi hors vaisseau. Pas de clé étrangère : la ligne survit à la vente du vaisseau';
COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.module       IS 'Symbole du module visé au moment de l''ajout';
COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.target       IS 'Type de module des recettes (recipe.target, « Frame Shift Drive »)';
COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.blueprint    IS 'Nom du plan (recipe.name, kind SHIP_BLUEPRINT) ; NULL pour un expérimental seul';
COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.rolls        IS 'Essais voulus pour les grades 1 à 5 (0 = grade non voulu)';
COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.experimental IS 'Nom de l''expérimental (recipe.name, kind SHIP_EXPERIMENTAL)';
