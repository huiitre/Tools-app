import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { setGameTexts } from '@/modules/EliteDangerous/gameTexts/gameText'

// Textes du jeu saisis dans la migration, comme au lancement de Tools : les tests de libellés vérifient donc ceux de la base.
const sql = readFileSync(resolve(__dirname, '../../database/sql/V2.113.0__elite_game_text.sql'), 'utf8')
const rows = [...sql.matchAll(/^ +\('((?:[^']|'')+)', '\w\w', '((?:[^']|'')+)', 'MANUAL'\)/gm)]
setGameTexts(Object.fromEntries(rows.map(row => [row[1].replace(/''/g, "'"), row[2].replace(/''/g, "'")])))
