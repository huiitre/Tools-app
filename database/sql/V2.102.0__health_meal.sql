CREATE TABLE tools_health.meal (
    id            BIGSERIAL PRIMARY KEY,
    user_id       BIGINT NOT NULL,
    eaten_on      DATE NOT NULL,
    moment        VARCHAR(10) NOT NULL,
    description   VARCHAR(500) NOT NULL,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT meal_moment_check CHECK (moment IN ('MIDI', 'SOIR', 'AUTRE')),
    CONSTRAINT meal_description_check CHECK (btrim(description) <> '')
);

CREATE INDEX idx_meal_user_eaten_on
    ON tools_health.meal (user_id, eaten_on);

COMMENT ON TABLE tools_health.meal IS 'Repas notés par un utilisateur, en texte libre.';
COMMENT ON COLUMN tools_health.meal.user_id IS 'Identifiant de l’utilisateur (tools_core).';
COMMENT ON COLUMN tools_health.meal.eaten_on IS 'Jour du repas, sans heure.';
COMMENT ON COLUMN tools_health.meal.moment IS 'MIDI, SOIR ou AUTRE.';
COMMENT ON COLUMN tools_health.meal.description IS 'Ce qui a été mangé, texte libre.';
