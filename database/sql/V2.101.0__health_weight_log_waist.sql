ALTER TABLE tools_health.weight_log
    ADD COLUMN waist_cm NUMERIC(5,1) NULL,
    ADD CONSTRAINT weight_log_waist_cm_check CHECK (waist_cm > 0);

COMMENT ON COLUMN tools_health.weight_log.waist_cm IS
'Tour de taille en centimètres, facultatif, mesuré avec la pesée.';
