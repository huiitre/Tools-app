// Opérations de la barre d'outils, sous forme de remplacement d'une plage du texte : le composant
// l'applique avec `insertText` pour garder l'historique d'annulation (Ctrl+Z) du champ.
export interface Replacement {
  start: number
  end: number
  insert: string
  selectionStart: number
  selectionEnd: number
}

// Gras, italique, barré, code : entoure la sélection, ou l'en retire si elle l'est déjà. Les espaces
// de bord restent hors des marqueurs : « **mot ** » n'est pas du gras en Markdown, et un double-clic
// sélectionne souvent l'espace qui suit le mot.
export function toggleWrap(text: string, start: number, end: number, marker: string, placeholder: string): Replacement {
  while (start < end && /\s/.test(text[start])) start++
  while (end > start && /\s/.test(text[end - 1])) end--
  const selected = text.slice(start, end)
  const before = text.slice(start - marker.length, start)
  const after = text.slice(end, end + marker.length)

  if (selected && before === marker && after === marker) {
    const from = start - marker.length
    return { start: from, end: end + marker.length, insert: selected, selectionStart: from, selectionEnd: from + selected.length }
  }

  const inner = selected || placeholder
  return {
    start,
    end,
    insert: `${marker}${inner}${marker}`,
    selectionStart: start + marker.length,
    selectionEnd: start + marker.length + inner.length,
  }
}

// [texte](https://) avec l'adresse sélectionnée, prête à être remplacée.
export function insertLink(text: string, start: number, end: number): Replacement {
  const label = text.slice(start, end) || 'texte'
  const url = 'https://'
  const insert = `[${label}](${url})`
  const urlStart = start + label.length + 3
  return { start, end, insert, selectionStart: urlStart, selectionEnd: urlStart + url.length }
}

export type LineKind = 'bullet' | 'number' | 'task'

const LIST_PREFIX = /^(\s*)(?:[-*+] \[[ xX]\] |[-*+] |\d+[.)] )/

function prefixFor(kind: LineKind, rank: number): string {
  return kind === 'bullet' ? '- ' : kind === 'task' ? '- [ ] ' : `${rank}. `
}

function hasPrefix(line: string, kind: LineKind): boolean {
  if (kind === 'task') return /^\s*[-*+] \[[ xX]\] /.test(line)
  if (kind === 'number') return /^\s*\d+[.)] /.test(line)
  return /^\s*[-*+] (?!\[[ xX]\] )/.test(line)
}

// Puces, numéros, cases : appliqués à toutes les lignes touchées par la sélection. Si toutes les
// portent déjà, ils sont retirés ; un autre type de liste est remplacé.
export function toggleLinePrefix(text: string, start: number, end: number, kind: LineKind): Replacement {
  const lineStart = text.lastIndexOf('\n', start - 1) + 1
  const nextBreak = text.indexOf('\n', end)
  const lineEnd = nextBreak === -1 ? text.length : nextBreak
  const lines = text.slice(lineStart, lineEnd).split('\n')

  const remove = lines.every(line => hasPrefix(line, kind))
  const insert = lines
    .map((line, index) => {
      const bare = line.replace(LIST_PREFIX, '$1')
      if (remove) return bare
      const indent = bare.match(/^\s*/)![0]
      return `${indent}${prefixFor(kind, index + 1)}${bare.slice(indent.length)}`
    })
    .join('\n')

  return { start: lineStart, end: lineEnd, insert, selectionStart: lineStart + insert.length, selectionEnd: lineStart + insert.length }
}

// Entrée dans une liste : nouvelle ligne avec la même puce (numéro suivant, case vide). Sur un
// élément vide, retire la puce et sort de la liste. null hors liste : le saut de ligne normal suffit.
export function continueList(text: string, cursor: number): Replacement | null {
  const lineStart = text.lastIndexOf('\n', cursor - 1) + 1
  const line = text.slice(lineStart, cursor)
  const match = line.match(/^(\s*)([-*+] \[[ xX]\] |[-*+] |(\d+)([.)]) )(.*)$/)
  if (!match) return null

  const [, indent, marker, number, separator, content] = match
  if (!content.trim()) {
    return { start: lineStart, end: cursor, insert: '', selectionStart: lineStart, selectionEnd: lineStart }
  }

  const next = number
    ? `${Number(number) + 1}${separator} `
    : /\[[ xX]\]/.test(marker) ? `${marker[0]} [ ] ` : marker
  const insert = `\n${indent}${next}`
  return { start: cursor, end: cursor, insert, selectionStart: cursor + insert.length, selectionEnd: cursor + insert.length }
}

// Applique un remplacement à une chaîne : sert aux tests et au repli sans `insertText`.
export function apply(text: string, replacement: Replacement): string {
  return text.slice(0, replacement.start) + replacement.insert + text.slice(replacement.end)
}

const TASK_PATTERN = /^(\s*(?:[-*+]|\d+[.)])\s+)\[([ xX])\]/gm

// Coche ou décoche la case de rang `index` dans le texte source ; texte inchangé si elle n'existe pas.
export function toggleTask(text: string, index: number): string {
  let rank = 0
  return text.replace(TASK_PATTERN, (match, prefix: string, mark: string) =>
    rank++ === index ? `${prefix}[${mark === ' ' ? 'x' : ' '}]` : match,
  )
}
