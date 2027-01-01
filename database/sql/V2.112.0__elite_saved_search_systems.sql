-- =========================
-- Recherche Elite : les recherches de systèmes s'enregistrent aussi.
-- =========================

ALTER TABLE tools_elite_dangerous.saved_search DROP CONSTRAINT ck_elite_saved_search_type;
ALTER TABLE tools_elite_dangerous.saved_search ADD CONSTRAINT ck_elite_saved_search_type CHECK (type IN ('BODIES', 'SYSTEMS'));

COMMENT ON COLUMN tools_elite_dangerous.saved_search.type IS 'Ce qui est cherché : BODIES, corps célestes ; SYSTEMS, systèmes';
