import { hasAtLeast, RoleCode } from '@/modules/Auth/types/auth.types'
import type { ModuleSetting, SettingSection, SettingsLevel } from './moduleSettings.types'

export function levelOf(minRole: RoleCode): SettingsLevel {
  if (hasAtLeast(minRole, RoleCode.ADMIN)) return 'admin'
  return hasAtLeast(minRole, RoleCode.MODERATOR) ? 'moderator' : 'everyone'
}

// Sections d'un bloc, dans l'ordre donné par l'API.
export function sectionsOf(settings: ModuleSetting[], level: SettingsLevel): SettingSection[] {
  const sections: SettingSection[] = []
  for (const setting of settings) {
    if (levelOf(setting.minRole) !== level) continue
    const section = sections.find(candidate => candidate.title === setting.section)
    if (section) section.settings.push(setting)
    else sections.push({ title: setting.section, settings: [setting] })
  }
  return sections
}
