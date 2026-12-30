import { describe, expect, it } from 'vitest'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import type { ModuleSetting } from './moduleSettings.types'
import { sectionsOf } from './moduleSettings.utils'

const setting = (code: string, section: string, minRole: RoleCode): ModuleSetting =>
  ({ code, section, minRole, label: code, description: '', kind: 'BOOLEAN', constraints: {}, value: true })

describe('sectionsOf', () => {
  const settings = [
    setting('a', 'Carrier', RoleCode.USER),
    setting('b', 'EDDN', RoleCode.ADMIN),
    setting('c', 'Carrier', RoleCode.USER),
    setting('d', 'Listes', RoleCode.MODERATOR),
    setting('e', 'Listes', RoleCode.TECH),
  ]
  const codes = (level: 'everyone' | 'moderator' | 'admin') =>
    sectionsOf(settings, level).map(section => [section.title, section.settings.map(item => item.code)])

  it('range chaque paramètre dans le bloc de son rôle, groupé par section', () => {
    expect(codes('everyone')).toEqual([['Carrier', ['a', 'c']]])
    expect(codes('moderator')).toEqual([['Listes', ['d', 'e']]])
    expect(codes('admin')).toEqual([['EDDN', ['b']]])
  })
})
