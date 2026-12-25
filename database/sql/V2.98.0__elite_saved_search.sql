-- =========================
-- Recherche Elite : recherches enregistrées, celles d'un utilisateur et celles du système, visibles par tous.
-- =========================

CREATE TABLE tools_elite_dangerous.saved_search (
    id          BIGSERIAL     PRIMARY KEY,
    user_id     BIGINT        REFERENCES tools_core.users (id) ON DELETE CASCADE,
    code        VARCHAR(50)   UNIQUE,
    name        VARCHAR(100)  NOT NULL,
    type        VARCHAR(30)   NOT NULL,
    criteria    JSONB         NOT NULL,
    created_at  TIMESTAMPTZ   NOT NULL DEFAULT now(),
    updated_at  TIMESTAMPTZ   NOT NULL DEFAULT now(),

    CONSTRAINT ck_elite_saved_search_type CHECK (type IN ('BODIES')),
    CONSTRAINT ck_elite_saved_search_code CHECK ((user_id IS NULL) = (code IS NOT NULL))
);

CREATE INDEX idx_elite_saved_search_user ON tools_elite_dangerous.saved_search (user_id);

COMMENT ON TABLE  tools_elite_dangerous.saved_search           IS 'Recherches enregistrées dans la galaxie';
COMMENT ON COLUMN tools_elite_dangerous.saved_search.user_id   IS 'Propriétaire ; NULL pour une recherche système, visible par tous';
COMMENT ON COLUMN tools_elite_dangerous.saved_search.code      IS 'Recherche système seulement : nom fixe utilisé par les boutons du site (« stratum »)';
COMMENT ON COLUMN tools_elite_dangerous.saved_search.type      IS 'Ce qui est cherché : BODIES, corps célestes';
COMMENT ON COLUMN tools_elite_dangerous.saved_search.criteria  IS 'Critères de la recherche, selon son type';

-- Filtre mesuré le 24/12/2026 sur 367 planètes : Stratum Tectonicas prédit sur 84 % de celles qui restent.
INSERT INTO tools_elite_dangerous.saved_search (code, name, type, criteria)
VALUES ('stratum', 'Exobiologie Stratum', 'BODIES', '{
    "radius": 400,
    "subtypes": ["High metal content world"],
    "atmospheres": ["Thin Ammonia", "Thin Carbon dioxide", "Thin Sulphur dioxide"],
    "volcanismTypes": [],
    "temperature": {"min": 165, "max": 200},
    "gravity": {"min": null, "max": 0.4},
    "distanceToArrival": {"min": null, "max": 300000},
    "pressure": {"min": null, "max": null},
    "minBiologicalSignals": null,
    "minMappingValue": null,
    "updatedBefore": "2021-05-19"
}');
