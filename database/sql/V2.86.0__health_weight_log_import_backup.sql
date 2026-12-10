INSERT INTO tools_health.weight_log (user_id, logged_at, weight, notes)
SELECT u.id, b.logged_at, b.weight, b.notes
FROM tools_backup.health_weight_log b
JOIN tools_core.users u ON u.email = 'yanisdeluca69@gmail.com'
WHERE b.user_email = 'admin@huiitre.fr';
