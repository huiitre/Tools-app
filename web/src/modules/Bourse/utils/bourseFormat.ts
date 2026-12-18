const euro = new Intl.NumberFormat('fr-FR', { style: 'currency', currency: 'EUR' })
const percent = new Intl.NumberFormat('fr-FR', { style: 'percent', minimumFractionDigits: 1, maximumFractionDigits: 2 })
const signedPercent = new Intl.NumberFormat('fr-FR', {
  style: 'percent', minimumFractionDigits: 1, maximumFractionDigits: 2, signDisplay: 'exceptZero',
})
const signedEuro = new Intl.NumberFormat('fr-FR', { style: 'currency', currency: 'EUR', signDisplay: 'exceptZero' })
const number = new Intl.NumberFormat('fr-FR', { maximumFractionDigits: 4 })

export const formatEuro = (value: number | null | undefined) => (value == null ? '—' : euro.format(value))
export const formatSignedEuro = (value: number | null | undefined) => (value == null ? '—' : signedEuro.format(value))
export const formatPercent = (value: number | null | undefined) => (value == null ? '—' : percent.format(value))
export const formatSignedPercent = (value: number | null | undefined) => (value == null ? '—' : signedPercent.format(value))
export const formatNumber = (value: number | null | undefined) => (value == null ? '—' : number.format(value))

// Taux des livrets : l'API les donne en pourcentage (1.7 = 1,7 %).
export const formatRate = (rate: number) => `${rate.toLocaleString('fr-FR', { maximumFractionDigits: 2 })} %`

export function formatDate(date: string | null | undefined) {
  if (!date) return '—'
  const [year, month, day] = date.split('-')
  return `${day}/${month}/${year}`
}

// Signe d'un gain, pour la couleur du texte : jamais la seule information (le signe est écrit).
export const gainClass = (value: number | null | undefined) =>
  value == null || value === 0 ? '' : value > 0 ? 'gain-up' : 'gain-down'
