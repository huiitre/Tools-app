export function formatCr(credits: number): string {
  if (!credits) return '—'
  if (credits >= 1_000_000) {
    const [int, dec] = (credits / 1_000_000).toFixed(2).split('.')
    return `${int.replace(/\B(?=(\d{3})+(?!\d))/g, ' ')}.${dec} MCr`
  }
  if (credits >= 1_000) return `${Math.round(credits / 1_000)} kCr`
  return `${credits} Cr`
}

// Prix à la tonne : exact, jamais abrégé.
export function formatPrice(credits: number): string {
  return `${credits.toLocaleString('fr-FR')} Cr`
}

export function formatLightSeconds(ls: number): string {
  if (ls == null) return '—'
  if (ls >= 1000) return `${(ls / 1000).toFixed(1)} kls`
  return `${Math.round(ls)} ls`
}

export function formatLightYears(ly: number): string {
  return `${ly.toLocaleString('fr-FR', { maximumFractionDigits: 1 })} al`
}
