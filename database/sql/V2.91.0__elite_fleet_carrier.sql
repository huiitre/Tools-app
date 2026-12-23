-- =========================
-- Fleet carrier d'Elite Dangerous : dernier état connu, envoyé par Tools (Electron) depuis le journal du jeu.
-- Un carrier par commandant (règle du jeu). Chaque relevé (banque, tritium, position…) porte sa propre date dans son
-- JSON : un poste en retard n'écrase jamais un relevé plus récent.
-- L'itinéraire suivi est jetable : une simple colonne, vidée à l'annulation ou à l'arrivée.
-- =========================

CREATE TABLE tools_elite_dangerous.fleet_carrier (
    id            BIGSERIAL    PRIMARY KEY,
    commander_id  BIGINT       NOT NULL REFERENCES tools_elite_dangerous.commander (id) ON DELETE CASCADE,
    carrier_id    BIGINT       NOT NULL,
    callsign      VARCHAR(16),
    name          VARCHAR(255),
    finance       JSONB,
    fuel          JSONB,
    status        JSONB,
    position      JSONB,
    ships         JSONB,
    jump          JSONB,
    route         JSONB,
    created_at    TIMESTAMPTZ  NOT NULL DEFAULT now(),
    updated_at    TIMESTAMPTZ  NOT NULL DEFAULT now(),

    CONSTRAINT uq_elite_fleet_carrier_commander UNIQUE (commander_id)
);

COMMENT ON TABLE  tools_elite_dangerous.fleet_carrier            IS 'Fleet carrier d''un commandant : dernier état connu et itinéraire en cours';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.carrier_id IS 'Identifiant du carrier dans le jeu (CarrierID, aussi son MarketID)';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.callsign   IS 'Indicatif du carrier (« ABC-123 »)';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.finance    IS 'Banque : solde, solde disponible, date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.fuel       IS 'Réservoir de tritium : tonnes, estimé ou non, date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.status     IS 'Services, soute, portée et accès, date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.position   IS 'Système où se trouve le carrier, coordonnées si connues, date d''arrivée';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.ships      IS 'Vaisseaux rangés à bord, date du relevé';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.jump       IS 'Dernier saut programmé : destination, heure de départ, annulé ou non';
COMMENT ON COLUMN tools_elite_dangerous.fleet_carrier.route      IS 'Itinéraire suivi (export Spansh converti) et étape atteinte ; NULL sans itinéraire';
