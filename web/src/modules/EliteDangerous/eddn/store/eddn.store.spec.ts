import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { EddnActivity } from '../types/eddn.types'

const { hub, stored } = vi.hoisted(() => ({
  hub: { on: vi.fn(), off: vi.fn(), followTopic: vi.fn(), unfollowTopic: vi.fn() },
  stored: new Map<string, string>(),
}))
const live: EddnActivity = { available: true, listening: true, lastMessageAt: null, messagesPerMinute: 1150, history: [1100, 1150] }

vi.stubGlobal('localStorage', {
  getItem: (key: string) => stored.get(key) ?? null,
  setItem: (key: string, value: string) => stored.set(key, value),
})
vi.mock('@/modules/Core/Realtime/infrastructure/coreHubConnection', () => ({ coreHubConnection: hub }))
vi.mock('../fetch/eddn.fetch', () => ({ fetchEddnActivity: () => Promise.resolve({ data: live }) }))

import { useEddnStore } from './eddn.store'

describe('eddn.store', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.clearAllMocks()
    stored.clear()
    setActivePinia(createPinia())
  })

  it('suit le sujet tant qu\'une page est ouverte', async () => {
    const store = useEddnStore()
    await store.start()
    expect(hub.followTopic.mock.calls).toEqual([['elite.eddn']])
    expect(store.state).toBe('live')

    store.stop()
    expect(hub.unfollowTopic.mock.calls).toEqual([['elite.eddn']])
  })

  it('signale le silence quand le serveur n\'envoie plus rien', async () => {
    const store = useEddnStore()
    await store.start()
    vi.advanceTimersByTime(20_000)
    expect(store.state).toBe('silent')

    hub.on.mock.calls[0]![1](live)
    expect(store.state).toBe('live')
  })

  it('garde la réception coupée d\'une page à l\'autre', async () => {
    const store = useEddnStore()
    await store.start()
    store.toggleReceiving()
    expect(store.state).toBe('off')
    expect(hub.unfollowTopic).toHaveBeenCalledOnce()
    store.stop()

    setActivePinia(createPinia())
    const reopened = useEddnStore()
    await reopened.start()
    expect(reopened.state).toBe('off')
    expect(reopened.activity?.available).toBe(true)
    expect(hub.followTopic).toHaveBeenCalledOnce()

    reopened.toggleReceiving()
    expect(hub.followTopic).toHaveBeenCalledTimes(2)
  })
})
