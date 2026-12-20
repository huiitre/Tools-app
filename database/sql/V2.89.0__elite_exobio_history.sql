-- =========================
-- Historique d'exobiologie d'Elite Dangerous, envoyé par Tools (Electron) depuis le journal du jeu.
-- Prélèvements, ventes et morts sont indépendants : une vente ne dit ni le système ni la planète, elle n'est donc pas
-- reliée aux prélèvements. Rien n'est jamais supprimé ; chaque envoi peut être rejoué (clé unique, ON CONFLICT).
-- Chaque ligne pointe vers son commandant : son nom n'est écrit qu'à un seul endroit.
-- =========================

CREATE TABLE tools_elite_dangerous.commander (
    id          BIGSERIAL    PRIMARY KEY,
    user_id     BIGINT       NOT NULL REFERENCES tools_core.users (id) ON DELETE CASCADE,
    fid         VARCHAR(32)  NOT NULL,
    name        VARCHAR(255) NOT NULL,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT uq_elite_commander_user_fid UNIQUE (user_id, fid)
);

COMMENT ON TABLE  tools_elite_dangerous.commander      IS 'Commandant Elite Dangerous joué par un utilisateur de Tools (événement Commander du journal)';
COMMENT ON COLUMN tools_elite_dangerous.commander.fid  IS 'Identifiant Frontier du commandant, unique et stable';
COMMENT ON COLUMN tools_elite_dangerous.commander.name IS 'Nom actuel du commandant, mis à jour à chaque envoi';

CREATE TABLE tools_elite_dangerous.exobio_sample (
    id              BIGSERIAL    PRIMARY KEY,
    commander_id    BIGINT       NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    sampled_at      TIMESTAMPTZ  NOT NULL,
    scan_type       VARCHAR(16)  NOT NULL,
    genus_symbol    VARCHAR(255) NOT NULL,
    species_symbol  VARCHAR(255) NOT NULL,
    species_name    VARCHAR(255) NOT NULL,
    variant_symbol  VARCHAR(255) NOT NULL,
    variant_name    VARCHAR(255) NOT NULL,
    system_address  BIGINT       NOT NULL,
    system_name     VARCHAR(255),
    body_id         INT          NOT NULL,
    body_name       VARCHAR(255),
    expected_value  BIGINT       NOT NULL,
    bonus_expected  BOOLEAN      NOT NULL,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT uq_elite_exobio_sample UNIQUE (commander_id, sampled_at, scan_type, system_address, body_id, species_symbol),
    CONSTRAINT ck_elite_exobio_sample_scan_type CHECK (scan_type IN ('Log', 'Sample', 'Analyse')),
    CONSTRAINT ck_elite_exobio_sample_expected_value CHECK (expected_value >= 0)
);

CREATE INDEX idx_elite_exobio_sample_commander_sampled_at ON tools_elite_dangerous.exobio_sample (commander_id, sampled_at);

COMMENT ON TABLE  tools_elite_dangerous.exobio_sample                IS 'Prélèvement d''exobiologie (ScanOrganic du journal) : Log, Sample ou Analyse';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.sampled_at     IS 'Horodatage du ScanOrganic dans le journal';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.species_name   IS 'Nom de l''espèce (anglais si connue de Tools, sinon libellé du jeu)';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.variant_name   IS 'Libellé de la variante dans la langue du jeu';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.system_name    IS 'Nom du système, absent si Tools ne le connaissait pas au moment du prélèvement';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.body_id        IS 'Numéro de l''astre dans le système (Body du ScanOrganic)';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.body_name      IS 'Nom de l''astre, absent s''il n''avait pas été scanné';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.expected_value IS 'Valeur de base attendue de l''espèce, sans le bonus';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sample.bonus_expected IS 'Bonus ×5 de première découverte attendu';

CREATE TABLE tools_elite_dangerous.exobio_sale (
    id              BIGSERIAL    PRIMARY KEY,
    commander_id    BIGINT       NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    sold_at         TIMESTAMPTZ  NOT NULL,
    market_id       BIGINT       NOT NULL,
    station_name    VARCHAR(255),
    line_index      INT          NOT NULL,
    genus_symbol    VARCHAR(255) NOT NULL,
    species_symbol  VARCHAR(255) NOT NULL,
    species_name    VARCHAR(255) NOT NULL,
    variant_symbol  VARCHAR(255) NOT NULL,
    variant_name    VARCHAR(255) NOT NULL,
    value           BIGINT       NOT NULL,
    bonus           BIGINT       NOT NULL,
    created_at      TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT uq_elite_exobio_sale UNIQUE (commander_id, sold_at, market_id, line_index),
    CONSTRAINT ck_elite_exobio_sale_amounts CHECK (value >= 0 AND bonus >= 0)
);

CREATE INDEX idx_elite_exobio_sale_commander_sold_at ON tools_elite_dangerous.exobio_sale (commander_id, sold_at);

COMMENT ON TABLE  tools_elite_dangerous.exobio_sale            IS 'Espèce vendue (une ligne de BioData d''un SellOrganicData), montants réels';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sale.line_index IS 'Position de la ligne dans la vente : une vente peut contenir deux fois la même espèce';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sale.value      IS 'Valeur payée, sans le bonus';
COMMENT ON COLUMN tools_elite_dangerous.exobio_sale.bonus      IS 'Bonus de première découverte payé (0 si aucun)';

CREATE TABLE tools_elite_dangerous.exobio_death (
    id                   BIGSERIAL    PRIMARY KEY,
    commander_id         BIGINT       NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    died_at              TIMESTAMPTZ  NOT NULL,
    lost_count           INT          NOT NULL,
    lost_expected_value  BIGINT       NOT NULL,
    created_at           TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT uq_elite_exobio_death UNIQUE (commander_id, died_at),
    CONSTRAINT ck_elite_exobio_death_lost CHECK (lost_count >= 0 AND lost_expected_value >= 0)
);

COMMENT ON TABLE  tools_elite_dangerous.exobio_death                     IS 'Mort du commandant (Died) et analyses non vendues perdues à ce moment';
COMMENT ON COLUMN tools_elite_dangerous.exobio_death.lost_expected_value IS 'Montant attendu des analyses perdues, bonus ×5 attendu compris';
