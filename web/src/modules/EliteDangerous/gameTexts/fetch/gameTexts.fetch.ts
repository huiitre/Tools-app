import { clientCore } from '@/services/axiosInstance'

export interface GameText {
  key: string
  text: string
}

const BASE = '/elite-dangerous/game-texts'

export const fetchGameTexts = (language: string) =>
  clientCore.get<GameText[]>(`${BASE}/${language}`)

export const learnGameTexts = (language: string, texts: GameText[]) =>
  clientCore.put<{ learned: number }>(`${BASE}/${language}`, { texts })
