import type { StarRisk } from '../utils/starLook'

export interface StarDot {
  id64: number
  risk: StarRisk | 'unknown'
  title: string
}
