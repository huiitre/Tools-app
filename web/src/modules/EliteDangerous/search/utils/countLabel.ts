export const countLabel = (value: number, word: string) => `${value.toLocaleString('fr-FR')} ${word}${value > 1 ? 's' : ''}`
