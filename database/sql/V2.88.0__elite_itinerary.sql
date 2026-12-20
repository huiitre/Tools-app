-- =========================
-- Road to Riches devient « Itinéraires planifiés » : la table r2r_expedition est renommée en itinerary.
-- Un renommage garde les lignes en place (avancement compris) : aucune donnée n'est copiée.
-- =========================
ALTER TABLE tools_elite_dangerous.r2r_expedition RENAME TO itinerary;

ALTER TABLE tools_elite_dangerous.itinerary RENAME CONSTRAINT r2r_expedition_pkey TO itinerary_pkey;
ALTER TABLE tools_elite_dangerous.itinerary RENAME CONSTRAINT r2r_expedition_user_id_fkey TO itinerary_user_id_fkey;
ALTER INDEX tools_elite_dangerous.idx_r2r_expedition_user_id RENAME TO idx_itinerary_user_id;

COMMENT ON TABLE  tools_elite_dangerous.itinerary                          IS 'Itinéraires planifiés importés par les utilisateurs (Spansh)';
COMMENT ON COLUMN tools_elite_dangerous.itinerary.id                       IS 'Identifiant unique de l''itinéraire';
COMMENT ON COLUMN tools_elite_dangerous.itinerary.user_id                  IS 'Utilisateur propriétaire de l''itinéraire';
COMMENT ON COLUMN tools_elite_dangerous.itinerary.name                     IS 'Nom de l''itinéraire (généré depuis le nom de fichier ou saisi manuellement)';
COMMENT ON COLUMN tools_elite_dangerous.itinerary.created_at               IS 'Date d''import de l''itinéraire';
