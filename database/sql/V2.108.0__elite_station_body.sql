-- Astre d'une base au sol, donné par l'import Spansh seulement : le message d'amarrage d'EDDN ne le dit pas.
ALTER TABLE tools_elite_dangerous.station ADD COLUMN body_name TEXT;

COMMENT ON COLUMN tools_elite_dangerous.station.body_name IS 'Astre de la station, lu chez Spansh ; NULL : inconnu ou en orbite libre';
