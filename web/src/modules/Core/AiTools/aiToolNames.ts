const LISTED_CHOICES = 25

// Mots en minuscules, sans accent ni ponctuation.
function words(text: string): string[] {
  return text.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().split(/[^a-z0-9]+/).filter(word => word !== '')
}

// Éléments désignés par un nom approché ; names : noms possibles d'un élément.
// Le nom exact l'emporte, sinon tous les mots demandés doivent y être.
export function matchByName<T>(items: T[], query: string, names: (item: T) => string[]): T[] {
  const wanted = words(query)
  if (wanted.length === 0) return []
  const exact = items.filter(item => names(item).some(name => words(name).join(' ') === wanted.join(' ')))
  if (exact.length > 0) return exact
  return items.filter(item => {
    const known = names(item).flatMap(words)
    return wanted.every(word => known.includes(word))
  })
}

// Le seul élément désigné ; zéro ou plusieurs : l'erreur cite les choix par leur premier nom, l'IA se corrige.
export function findByName<T>(items: T[], query: string, what: string, names: (item: T) => string[]): T {
  const matches = matchByName(items, query, names)
  if (matches.length === 1) return matches[0]
  const choices = [...new Set((matches.length > 0 ? matches : items).map(item => names(item)[0]))]
  const more = choices.length > LISTED_CHOICES ? ` (et ${choices.length - LISTED_CHOICES} autres)` : ''
  const problem = matches.length > 0 ? `plusieurs réponses pour « ${query} »` : `introuvable : « ${query} »`
  throw new Error(`${what} ${problem}. Choix : ${choices.slice(0, LISTED_CHOICES).join(' ; ') || 'aucun'}${more}.`)
}
