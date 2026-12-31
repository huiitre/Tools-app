-- =========================
-- Wishlist d'ingénierie : essais calculés selon le rang chez l'ingénieur, sauf sur une ligne réglée à la main.
-- =========================

ALTER TABLE tools_elite_dangerous.engineering_wishlist_line ADD COLUMN manual_rolls BOOLEAN NOT NULL DEFAULT FALSE;

-- Une ligne qui n'a plus les essais proposés jusqu'ici (1, 2, 3, 4, 5) a été réglée à la main : elle le reste.
UPDATE tools_elite_dangerous.engineering_wishlist_line
SET manual_rolls = TRUE
WHERE EXISTS (SELECT 1 FROM generate_series(1, 5) AS grade WHERE rolls[grade] NOT IN (0, grade));

COMMENT ON COLUMN tools_elite_dangerous.engineering_wishlist_line.manual_rolls IS 'Essais réglés à la main ; FALSE : calculés à la lecture selon le rang chez l''ingénieur, rolls ne dit alors que les grades voulus (non nuls)';
