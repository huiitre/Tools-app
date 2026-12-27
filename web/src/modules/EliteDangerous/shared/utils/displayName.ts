// Nom français appris en jeu, sinon le nom anglais.
export const displayName = (item: { name: string; nameFr: string | null }): string => item.nameFr ?? item.name
