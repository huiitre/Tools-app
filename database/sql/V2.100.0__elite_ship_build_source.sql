-- =========================
-- Projets de vaisseaux : vaisseau possédé dont le projet est la copie.
-- =========================

ALTER TABLE tools_elite_dangerous.ship_build ADD COLUMN source_ship_id INTEGER;

COMMENT ON COLUMN tools_elite_dangerous.ship_build.source_ship_id IS 'Vaisseau du commandant copié (ShipID du journal), auquel le projet se compare ; NULL pour un projet parti d''un vaisseau neuf';
