import type { RoleCode } from '@/modules/Auth/types/auth.types'

export type SettingValue = boolean | number | string

export interface SettingConstraints {
  min?: number
  max?: number
  maxLength?: number | null
  allowEmpty?: boolean
  options?: string[]
}

export interface ModuleSetting {
  code: string
  section: string
  label: string
  description: string
  kind: string
  constraints: SettingConstraints
  value: SettingValue
  // Rôle exigé dans le module pour modifier ce paramètre.
  minRole: RoleCode
}

export interface SettingSection {
  title: string
  settings: ModuleSetting[]
}

export type SettingsLevel = 'everyone' | 'moderator' | 'admin'
