import { clientCore } from '@/services/axiosInstance'
import type { ModuleSetting, SettingValue } from './moduleSettings.types'

export const fetchModuleSettings = (moduleCode: string) =>
  clientCore.get<ModuleSetting[]>(`/settings/modules/${moduleCode}`)

export const updateModuleSettings = (moduleCode: string, values: Record<string, SettingValue>) =>
  clientCore.put(`/settings/modules/${moduleCode}`, { values })
