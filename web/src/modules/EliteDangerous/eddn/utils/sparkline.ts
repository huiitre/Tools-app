// Points d'une courbe SVG, le dernier relevé à droite. La courbe part de zéro : une petite variation reste petite.
export function sparklinePoints(values: number[], width: number, height: number): string {
  if (values.length < 2) return ''
  const max = Math.max(...values, 1)
  const step = width / (values.length - 1)
  return values.map((value, index) => `${(index * step).toFixed(1)},${(height - (value / max) * height).toFixed(1)}`).join(' ')
}
