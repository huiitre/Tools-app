import type { SystemBody } from '@/modules/EliteDangerous/system/types/system.types'

// Astres rangés sous l'étoile (ou le couple d'étoiles) autour de laquelle ils tournent, comme la carte du système.
export interface BodyGroup {
  // Lettres de l'étoile : « A », « B », « AB » ; vide pour l'étoile unique d'un système.
  key: string
  star: SystemBody | null
  bodies: GroupedBody[]
}

export interface GroupedBody {
  body: SystemBody
  // 0 : planète, 1 : lune, 2 : lune de lune.
  depth: number
}

export function groupBodies(bodies: SystemBody[]): BodyGroup[] {
  const groups = new Map<string, BodyGroup>()
  const groupOf = (key: string): BodyGroup => {
    let group = groups.get(key)
    if (!group) {
      group = { key, star: null, bodies: [] }
      groups.set(key, group)
    }
    return group
  }

  const mainStar = bodies.find(body => body.kind === 'star')
  const mainStarKey = mainStar ? starKey(mainStar) : ''
  for (const body of bodies) {
    const tokens = body.shortName.split(' ').filter(token => token !== '')
    const hasStarLetters = tokens.length > 0 && /^[A-Z]+$/.test(tokens[0])
    if (body.kind === 'star' && (tokens.length <= 1 || !hasStarLetters)) {
      groupOf(starKey(body)).star = body
      continue
    }
    const key = hasStarLetters ? tokens[0] : mainStarKey
    const depth = Math.max(0, tokens.length - (hasStarLetters ? 2 : 1))
    groupOf(key).bodies.push({ body, depth })
  }
  // Chaque planète suivie de ses lunes : « 1 », « 1 a », « 1 b », « 2 »…
  for (const group of groups.values()) group.bodies.sort((a, b) => compareNames(a.body.shortName, b.body.shortName))
  return [...groups.values()]
}

// Étoile unique : le jeu lui donne le nom du système (« Eafots CW-E d11-8 »), pas de lettre.
function starKey(star: SystemBody): string {
  return /^[A-Z]+$/.test(star.shortName) ? star.shortName : ''
}

function compareNames(a: string, b: string): number {
  const left = a.split(' ')
  const right = b.split(' ')
  for (let i = 0; i < Math.min(left.length, right.length); i++) {
    const order = left[i].localeCompare(right[i], 'fr', { numeric: true })
    if (order !== 0) return order
  }
  return left.length - right.length
}
