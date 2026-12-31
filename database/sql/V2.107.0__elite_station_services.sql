-- =========================
-- Aide aux missions Powerplay : services utiles des stations et systèmes en anarchie, où certaines tâches sont impossibles.
-- Les deux se remplissent avec les nouveaux relevés EDDN et le prochain import Spansh.
-- =========================

ALTER TABLE tools_elite_dangerous.station ADD COLUMN services TEXT[] NOT NULL DEFAULT '{}';
ALTER TABLE tools_elite_dangerous.system_powerplay ADD COLUMN anarchy BOOLEAN;

-- details_at vidé et heure reculée d'une microseconde : le prochain import complète les lignes déjà connues au lieu de les ignorer.
UPDATE tools_elite_dangerous.station
SET details_at = NULL, services = CASE WHEN market_at IS NULL THEN '{}'::text[] ELSE ARRAY['Market'] END;
UPDATE tools_elite_dangerous.system_powerplay SET observed_at = observed_at - INTERVAL '1 microsecond';

COMMENT ON TABLE  tools_elite_dangerous.station                  IS 'Stations qui ont un marché ou un service suivi, relevées sur EDDN, fleet carriers exclus';
COMMENT ON COLUMN tools_elite_dangerous.station.services         IS 'Services suivis : Market, PowerContact, Cartographics, VistaGenomics';
COMMENT ON COLUMN tools_elite_dangerous.system_powerplay.anarchy IS 'Gouvernement anarchique ; NULL : pas encore relevé';
