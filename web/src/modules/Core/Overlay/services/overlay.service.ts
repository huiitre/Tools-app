import type { OverlayClosed, OverlayEvent, OverlayOpenOptions, OverlayState, OverlaySubscriber } from '../types/overlay.types'

// Les overlays n'existent que dans l'application Electron : ailleurs, ces appels ne font rien.

// Un seul écouteur IPC pour toute l'application, qui distribue à l'abonné de chaque overlay.
const subscribers = new Map<string, OverlaySubscriber>()
let listening = false

function listen(): void {
  if (listening || !window.electron) return
  listening = true
  window.electron.onOverlayEvent((event: OverlayEvent) => subscribers.get(event.id)?.onEvent(event.name, event.payload))
  window.electron.onOverlayClosed(({ id, byUser }: OverlayClosed) => subscribers.get(id)?.onClosed(byUser))
}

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

export function subscribeOverlay(id: string, subscriber: OverlaySubscriber): void {
  listen()
  subscribers.set(id, subscriber)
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
