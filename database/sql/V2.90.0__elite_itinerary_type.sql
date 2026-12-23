-- =========================
-- Type d'un itinéraire planifié : dit ce que contient chaque étape (planètes, trajet, commerce, ingénieurs).
-- Itinéraires existants : exobiologie si une planète a ses espèces connues ou n'a pas de type (itinéraire touristique
-- issu d'une recherche de corps), exploration sinon. Leur avancement ne change pas.
-- =========================
ALTER TABLE tools_elite_dangerous.itinerary ADD COLUMN type VARCHAR(20) NOT NULL DEFAULT 'exploration';

UPDATE tools_elite_dangerous.itinerary
SET type = 'exobiology'
WHERE jsonb_path_exists(route_data, '$.result[*].bodies[*] ? (@.subtype == "" || @.landmarks[*].subtype != "")');

ALTER TABLE tools_elite_dangerous.itinerary ALTER COLUMN type DROP DEFAULT;

ALTER TABLE tools_elite_dangerous.itinerary
    ADD CONSTRAINT ck_itinerary_type CHECK (type IN ('exploration', 'exobiology', 'travel', 'trade', 'engineers'));

COMMENT ON COLUMN tools_elite_dangerous.itinerary.type IS 'Type d''itinéraire : exploration, exobiology, travel, trade ou engineers';
