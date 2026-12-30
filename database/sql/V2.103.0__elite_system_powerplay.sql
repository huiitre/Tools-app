-- =========================
-- Powerplay des systèmes d'Elite Dangerous, relevé en direct sur EDDN (données partagées par les joueurs).
-- system_powerplay : dernier état connu, une ligne par système. system_powerplay_daily : un relevé par système et par jour
-- (UTC), le dernier reçu dans la journée ; les plus vieux sont supprimés par l'API (elite.powerplayRetentionDays).
-- Un message plus ancien que la ligne ne l'écrase jamais : observed_at est l'heure du jeu, pas celle de réception.
-- =========================

CREATE TABLE tools_elite_dangerous.system_powerplay (
    system_address     BIGINT           PRIMARY KEY,
    name               TEXT             NOT NULL,
    x                  DOUBLE PRECISION NOT NULL,
    y                  DOUBLE PRECISION NOT NULL,
    z                  DOUBLE PRECISION NOT NULL,
    state              TEXT,
    controlling_power  TEXT,
    powers             TEXT[]           NOT NULL,
    control_progress   DOUBLE PRECISION,
    reinforcement      BIGINT,
    undermining        BIGINT,
    conflict_progress  JSONB,
    observed_at        TIMESTAMPTZ      NOT NULL
);

CREATE TABLE tools_elite_dangerous.system_powerplay_daily (
    system_address     BIGINT           NOT NULL REFERENCES tools_elite_dangerous.system_powerplay (system_address) ON DELETE CASCADE,
    day                DATE             NOT NULL,
    state              TEXT,
    controlling_power  TEXT,
    powers             TEXT[]           NOT NULL,
    control_progress   DOUBLE PRECISION,
    reinforcement      BIGINT,
    undermining        BIGINT,
    conflict_progress  JSONB,
    observed_at        TIMESTAMPTZ      NOT NULL,

    PRIMARY KEY (system_address, day)
);

CREATE INDEX idx_elite_system_powerplay_daily_day ON tools_elite_dangerous.system_powerplay_daily (day);

COMMENT ON TABLE  tools_elite_dangerous.system_powerplay                   IS 'Dernier état Powerplay connu de chaque système, relevé sur EDDN';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.system_address    IS 'Identifiant du système dans le jeu (SystemAddress, id64)';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.state             IS 'Unoccupied, Exploited, Fortified ou Stronghold ; NULL : le système n''a plus de Powerplay';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.controlling_power IS 'Puissance qui contrôle le système ; NULL s''il est inoccupé';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.powers            IS 'Puissances présentes, celle qui contrôle comprise';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.control_progress  IS 'Progression dans l''état actuel, telle que donnée par le jeu (0,24 = 24 %) ; peut sortir de 0 à 1';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.reinforcement     IS 'Points de renforcement du cycle en cours';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.undermining       IS 'Points de sabotage du cycle en cours';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.conflict_progress IS 'Système inoccupé et disputé : progression par Puissance, {"Yuri Grom": 0.3}';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.observed_at       IS 'Heure du relevé dans le jeu';
COMMENT ON TABLE  tools_elite_dangerous.system_powerplay_daily             IS 'Un relevé Powerplay par système et par jour UTC, le dernier de la journée ; mêmes colonnes que system_powerplay';
