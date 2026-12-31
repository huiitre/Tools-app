-- Contact « Recherche et sauvetage » : c'est là que se rendent les objets récupérés d'une mission Powerplay.
-- details_at vidé : le prochain import Spansh relit les services des stations déjà connues.
UPDATE tools_elite_dangerous.station SET details_at = NULL;

COMMENT ON COLUMN tools_elite_dangerous.station.services IS 'Services suivis : Market, PowerContact, Cartographics, VistaGenomics, SearchRescue';
