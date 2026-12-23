-- =========================
-- Ingénieurs d'Elite Dangerous : position et conditions, publiées par l'extracteur (engineers.json).
-- fdev_id = EngineerID du journal (EngineerProgress, EngineerCraft) ; x, y, z = coordonnées galactiques du système.
-- =========================

ALTER TABLE tools_elite_dangerous.engineer
    ADD COLUMN fdev_id          BIGINT,
    ADD COLUMN system           VARCHAR(100),
    ADD COLUMN system_address   BIGINT,
    ADD COLUMN market_id        BIGINT,
    ADD COLUMN base             VARCHAR(100),
    ADD COLUMN body             VARCHAR(50),
    ADD COLUMN x                DOUBLE PRECISION,
    ADD COLUMN y                DOUBLE PRECISION,
    ADD COLUMN z                DOUBLE PRECISION,
    ADD COLUMN discovery        TEXT,
    ADD COLUMN meeting          TEXT,
    ADD COLUMN unlock           TEXT,
    ADD COLUMN reputation       TEXT,
    ADD COLUMN permit_required  BOOLEAN,
    ADD COLUMN odyssey          BOOLEAN,
    ADD CONSTRAINT uq_elite_engineer_fdev_id UNIQUE (fdev_id);

COMMENT ON COLUMN tools_elite_dangerous.engineer.fdev_id         IS 'EngineerID du journal (FDevIDs engineers.csv) ; NULL pour un ingénieur absent de FDevIDs';
COMMENT ON COLUMN tools_elite_dangerous.engineer.system          IS 'Système de l''atelier';
COMMENT ON COLUMN tools_elite_dangerous.engineer.x               IS 'Coordonnées galactiques du système (al), avec y et z';
COMMENT ON COLUMN tools_elite_dangerous.engineer.discovery       IS 'Comment apprendre son existence (« From Elvira Martuuk (grade 3-4). »)';
COMMENT ON COLUMN tools_elite_dangerous.engineer.meeting         IS 'Condition pour être invité';
COMMENT ON COLUMN tools_elite_dangerous.engineer.unlock          IS 'Ce qu''il faut fournir pour le débloquer';
COMMENT ON COLUMN tools_elite_dangerous.engineer.reputation      IS 'Comment gagner de la réputation chez lui';
COMMENT ON COLUMN tools_elite_dangerous.engineer.permit_required IS 'Vrai si son système demande un permis';
COMMENT ON COLUMN tools_elite_dangerous.engineer.odyssey         IS 'Vrai pour un ingénieur à pied (Odyssey)';
