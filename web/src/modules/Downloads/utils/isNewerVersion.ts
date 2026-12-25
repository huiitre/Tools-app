// Versions « 2.97.1 » : comparées nombre par nombre.
export const isNewerVersion = (version: string, other: string): boolean =>
  version.localeCompare(other, 'en', { numeric: true }) > 0
