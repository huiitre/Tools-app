// Valeurs proposées dans les listes : celles que Spansh accepte, telles qu'il les écrit, avec leur libellé français.

const PLANET_LABELS: Record<string, string> = {
  'High metal content world': 'Haute teneur en métaux',
  'Metal-rich body': 'Riche en métaux',
  'Rocky body': 'Rocheux',
  'Rocky Ice world': 'Roche et glace',
  'Icy body': 'Glacé',
  'Earth-like world': 'Type Terre',
  'Water world': 'Monde aquatique',
  'Ammonia world': "Monde d'ammoniac",
  'Water giant': "Géante d'eau",
  'Gas giant with water-based life': 'Géante gazeuse, vie aquatique',
  'Gas giant with ammonia-based life': 'Géante gazeuse, vie ammoniaquée',
  'Class I gas giant': 'Géante gazeuse classe I',
  'Class II gas giant': 'Géante gazeuse classe II',
  'Class III gas giant': 'Géante gazeuse classe III',
  'Class IV gas giant': 'Géante gazeuse classe IV',
  'Class V gas giant': 'Géante gazeuse classe V',
  'Helium-rich gas giant': 'Géante gazeuse riche en hélium',
  'Helium gas giant': "Géante gazeuse d'hélium",
}

const STAR_LABELS: Record<string, string> = {
  'O (Blue-White) Star': 'Étoile O (bleu-blanc)',
  'B (Blue-White) Star': 'Étoile B (bleu-blanc)',
  'B (Blue-White super giant) Star': 'Étoile B (supergéante bleu-blanc)',
  'A (Blue-White) Star': 'Étoile A (bleu-blanc)',
  'A (Blue-White super giant) Star': 'Étoile A (supergéante bleu-blanc)',
  'F (White) Star': 'Étoile F (blanche)',
  'F (White super giant) Star': 'Étoile F (supergéante blanche)',
  'G (White-Yellow) Star': 'Étoile G (blanc-jaune)',
  'G (White-Yellow super giant) Star': 'Étoile G (supergéante blanc-jaune)',
  'K (Yellow-Orange) Star': 'Étoile K (jaune-orange)',
  'K (Yellow-Orange giant) Star': 'Étoile K (géante jaune-orange)',
  'M (Red dwarf) Star': 'Étoile M (naine rouge)',
  'M (Red giant) Star': 'Étoile M (géante rouge)',
  'M (Red super giant) Star': 'Étoile M (supergéante rouge)',
  'L (Brown dwarf) Star': 'Étoile L (naine brune)',
  'T (Brown dwarf) Star': 'Étoile T (naine brune)',
  'Y (Brown dwarf) Star': 'Étoile Y (naine brune)',
  'T Tauri Star': 'Étoile T Tauri',
  'Herbig Ae/Be Star': 'Étoile Herbig Ae/Be',
  'C Star': 'Étoile C',
  'CJ Star': 'Étoile CJ',
  'CN Star': 'Étoile CN',
  'MS-type Star': 'Étoile MS',
  'S-type Star': 'Étoile S',
  'Wolf-Rayet Star': 'Wolf-Rayet',
  'Wolf-Rayet C Star': 'Wolf-Rayet C',
  'Wolf-Rayet N Star': 'Wolf-Rayet N',
  'Wolf-Rayet NC Star': 'Wolf-Rayet NC',
  'Wolf-Rayet O Star': 'Wolf-Rayet O',
  'White Dwarf (D) Star': 'Naine blanche (D)',
  'White Dwarf (DA) Star': 'Naine blanche (DA)',
  'White Dwarf (DAB) Star': 'Naine blanche (DAB)',
  'White Dwarf (DAV) Star': 'Naine blanche (DAV)',
  'White Dwarf (DAZ) Star': 'Naine blanche (DAZ)',
  'White Dwarf (DB) Star': 'Naine blanche (DB)',
  'White Dwarf (DBV) Star': 'Naine blanche (DBV)',
  'White Dwarf (DBZ) Star': 'Naine blanche (DBZ)',
  'White Dwarf (DC) Star': 'Naine blanche (DC)',
  'White Dwarf (DCV) Star': 'Naine blanche (DCV)',
  'White Dwarf (DQ) Star': 'Naine blanche (DQ)',
  'Neutron Star': 'Étoile à neutrons',
  'Black Hole': 'Trou noir',
  'Supermassive Black Hole': 'Trou noir supermassif',
}

const GAS_LABELS: Record<string, string> = {
  Ammonia: 'Ammoniac',
  'Ammonia and Oxygen': 'Ammoniac et oxygène',
  Argon: 'Argon',
  'Carbon dioxide': 'Dioxyde de carbone',
  Helium: 'Hélium',
  'Metallic vapour': 'Vapeur métallique',
  Methane: 'Méthane',
  Neon: 'Néon',
  Nitrogen: 'Azote',
  'No atmosphere': 'Aucune atmosphère',
  Oxygen: 'Oxygène',
  'Silicate vapour': 'Vapeur de silicate',
  'Suitable for water-based life': 'Propice à la vie aquatique',
  'Sulphur dioxide': 'Dioxyde de soufre',
  Water: 'Eau',
}

const DENSITY_LABELS: Record<string, string> = {
  thin: 'fine',
  thick: 'épaisse',
  hot: 'chaude',
  'hot thin': 'chaude et fine',
  'hot thick': 'chaude et épaisse',
}

const VOLCANISM_LABELS: Record<string, string> = {
  'No volcanism': 'Aucun volcanisme',
  'Water Geysers': "Geysers d'eau",
  'Carbon Dioxide Geysers': 'Geysers de dioxyde de carbone',
  'Silicate Vapour Geysers': 'Geysers de vapeur de silicate',
  'Water Magma': "Magma d'eau",
  'Ammonia Magma': "Magma d'ammoniac",
  'Methane Magma': 'Magma de méthane',
  'Nitrogen Magma': "Magma d'azote",
  'Rocky Magma': 'Magma rocheux',
  'Metallic Magma': 'Magma métallique',
}

export const SUBTYPES: string[] = [...Object.keys(PLANET_LABELS), ...Object.keys(STAR_LABELS)]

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
  return PLANET_LABELS[subtype] ?? STAR_LABELS[subtype] ?? subtype
}

// « Hot thick Argon-rich » → « Riche en argon (chaude et épaisse) » ; un gaz inconnu garde son nom d'origine.
export function atmosphereLabel(atmosphere: string): string {
  const [, density, name] = /^((?:hot )?(?:thin|thick)|hot)? ?(.+)$/i.exec(atmosphere) ?? []
  if (!name) return atmosphere
  const rich = name.endsWith('-rich')
  const gas = GAS_LABELS[rich ? name.slice(0, -'-rich'.length) : name]
  if (!gas) return atmosphere
  const label = rich ? `Riche en ${gas.toLowerCase()}` : gas
  return density ? `${label} (${DENSITY_LABELS[density.toLowerCase()]})` : label
}

export function volcanismLabel(volcanism: string): string {
  const [, strength, name] = /^(Minor|Major)? ?(.+)$/.exec(volcanism) ?? []
  const label = VOLCANISM_LABELS[name]
  if (!label) return volcanism
  return strength ? `${label}, ${strength === 'Minor' ? 'faible' : 'fort'}` : label
}
