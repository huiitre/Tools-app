import { describe, expect, it } from 'vitest'
import { apply, continueList, insertLink, toggleLinePrefix, toggleTask, toggleWrap } from './markdownEditing'

describe('toggleWrap', () => {
  it('entoure la sélection et la garde sélectionnée', () => {
    const r = toggleWrap('acheter du pain', 11, 15, '**', 'gras')
    expect(apply('acheter du pain', r)).toBe('acheter du **pain**')
    expect([r.selectionStart, r.selectionEnd]).toEqual([13, 17])
  })

  it('sans sélection, insère un texte d\'exemple sélectionné', () => {
    const r = toggleWrap('a ', 2, 2, '*', 'italique')
    expect(apply('a ', r)).toBe('a *italique*')
    expect([r.selectionStart, r.selectionEnd]).toEqual([3, 11])
  })

  it('laisse les espaces de bord hors des marqueurs', () => {
    // Double-clic sur « pain » : la sélection prend aussi l'espace qui suit.
    const text = 'du pain frais'
    expect(apply(text, toggleWrap(text, 3, 8, '**', 'gras'))).toBe('du **pain** frais')
  })

  it('retire le marqueur si la sélection est déjà entourée', () => {
    const text = 'du **pain**'
    const r = toggleWrap(text, 5, 9, '**', 'gras')
    expect(apply(text, r)).toBe('du pain')
  })
})

describe('insertLink', () => {
  it('fait du texte sélectionné le libellé et sélectionne l\'adresse', () => {
    const r = insertLink('voir doc', 5, 8)
    const result = apply('voir doc', r)
    expect(result).toBe('voir [doc](https://)')
    expect(result.slice(r.selectionStart, r.selectionEnd)).toBe('https://')
  })
})

describe('toggleLinePrefix', () => {
  const text = 'œufs\nlait\npain'

  it('ajoute une puce à chaque ligne sélectionnée', () => {
    expect(apply(text, toggleLinePrefix(text, 0, text.length, 'bullet'))).toBe('- œufs\n- lait\n- pain')
  })

  it('numérote les lignes', () => {
    expect(apply(text, toggleLinePrefix(text, 0, text.length, 'number'))).toBe('1. œufs\n2. lait\n3. pain')
  })

  it('agit sur la ligne du curseur sans sélection', () => {
    expect(apply(text, toggleLinePrefix(text, 6, 6, 'task'))).toBe('œufs\n- [ ] lait\npain')
  })

  it('retire les puces si toutes les lignes en ont déjà', () => {
    const list = '- œufs\n- lait'
    expect(apply(list, toggleLinePrefix(list, 0, list.length, 'bullet'))).toBe('œufs\nlait')
  })

  it('remplace un autre type de liste', () => {
    const list = '- œufs\n- lait'
    expect(apply(list, toggleLinePrefix(list, 0, list.length, 'number'))).toBe('1. œufs\n2. lait')
  })
})

describe('continueList', () => {
  it('continue une liste à puces', () => {
    const text = '- œufs'
    expect(apply(text, continueList(text, text.length)!)).toBe('- œufs\n- ')
  })

  it('incrémente une liste numérotée', () => {
    const text = '1. œufs\n2. lait'
    expect(apply(text, continueList(text, text.length)!)).toBe('1. œufs\n2. lait\n3. ')
  })

  it('ajoute une case vide même après une case cochée', () => {
    const text = '- [x] œufs'
    expect(apply(text, continueList(text, text.length)!)).toBe('- [x] œufs\n- [ ] ')
  })

  it('sort de la liste sur un élément vide', () => {
    const text = '- œufs\n- '
    expect(apply(text, continueList(text, text.length)!)).toBe('- œufs\n')
  })

  it('ne fait rien hors liste', () => {
    expect(continueList('du texte', 8)).toBeNull()
  })
})

describe('toggleTask', () => {
  const text = 'Courses :\n- [ ] œufs\n- [x] lait\n1. [ ] pain'

  it('coche la case de rang donné', () => {
    expect(toggleTask(text, 0)).toBe('Courses :\n- [x] œufs\n- [x] lait\n1. [ ] pain')
  })

  it('décoche une case cochée', () => {
    expect(toggleTask(text, 1)).toBe('Courses :\n- [ ] œufs\n- [ ] lait\n1. [ ] pain')
  })

  it('reconnaît les cases d\'une liste numérotée', () => {
    expect(toggleTask(text, 2)).toBe('Courses :\n- [ ] œufs\n- [x] lait\n1. [x] pain')
  })

  it('laisse le texte inchangé pour un rang inexistant', () => {
    expect(toggleTask(text, 9)).toBe(text)
  })
})
