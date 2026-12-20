// Crédits en abrégé français : « 19,0 M », « 850 k ».
export function formatCredits(credits: number): string {
  if (credits >= 1_000_000) return `${(credits / 1_000_000).toLocaleString('fr-FR', { minimumFractionDigits: 1, maximumFractionDigits: 1 })} M`
  if (credits >= 1_000) return `${Math.round(credits / 1_000).toLocaleString('fr-FR')} k`
  return credits.toLocaleString('fr-FR')
}
