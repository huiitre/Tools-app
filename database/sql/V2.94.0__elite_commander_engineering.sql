-- =========================
-- État d'ingénierie d'un commandant, envoyé par Tools (Electron) depuis le journal du jeu.
-- Un relevé par colonne JSONB, remplacé en entier ; chacun porte sa date (At) : un poste en retard n'écrase rien.
-- =========================

CREATE TABLE tools_elite_dangerous.commander_engineering (
    commander_id  BIGINT       PRIMARY KEY REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    materials     JSONB,
    ship_locker   JSONB,
    cargo         JSONB,
    engineers     JSONB,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_at    TIMESTAMPTZ  NOT NULL DEFAULT now()
);

COMMENT ON TABLE  tools_elite_dangerous.commander_engineering             IS 'État d''ingénierie d''un commandant : stocks et rangs chez les ingénieurs';
COMMENT ON COLUMN tools_elite_dangerous.commander_engineering.materials   IS 'Matériaux bruts, manufacturés et encodés (symbole, quantité), date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.commander_engineering.ship_locker IS 'Casier Odyssey : objets, composants, consommables, données, date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.commander_engineering.cargo       IS 'Soute du vaisseau piloté, date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.commander_engineering.engineers   IS 'Ingénieurs : EngineerID, état (Known, Invited, Unlocked…), rang, date du relevé';

CREATE TABLE tools_elite_dangerous.commander_ship (
    commander_id  BIGINT        NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    ship_id       INTEGER       NOT NULL,
    type          VARCHAR(50)   NOT NULL,
    name          VARCHAR(100),
    ident         VARCHAR(20),
    modules       JSONB,
    observed_at   TIMESTAMPTZ   NOT NULL,

    CONSTRAINT pk_elite_commander_ship PRIMARY KEY (commander_id, ship_id)
);

COMMENT ON TABLE  tools_elite_dangerous.commander_ship             IS 'Vaisseaux d''un commandant et leur dernier équipement connu (Loadout)';
COMMENT ON COLUMN tools_elite_dangerous.commander_ship.ship_id     IS 'ShipID du journal, propre au commandant';
COMMENT ON COLUMN tools_elite_dangerous.commander_ship.type        IS 'Symbole du modèle (« explorer_nx »)';
COMMENT ON COLUMN tools_elite_dangerous.commander_ship.modules     IS 'Emplacements, modules et leur amélioration ; NULL si le vaisseau n''a été vu qu''au hangar';
COMMENT ON COLUMN tools_elite_dangerous.commander_ship.observed_at IS 'Date du dernier relevé de ce vaisseau';
