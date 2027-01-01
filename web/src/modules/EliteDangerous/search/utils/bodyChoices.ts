import { listText } from '@/modules/EliteDangerous/gameTexts/gameText'

// Valeurs proposées dans les listes : celles que Spansh accepte, telles qu'il les écrit.

const PLANETS: string[] = [
  'High metal content world', 'Metal-rich body', 'Rocky body', 'Rocky Ice world', 'Icy body', 'Earth-like world', 'Water world',
  'Ammonia world', 'Water giant', 'Gas giant with water-based life', 'Gas giant with ammonia-based life', 'Class I gas giant',
  'Class II gas giant', 'Class III gas giant', 'Class IV gas giant', 'Class V gas giant', 'Helium-rich gas giant', 'Helium gas giant',
]

const STARS: string[] = [
  'O (Blue-White) Star', 'B (Blue-White) Star', 'B (Blue-White super giant) Star', 'A (Blue-White) Star', 'A (Blue-White super giant) Star',
  'F (White) Star', 'F (White super giant) Star', 'G (White-Yellow) Star', 'G (White-Yellow super giant) Star', 'K (Yellow-Orange) Star',
  'K (Yellow-Orange giant) Star', 'M (Red dwarf) Star', 'M (Red giant) Star', 'M (Red super giant) Star', 'L (Brown dwarf) Star',
  'T (Brown dwarf) Star', 'Y (Brown dwarf) Star', 'T Tauri Star', 'Herbig Ae/Be Star', 'C Star', 'CJ Star', 'CN Star', 'MS-type Star',
  'S-type Star', 'Wolf-Rayet Star', 'Wolf-Rayet C Star', 'Wolf-Rayet N Star', 'Wolf-Rayet NC Star', 'Wolf-Rayet O Star',
  'White Dwarf (D) Star', 'White Dwarf (DA) Star', 'White Dwarf (DAB) Star', 'White Dwarf (DAV) Star', 'White Dwarf (DAZ) Star',
  'White Dwarf (DB) Star', 'White Dwarf (DBV) Star', 'White Dwarf (DBZ) Star', 'White Dwarf (DC) Star', 'White Dwarf (DCV) Star',
  'White Dwarf (DQ) Star', 'Neutron Star', 'Black Hole', 'Supermassive Black Hole',
]

export const SUBTYPES: string[] = [...PLANETS, ...STARS]

// Atmosphères fines d'abord : les seules où se poser et prélever.
export const ATMOSPHERES: string[] = [
  'Thin Ammonia', 'Thin Ammonia and Oxygen', 'Thin Ammonia-rich', 'Thin Argon', 'Thin Argon-rich', 'Thin Carbon dioxide',
  'Thin Carbon dioxide-rich', 'Thin Helium', 'Thin Methane', 'Thin Methane-rich', 'Thin Neon', 'Thin Neon-rich', 'Thin Nitrogen',
  'Thin Oxygen', 'Thin Sulphur dioxide', 'Thin Water', 'Thin Water-rich', 'No atmosphere',
  'Hot thin Carbon dioxide', 'Hot thin Metallic vapour', 'Hot thin Silicate vapour', 'Hot thin Sulphur dioxide',
  'Ammonia', 'Ammonia and Oxygen', 'Ammonia-rich', 'Argon', 'Argon-rich', 'Carbon dioxide', 'Carbon dioxide-rich', 'Helium', 'Methane',
  'Methane-rich', 'Neon-rich', 'Nitrogen', 'Oxygen', 'Suitable for water-based life', 'Sulphur dioxide', 'Water', 'Water-rich',
  'Hot Argon', 'Hot Argon-rich', 'Hot Carbon dioxide', 'Hot Carbon dioxide-rich', 'Hot Metallic vapour', 'Hot Silicate vapour',
  'Hot Sulphur dioxide', 'Hot Water', 'Hot Water-rich',
  'Thick Ammonia', 'Thick Ammonia and Oxygen', 'Thick Ammonia-rich', 'Thick Argon', 'Thick Argon-rich', 'Thick Carbon dioxide',
  'Thick Carbon dioxide-rich', 'Thick Helium', 'Thick Methane', 'Thick Methane-rich', 'Thick Nitrogen', 'Thick No atmosphere',
  'Thick Suitable for water-based life', 'Thick Sulphur dioxide', 'Thick Water', 'Thick Water-rich',
  'Hot thick Ammonia', 'Hot thick Ammonia-rich', 'Hot thick Argon', 'Hot thick Argon-rich', 'Hot thick Carbon dioxide',
  'Hot thick Carbon dioxide-rich', 'Hot thick Metallic vapour', 'Hot thick Methane', 'Hot thick Methane-rich', 'Hot thick Nitrogen',
  'Hot thick Silicate vapour', 'Hot thick Sulphur dioxide', 'Hot thick Water', 'Hot thick Water-rich',
]

export const VOLCANISM_TYPES: string[] = [
  'No volcanism', 'Water Geysers', 'Minor Water Geysers', 'Major Water Geysers', 'Carbon Dioxide Geysers', 'Minor Carbon Dioxide Geysers',
  'Major Carbon Dioxide Geysers', 'Silicate Vapour Geysers', 'Minor Silicate Vapour Geysers', 'Major Silicate Vapour Geysers',
  'Water Magma', 'Minor Water Magma', 'Major Water Magma', 'Minor Ammonia Magma', 'Minor Methane Magma', 'Minor Nitrogen Magma',
  'Rocky Magma', 'Minor Rocky Magma', 'Major Rocky Magma', 'Metallic Magma', 'Minor Metallic Magma', 'Major Metallic Magma',
]

export function subtypeLabel(subtype: string): string {
  return listText(STARS.includes(subtype) ? 'star' : 'planet', subtype)
}

// « Hot thick Argon-rich » → « Riche en argon (chaude et épaisse) » ; un gaz inconnu garde son nom d'origine.
export function atmosphereLabel(atmosphere: string): string {
  const [, density, name] = /^((?:hot )?(?:thin|thick)|hot)? ?(.+)$/i.exec(atmosphere) ?? []
  if (!name) return atmosphere
  const rich = name.endsWith('-rich')
  const gas = listText('atmosphere', rich ? name.slice(0, -'-rich'.length) : name)
  const label = rich ? `Riche en ${gas.toLowerCase()}` : gas
  return density ? `${label} (${listText('atmosphere_density', density)})` : label
}

export function volcanismLabel(volcanism: string): string {
  const [, strength, name] = /^(Minor|Major)? ?(.+)$/.exec(volcanism) ?? []
  if (!name) return volcanism
  const label = listText('volcanism', name)
  return strength ? `${label}, ${strength === 'Minor' ? 'faible' : 'fort'}` : label
}
