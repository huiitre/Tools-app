import { describe, expect, it } from 'vitest'
import { countVisibleTabs } from './moduleTabs.layout'

const widths = { tabs: [100, 100, 100, 200], more: 60, chevron: 20 }

describe('countVisibleTabs', () => {
  it('affiche tout quand la place suffit, sans compter le bouton', () => {
    expect(countVisibleTabs(widths, 0, 500)).toBe(4)
  })

  it('garde la place du bouton « Plus » dès qu\'un onglet manque', () => {
    expect(countVisibleTabs(widths, 0, 499)).toBe(3)
    expect(countVisibleTabs(widths, 0, 359)).toBe(2)
  })

  it('garde la place du nom de l\'onglet ouvert quand il est dans le menu', () => {
    expect(countVisibleTabs(widths, 3, 499)).toBe(2)
  })

  it('met tout dans le menu quand rien ne tient', () => {
    expect(countVisibleTabs(widths, 0, 50)).toBe(0)
  })
})
