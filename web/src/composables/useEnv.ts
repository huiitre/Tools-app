const isElectron = navigator.userAgent.includes('Electron')
// Ni le switcher ni les overlays, qui chargent la même application sans `window.electron`.
const isMainWindow = !!window.electron

export function useEnv() {
  return {
    isElectron,
    isWeb: !isElectron,
    isMainWindow,
  }
}
