-- =========================
-- Imports de la galaxie habitée depuis Spansh (Powerplay et marchés), lancés par un administrateur d'Elite.
-- Une ligne par import. L'avancement est gardé en mémoire par l'API : la ligne n'est complétée qu'à la fin. Une ligne encore
-- RUNNING alors que l'API n'importe rien est un import interrompu par un redémarrage.
-- =========================

CREATE TABLE tools_elite_dangerous.spansh_import (
    id               BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    started_at       TIMESTAMPTZ      NOT NULL,
    started_by       BIGINT           REFERENCES tools_core.users (id) ON DELETE SET NULL,
    max_age_days     INTEGER          NOT NULL,
    status           TEXT             NOT NULL,
    finished_at      TIMESTAMPTZ,
    progress         DOUBLE PRECISION NOT NULL DEFAULT 0,
    powerplay_saved  BIGINT           NOT NULL DEFAULT 0,
    markets_saved    BIGINT           NOT NULL DEFAULT 0,
    skipped          BIGINT           NOT NULL DEFAULT 0
);

COMMENT ON TABLE  tools_elite_dangerous.spansh_import                 IS 'Imports Powerplay et marchés depuis Spansh, une ligne par import';
COMMENT ON COLUMN tools_elite_dangerous.spansh_import.max_age_days    IS 'Relevés plus vieux que ce nombre de jours ignorés ; 0 : tout importer';
COMMENT ON COLUMN tools_elite_dangerous.spansh_import.status          IS 'RUNNING, COMPLETED, CANCELLED, INTERRUPTED (redémarrage de l''API) ou FAILED';
COMMENT ON COLUMN tools_elite_dangerous.spansh_import.progress        IS 'Part du fichier lue, de 0 à 1';
COMMENT ON COLUMN tools_elite_dangerous.spansh_import.skipped         IS 'Relevés ignorés : trop vieux, ou pas plus récents que ceux en base';
