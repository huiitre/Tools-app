import type { OverlayEvent, OverlayOpenOptions, OverlayState } from '../types/overlay.types'

// Les overlays n'existent que dans l'application Electron : ailleurs, ces appels ne font rien.

// L'IPC ne transporte que des objets simples : les proxys réactifs de Vue sont recopiés à plat.
function plainOptions(options: OverlayOpenOptions): OverlayOpenOptions {
  return JSON.parse(JSON.stringify(options))
}

function plainState(state: OverlayState): OverlayState {
  return JSON.parse(JSON.stringify(state))
}

export function isOverlaySupported(): boolean {
  return window.electron?.openOverlay !== undefined
}

export async function openOverlay(options: OverlayOpenOptions): Promise<void> {
  await window.electron?.openOverlay(plainOptions(options))
}

export async function updateOverlay(id: string, state: OverlayState): Promise<void> {
  await window.electron?.updateOverlay(id, plainState(state))
}

export async function closeOverlay(id: string): Promise<void> {
  await window.electron?.closeOverlay(id)
}

export function onOverlayEvent(callback: (event: OverlayEvent) => void): void {
  window.electron?.onOverlayEvent(callback)
}

export function onOverlayClosed(callback: (id: string) => void): void {
  window.electron?.onOverlayClosed(callback)
}
