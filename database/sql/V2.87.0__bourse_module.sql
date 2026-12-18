-- Module Bourse : import de l'historique d'un compte titres (PEA, CTO), cours quotidiens des
-- instruments suivis, comparaison avec les livrets réglementés et prévisions.
--
-- Référentiel partagé : instruments, cours, livrets et leurs taux.
-- Données personnelles : comptes, correspondances de libellés, imports et opérations, toujours
-- rattachés à un utilisateur. Les montants d'une opération sont chiffrés par l'API (AES-GCM),
-- aucun calcul n'est donc possible en SQL.

CREATE SCHEMA IF NOT EXISTS tools_bourse;

COMMENT ON SCHEMA tools_bourse IS 'Schéma du module Bourse : comptes titres, opérations importées, cours et livrets';

INSERT INTO tools_core.module (code, name, description, is_active)
VALUES ('bourse', 'Bourse', 'Suivi d''un compte titres : rendement, comparaison avec les livrets, prévisions.', TRUE);

-- =========================
-- RÉFÉRENTIEL PARTAGÉ
-- =========================

CREATE TABLE tools_bourse.instrument (
    id          BIGSERIAL PRIMARY KEY,
    isin        VARCHAR(12)  NOT NULL,
    ticker      VARCHAR(32)  NOT NULL,
    name        VARCHAR(255) NOT NULL,
    currency    VARCHAR(3)   NOT NULL,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT uq_bourse_instrument_isin UNIQUE (isin)
);

COMMENT ON TABLE tools_bourse.instrument IS 'Titre coté (ETF, action), enregistré une seule fois quel que soit le nombre d''utilisateurs qui le suivent';
COMMENT ON COLUMN tools_bourse.instrument.ticker IS 'Symbole chez la source de cours (ex. WPEA.PA)';

CREATE TABLE tools_bourse.instrument_price (
    instrument_id BIGINT        NOT NULL REFERENCES tools_bourse.instrument (id) ON DELETE CASCADE,
    price_date    DATE          NOT NULL,
    close         NUMERIC(18,6) NOT NULL,

    CONSTRAINT pk_bourse_instrument_price PRIMARY KEY (instrument_id, price_date),
    CONSTRAINT ck_bourse_instrument_price_close CHECK (close > 0)
);

COMMENT ON TABLE tools_bourse.instrument_price IS 'Cours de clôture quotidien, alimenté par la tâche planifiée de l''API';

CREATE TABLE tools_bourse.savings_product (
    id    BIGSERIAL PRIMARY KEY,
    code  VARCHAR(32)  NOT NULL,
    name  VARCHAR(100) NOT NULL,

    CONSTRAINT uq_bourse_savings_product_code UNIQUE (code)
);

COMMENT ON TABLE tools_bourse.savings_product IS 'Livret réglementé servant de point de comparaison';

CREATE TABLE tools_bourse.savings_rate (
    product_id      BIGINT       NOT NULL REFERENCES tools_bourse.savings_product (id) ON DELETE CASCADE,
    effective_from  DATE         NOT NULL,
    rate            NUMERIC(6,4) NOT NULL,

    CONSTRAINT pk_bourse_savings_rate PRIMARY KEY (product_id, effective_from),
    CONSTRAINT ck_bourse_savings_rate_rate CHECK (rate >= 0)
);

COMMENT ON TABLE tools_bourse.savings_rate IS 'Taux annuel d''un livret à partir d''une date, jusqu''au taux suivant';
COMMENT ON COLUMN tools_bourse.savings_rate.rate IS 'Taux en pourcentage (1.7000 = 1,7 %)';

-- Taux officiels depuis le 1er février 2020. Livret A et LDDS ont toujours le même taux.
INSERT INTO tools_bourse.savings_product (code, name) VALUES
    ('LIVRET_A', 'Livret A'),
    ('LDDS', 'LDDS'),
    ('LEP', 'LEP');

INSERT INTO tools_bourse.savings_rate (product_id, effective_from, rate)
SELECT p.id, r.effective_from, r.rate
FROM tools_bourse.savings_product p
JOIN (VALUES
    (DATE '2020-02-01', 0.50),
    (DATE '2022-02-01', 1.00),
    (DATE '2022-08-01', 2.00),
    (DATE '2023-02-01', 3.00),
    (DATE '2025-02-01', 2.40),
    (DATE '2025-08-01', 1.70),
    (DATE '2026-02-01', 1.50),
    (DATE '2026-08-01', 1.70)
) AS r (effective_from, rate) ON TRUE
WHERE p.code IN ('LIVRET_A', 'LDDS');

INSERT INTO tools_bourse.savings_rate (product_id, effective_from, rate)
SELECT p.id, r.effective_from, r.rate
FROM tools_bourse.savings_product p
JOIN (VALUES
    (DATE '2020-02-01', 1.00),
    (DATE '2022-02-01', 2.20),
    (DATE '2022-08-01', 4.60),
    (DATE '2023-02-01', 6.10),
    (DATE '2023-08-01', 6.00),
    (DATE '2024-02-01', 5.00),
    (DATE '2024-08-01', 4.00),
    (DATE '2025-02-01', 3.50),
    (DATE '2025-08-01', 2.70),
    (DATE '2026-02-01', 2.50)
) AS r (effective_from, rate) ON TRUE
WHERE p.code = 'LEP';

-- =========================
-- DONNÉES PAR UTILISATEUR
-- =========================

CREATE TABLE tools_bourse.user_instrument (
    user_id        BIGINT      NOT NULL REFERENCES tools_core.users (id) ON DELETE CASCADE,
    instrument_id  BIGINT      NOT NULL REFERENCES tools_bourse.instrument (id) ON DELETE CASCADE,
    created_at     TIMESTAMPTZ NOT NULL DEFAULT now(),

    CONSTRAINT pk_bourse_user_instrument PRIMARY KEY (user_id, instrument_id)
);

COMMENT ON TABLE tools_bourse.user_instrument IS 'Instruments suivis par un utilisateur : détenus ou à comparer';

CREATE TABLE tools_bourse.account (
    id          BIGSERIAL PRIMARY KEY,
    user_id     BIGINT       NOT NULL REFERENCES tools_core.users (id) ON DELETE CASCADE,
    broker      VARCHAR(32)  NOT NULL,
    kind        VARCHAR(16)  NOT NULL,
    label       VARCHAR(100) NOT NULL,
    opened_on   DATE         NOT NULL,
    created_at  TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT ck_bourse_account_kind CHECK (kind IN ('PEA', 'CTO'))
);

CREATE INDEX idx_bourse_account_user_id ON tools_bourse.account (user_id);

COMMENT ON TABLE tools_bourse.account IS 'Compte titres d''un utilisateur. Le numéro de compte n''est jamais stocké';
COMMENT ON COLUMN tools_bourse.account.broker IS 'Courtier, détermine le lecteur d''import (ex. FORTUNEO)';
COMMENT ON COLUMN tools_bourse.account.opened_on IS 'Date d''ouverture : point de départ des 5 ans du PEA';

CREATE TABLE tools_bourse.label_mapping (
    user_id        BIGINT       NOT NULL REFERENCES tools_core.users (id) ON DELETE CASCADE,
    broker         VARCHAR(32)  NOT NULL,
    label          VARCHAR(255) NOT NULL,
    instrument_id  BIGINT       NOT NULL REFERENCES tools_bourse.instrument (id) ON DELETE CASCADE,

    CONSTRAINT pk_bourse_label_mapping PRIMARY KEY (user_id, broker, label)
);

COMMENT ON TABLE tools_bourse.label_mapping IS 'Libellé d''un titre chez un courtier → instrument. Saisi une fois, réutilisé à chaque import';

CREATE TABLE tools_bourse.import (
    id           BIGSERIAL PRIMARY KEY,
    account_id   BIGINT      NOT NULL REFERENCES tools_bourse.account (id) ON DELETE CASCADE,
    imported_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    period_from  DATE        NOT NULL,
    period_to    DATE        NOT NULL,
    lines_read   INT         NOT NULL,
    lines_added  INT         NOT NULL
);

CREATE INDEX idx_bourse_import_account_id ON tools_bourse.import (account_id);

COMMENT ON TABLE tools_bourse.import IS 'Trace d''un import. Ni le fichier ni son nom (qui porte le numéro de compte) ne sont conservés';

CREATE TABLE tools_bourse.operation (
    id                 BIGSERIAL PRIMARY KEY,
    account_id         BIGINT      NOT NULL REFERENCES tools_bourse.account (id) ON DELETE CASCADE,
    import_id          BIGINT      NOT NULL REFERENCES tools_bourse.import (id) ON DELETE CASCADE,
    instrument_id      BIGINT      NOT NULL REFERENCES tools_bourse.instrument (id),
    type               VARCHAR(8)  NOT NULL,
    operation_date     DATE        NOT NULL,
    encrypted_amounts  TEXT        NOT NULL,
    encryption_iv      VARCHAR(32) NOT NULL,
    fingerprint        VARCHAR(64) NOT NULL,

    CONSTRAINT ck_bourse_operation_type CHECK (type IN ('BUY', 'SELL')),
    CONSTRAINT uq_bourse_operation_fingerprint UNIQUE (account_id, fingerprint)
);

CREATE INDEX idx_bourse_operation_account_date ON tools_bourse.operation (account_id, operation_date);

COMMENT ON TABLE tools_bourse.operation IS 'Opération sur titre importée d''un relevé de courtier';
COMMENT ON COLUMN tools_bourse.operation.encrypted_amounts IS 'Quantité, prix, brut, courtage et net, chiffrés ensemble (AES-GCM, clé serveur)';
COMMENT ON COLUMN tools_bourse.operation.fingerprint IS 'HMAC de la ligne et de son rang parmi les lignes identiques du jour : un réimport ne crée pas de doublon';

CREATE TABLE tools_bourse.monthly_contribution (
    user_id            BIGINT      NOT NULL REFERENCES tools_core.users (id) ON DELETE CASCADE,
    instrument_id      BIGINT      NOT NULL REFERENCES tools_bourse.instrument (id) ON DELETE CASCADE,
    encrypted_amount   TEXT        NOT NULL,
    encryption_iv      VARCHAR(32) NOT NULL,

    CONSTRAINT pk_bourse_monthly_contribution PRIMARY KEY (user_id, instrument_id)
);

COMMENT ON TABLE tools_bourse.monthly_contribution IS 'Versement mensuel prévu par un utilisateur sur un instrument, repris par la prévision';
COMMENT ON COLUMN tools_bourse.monthly_contribution.encrypted_amount IS 'Montant mensuel en euros, chiffré (AES-GCM, clé serveur)';
