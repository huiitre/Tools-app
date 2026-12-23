-- =========================
-- Données de référence d'Elite Dangerous : objets, modules de vaisseau, ingénieurs et recettes d'ingénierie.
-- Alimentées uniquement par la synchro, depuis les fichiers de l'extracteur (tools_elite_dangerous/*.json).
-- Les noms français (name_fr) ne viennent pas de l'extracteur : la synchro ne les touche jamais.
-- =========================

CREATE TABLE tools_elite_dangerous.item (
    symbol      VARCHAR(100)  PRIMARY KEY,
    family      VARCHAR(30)   NOT NULL,
    name_en     VARCHAR(255)  NOT NULL,
    name_fr     VARCHAR(255),
    category    VARCHAR(100),
    grade       SMALLINT,
    fdev_id     BIGINT,
    origins     TEXT[]        NOT NULL DEFAULT '{}',

    CONSTRAINT ck_elite_item_family CHECK (family IN (
        'RAW_MATERIAL', 'MANUFACTURED_MATERIAL', 'ENCODED_MATERIAL', 'COMMODITY', 'RARE_COMMODITY', 'MICRO_RESOURCE')),
    CONSTRAINT ck_elite_item_grade CHECK (grade BETWEEN 1 AND 5)
);

COMMENT ON TABLE  tools_elite_dangerous.item          IS 'Objets du jeu : matériaux, marchandises, micro-ressources Odyssey';
COMMENT ON COLUMN tools_elite_dangerous.item.symbol   IS 'Symbole du journal en minuscules (Materials.Raw[].Name : « carbon »), identique dans toutes les sources';
COMMENT ON COLUMN tools_elite_dangerous.item.name_fr  IS 'Nom français appris du journal (Name_Localised), jamais écrit par la synchro';
COMMENT ON COLUMN tools_elite_dangerous.item.grade    IS '1 (très commun) à 5 (très rare) ; NULL hors matériaux';
COMMENT ON COLUMN tools_elite_dangerous.item.fdev_id  IS 'Identifiant Frontier (FDevIDs), pas unique : FDevIDs le réutilise entre familles ; NULL pour un objet absent de FDevIDs';
COMMENT ON COLUMN tools_elite_dangerous.item.origins  IS 'Où trouver l''objet, en texte libre (EDEngineer)';

CREATE TABLE tools_elite_dangerous.ship_module (
    fdev_id      BIGINT        PRIMARY KEY,
    symbol       VARCHAR(100)  NOT NULL,
    category     VARCHAR(50)   NOT NULL,
    name_en      VARCHAR(255)  NOT NULL,
    name_fr      VARCHAR(255),
    mount        VARCHAR(50),
    guidance     VARCHAR(50),
    ship         VARCHAR(100),
    class        SMALLINT,
    rating       VARCHAR(5),
    entitlement  VARCHAR(100)
);

CREATE INDEX ix_elite_ship_module_symbol ON tools_elite_dangerous.ship_module (symbol);

COMMENT ON TABLE  tools_elite_dangerous.ship_module         IS 'Modules de vaisseau (FDevIDs outfitting.csv)';
COMMENT ON COLUMN tools_elite_dangerous.ship_module.symbol  IS 'Symbole du journal en minuscules (Loadout, EngineerCraft) ; pas unique : variantes « mercgear » d''une arme';
COMMENT ON COLUMN tools_elite_dangerous.ship_module.name_fr IS 'Nom français appris du journal, jamais écrit par la synchro';

CREATE TABLE tools_elite_dangerous.engineer (
    id    BIGSERIAL     PRIMARY KEY,
    name  VARCHAR(100)  NOT NULL,

    CONSTRAINT uq_elite_engineer_name UNIQUE (name)
);

COMMENT ON TABLE tools_elite_dangerous.engineer IS 'Ingénieurs cités par les recettes';

CREATE TABLE tools_elite_dangerous.recipe (
    id      BIGSERIAL     PRIMARY KEY,
    kind    VARCHAR(30)   NOT NULL,
    target  VARCHAR(100)  NOT NULL,
    name    VARCHAR(255)  NOT NULL,
    grade   SMALLINT,

    CONSTRAINT ck_elite_recipe_kind CHECK (kind IN (
        'SHIP_BLUEPRINT', 'SHIP_EXPERIMENTAL', 'SYNTHESIS', 'TECHNOLOGY_BROKER', 'ENGINEER_UNLOCK',
        'SUIT_WEAPON_UPGRADE', 'ON_FOOT_MODIFICATION')),
    -- Sans NULLS NOT DISTINCT, deux recettes identiques sans grade passeraient la contrainte.
    CONSTRAINT uq_elite_recipe UNIQUE NULLS NOT DISTINCT (kind, target, name, grade)
);

COMMENT ON TABLE  tools_elite_dangerous.recipe        IS 'Recettes d''ingénierie, synthèse, courtiers, déblocages d''ingénieurs';
COMMENT ON COLUMN tools_elite_dangerous.recipe.target IS 'Ce que la recette modifie (« Frame Shift Drive », « Artemis ») ou l''ingénieur débloqué';
COMMENT ON COLUMN tools_elite_dangerous.recipe.grade  IS 'Grade 1 à 5 ; NULL pour les expérimentaux, déblocages et recettes sans grade';

CREATE TABLE tools_elite_dangerous.recipe_ingredient (
    recipe_id    BIGINT        NOT NULL REFERENCES tools_elite_dangerous.recipe (id) ON DELETE CASCADE,
    item_symbol  VARCHAR(100)  NOT NULL REFERENCES tools_elite_dangerous.item (symbol),
    count        INTEGER       NOT NULL,

    CONSTRAINT pk_elite_recipe_ingredient PRIMARY KEY (recipe_id, item_symbol),
    CONSTRAINT ck_elite_recipe_ingredient_count CHECK (count > 0)
);

CREATE INDEX ix_elite_recipe_ingredient_item ON tools_elite_dangerous.recipe_ingredient (item_symbol);

COMMENT ON TABLE tools_elite_dangerous.recipe_ingredient IS 'Ingrédients d''une recette et leur quantité';

CREATE TABLE tools_elite_dangerous.recipe_engineer (
    recipe_id    BIGINT  NOT NULL REFERENCES tools_elite_dangerous.recipe (id) ON DELETE CASCADE,
    engineer_id  BIGINT  NOT NULL REFERENCES tools_elite_dangerous.engineer (id) ON DELETE CASCADE,

    CONSTRAINT pk_elite_recipe_engineer PRIMARY KEY (recipe_id, engineer_id)
);

CREATE INDEX ix_elite_recipe_engineer_engineer ON tools_elite_dangerous.recipe_engineer (engineer_id);

COMMENT ON TABLE tools_elite_dangerous.recipe_engineer IS 'Ingénieurs qui proposent une recette';

CREATE TABLE tools_elite_dangerous.recipe_effect (
    recipe_id  BIGINT        NOT NULL REFERENCES tools_elite_dangerous.recipe (id) ON DELETE CASCADE,
    position   SMALLINT      NOT NULL,
    property   VARCHAR(100)  NOT NULL,
    value      VARCHAR(50)   NOT NULL,
    is_good    BOOLEAN       NOT NULL,

    CONSTRAINT pk_elite_recipe_effect PRIMARY KEY (recipe_id, position)
);

COMMENT ON TABLE  tools_elite_dangerous.recipe_effect          IS 'Effets d''une recette, dans l''ordre de la source';
COMMENT ON COLUMN tools_elite_dangerous.recipe_effect.value    IS 'Effet en texte, tel que publié (« +27% »)';
COMMENT ON COLUMN tools_elite_dangerous.recipe_effect.is_good  IS 'Vrai si l''effet améliore le module';
