export type SpanshImportStatus = 'RUNNING' | 'COMPLETED' | 'CANCELLED' | 'INTERRUPTED' | 'FAILED'

// progress : part du fichier lue, de 0 à 1. skipped : relevés trop vieux ou déjà connus.
export interface SpanshImport {
  status: SpanshImportStatus
  startedAt: string
  startedBy: string | null
  maxAgeDays: number
  finishedAt: string | null
  progress: number
  elapsedSeconds: number
  remainingSeconds: number | null
  powerplaySaved: number
  marketsSaved: number
  skipped: number
}
