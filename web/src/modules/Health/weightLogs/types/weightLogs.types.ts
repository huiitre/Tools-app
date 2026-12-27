export interface WeightLog {
  id: number
  // En kilogrammes.
  weight: number
  // Date et heure ISO, avec décalage.
  logDate: string
  notes: string | null
  // Tour de taille en centimètres, facultatif.
  waistCm: number | null
}

export interface WeightLogInput {
  weight: number
  // Absente : maintenant à la création, inchangée à la modification.
  logDate?: string
  // Null : pas de tour de taille, effacé à la modification.
  waistCm: number | null
}
