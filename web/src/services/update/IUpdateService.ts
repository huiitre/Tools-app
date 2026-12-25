export interface IUpdateService {
  checkForUpdate(): Promise<void>
  onUpdateAvailable(callback: (version: string) => void): void
  onDownloadProgress(callback: (percent: number) => void): void
  // Version inconnue sur le web : null.
  onUpdateReady(callback: (version: string | null) => void): void
  onDownloadFailed(callback: () => void): void
  startDownload(): void
  applyUpdate(): void
}
