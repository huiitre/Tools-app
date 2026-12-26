-- =========================
-- Todolist : une liste peut être liée à un module, qui l'affiche alors dans son en-tête.
-- =========================

ALTER TABLE tools_todolist.todolist ADD COLUMN module_code VARCHAR(50);

COMMENT ON COLUMN tools_todolist.todolist.module_code IS 'Code du module lié (tools_core.module.code), sans clé étrangère ; NULL si la liste n''est liée à aucun';
