import { clientCore } from '@/services/axiosInstance'
import type { PalworldPassiveSkill } from '../types/passiveSkills.types'

export async function fetchPassiveSkills(): Promise<PalworldPassiveSkill[]> {
  const { data } = await clientCore.get<PalworldPassiveSkill[]>('/palworld/passive-skills')
  return data
}
