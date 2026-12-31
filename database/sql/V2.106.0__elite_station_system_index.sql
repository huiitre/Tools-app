-- Stations d'un système : lues par la page Powerplay, qui cherche où vendre dans les systèmes trouvés.
CREATE INDEX idx_elite_station_system_address ON tools_elite_dangerous.station (system_address);
