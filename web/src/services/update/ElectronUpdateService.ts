import type { IUpdateService } from '@/services/update/IUpdateService'

export class ElectronUpdateService implements IUpdateService {
  async checkForUpdate(): Promise<void> {
    await window.electron?.checkUpdate()
  }

  onUpdateAvailable(callback: () => void): void {
    window.electron?.onUpdateAvailable(callback)
  }

  onDownloadProgress(callback: (percent: number) => void): void {
    window.electron?.onDownloadProgress(callback)
  }

  onUpdateReady(callback: () => void): void {
    window.electron?.onUpdateReady(callback)
  }

  startDownload(): void {
    window.electron?.startDownload()
  }

  applyUpdate(): void {
    window.electron?.applyUpdate()
  }
}
