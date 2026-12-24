-- =========================
-- Ingénierie : recettes voulues hors modules de vaisseau (à pied, synthèse, courtiers en technologie).
-- =========================

CREATE TABLE tools_elite_dangerous.engineering_craft_wish (
    id            BIGSERIAL     PRIMARY KEY,
    commander_id  BIGINT        NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    kind          VARCHAR(30)   NOT NULL,
    target        VARCHAR(100)  NOT NULL,
    name          VARCHAR(255)  NOT NULL,
    grade         SMALLINT,
    quantity      SMALLINT      NOT NULL,

    CONSTRAINT uq_elite_craft_wish UNIQUE NULLS NOT DISTINCT (commander_id, kind, target, name, grade),
    CONSTRAINT ck_elite_craft_wish_kind CHECK (kind IN (
        'SUIT_WEAPON_UPGRADE', 'ON_FOOT_MODIFICATION', 'SYNTHESIS', 'TECHNOLOGY_BROKER')),
    CONSTRAINT ck_elite_craft_wish_quantity CHECK (quantity > 0)
);

COMMENT ON TABLE  tools_elite_dangerous.engineering_craft_wish          IS 'Recettes voulues par le commandant hors modules de vaisseau, avec leur quantité';
COMMENT ON COLUMN tools_elite_dangerous.engineering_craft_wish.kind     IS 'recipe.kind ; avec target, name et grade, clé naturelle de la recette (pas de clé étrangère : la synchro peut recréer une recette)';
COMMENT ON COLUMN tools_elite_dangerous.engineering_craft_wish.grade    IS 'recipe.grade : 2 à 5 pour une combinaison ou une arme, 1 à 3 pour une synthèse, NULL sinon';
