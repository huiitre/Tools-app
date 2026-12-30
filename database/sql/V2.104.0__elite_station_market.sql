-- =========================
-- Marchés des stations d'Elite Dangerous, relevés en direct sur EDDN (données partagées par les joueurs).
-- Dernier état seulement, sans historique. Les fleet carriers ne sont pas enregistrés : ils se déplacent.
-- Le message de marché ne donne ni position ni type : ils viennent des messages d'amarrage, d'où deux dates.
-- =========================

CREATE TABLE tools_elite_dangerous.station (
    market_id       BIGINT           PRIMARY KEY,
    name            TEXT             NOT NULL,
    system_name     TEXT             NOT NULL,
    system_address  BIGINT,
    x               DOUBLE PRECISION,
    y               DOUBLE PRECISION,
    z               DOUBLE PRECISION,
    type            TEXT,
    distance_ls     DOUBLE PRECISION,
    small_pads      INTEGER,
    medium_pads     INTEGER,
    large_pads      INTEGER,
    details_at      TIMESTAMPTZ,
    market_at       TIMESTAMPTZ
);

-- symbol : celui de tools_elite_dangerous.item, sans clé étrangère. Une marchandise ajoutée par une mise à jour du jeu
-- arrive ici avant d'être dans les données de référence ; une clé ferait refuser tout le marché.
CREATE TABLE tools_elite_dangerous.station_commodity (
    market_id   BIGINT  NOT NULL REFERENCES tools_elite_dangerous.station (market_id) ON DELETE CASCADE,
    symbol      TEXT    NOT NULL,
    buy_price   INTEGER NOT NULL,
    sell_price  INTEGER NOT NULL,
    stock       INTEGER NOT NULL,
    demand      INTEGER NOT NULL,

    PRIMARY KEY (market_id, symbol)
);

CREATE INDEX idx_elite_station_commodity_symbol ON tools_elite_dangerous.station_commodity (symbol);

COMMENT ON TABLE  tools_elite_dangerous.station                IS 'Stations qui ont un marché, relevées sur EDDN, fleet carriers exclus';
COMMENT ON COLUMN tools_elite_dangerous.station.market_id      IS 'Identifiant de la station dans le jeu (MarketID)';
COMMENT ON COLUMN tools_elite_dangerous.station.system_address IS 'Identifiant du système (SystemAddress) ; NULL tant qu''aucun amarrage n''a été reçu, comme la position et le type';
COMMENT ON COLUMN tools_elite_dangerous.station.type           IS 'StationType du journal : Coriolis, Outpost, CraterPort, SpaceConstructionDepot…';
COMMENT ON COLUMN tools_elite_dangerous.station.distance_ls    IS 'Distance à l''étoile d''arrivée, en secondes-lumière';
COMMENT ON COLUMN tools_elite_dangerous.station.details_at     IS 'Heure en jeu du dernier amarrage reçu';
COMMENT ON COLUMN tools_elite_dangerous.station.market_at      IS 'Heure en jeu du dernier marché reçu';
COMMENT ON TABLE  tools_elite_dangerous.station_commodity            IS 'Marchandises échangées par une station : une ligne si elle en a en stock ou en demande';
COMMENT ON COLUMN tools_elite_dangerous.station_commodity.symbol     IS 'Symbole de la marchandise, en minuscules, comme tools_elite_dangerous.item.symbol';
COMMENT ON COLUMN tools_elite_dangerous.station_commodity.buy_price  IS 'Prix payé par le joueur pour acheter';
COMMENT ON COLUMN tools_elite_dangerous.station_commodity.sell_price IS 'Prix reçu par le joueur pour vendre';
