import { clientCore } from '@/services/axiosInstance'
import type { SpanshImport } from '../types/spanshImport.types'

const BASE = '/elite-dangerous/spansh-imports'

// Réponse vide : aucun import n'a jamais été lancé.
export const fetchLatestSpanshImport = () =>
  clientCore.get<SpanshImport | ''>(`${BASE}/latest`)

// maxAgeDays : 0 pour tout importer.
export const startSpanshImport = (maxAgeDays: number) =>
  clientCore.post<SpanshImport>(BASE, { maxAgeDays })

export const cancelSpanshImport = () =>
  clientCore.delete(`${BASE}/current`)
