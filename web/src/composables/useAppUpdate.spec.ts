import { expect, it, vi } from 'vitest'

const service = vi.hoisted(() => ({
  available: (_version: string) => {},
  published: '2.98.0',
  downloads: 0,
}))

vi.mock('@/services/toast', () => ({ default: { error: vi.fn() } }))
vi.mock('./useEnv', () => ({ useEnv: () => ({ isWeb: false, isElectron: true }) }))
vi.mock('@/services/update/update.service', () => ({
  updateService: {
    onUpdateAvailable: (callback: (version: string) => void) => { service.available = callback },
    onDownloadProgress: () => {},
    onUpdateReady: () => {},
    onDownloadFailed: () => {},
    checkForUpdate: async () => service.available(service.published),
    startDownload: () => { service.downloads++ },
  },
}))

import { useAppUpdate } from './useAppUpdate'

it('revérifie avant de télécharger, même si une version est déjà proposée', async () => {
  const { updateState, offeredVersion, startDownload } = useAppUpdate()
  service.available('2.97.1')
  await startDownload()
  expect([offeredVersion.value, updateState.value, service.downloads]).toEqual(['2.98.0', 'downloading', 1])
})
