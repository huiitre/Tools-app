export interface IUpdateService {
  checkForUpdate(): Promise<void>
  onUpdateAvailable(callback: () => void): void
  onDownloadProgress(callback: (percent: number) => void): void
  onUpdateReady(callback: () => void): void
  startDownload(): void
  applyUpdate(): void
}
