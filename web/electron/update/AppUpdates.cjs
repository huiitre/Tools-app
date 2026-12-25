// Mises à jour de l'application. Une version trouvée n'arrête pas la recherche : une plus récente peut sortir avant l'installation.
class AppUpdates {
  constructor(autoUpdater, logger, send) {
    this.autoUpdater = autoUpdater
    this.logger = logger
    this.send = send
    this.downloading = false
    this.downloadedVersion = null
    this.listen()
  }

  listen() {
    const { autoUpdater, logger } = this
    // Les logs de l'updater rejoignent ceux de l'application (page des logs) au lieu de la console.
    autoUpdater.logger = {
      info: (msg) => logger.info('Updater', String(msg)),
      warn: (msg) => logger.warn('Updater', String(msg)),
      error: (msg) => logger.error('Updater', String(msg)),
      debug: (msg) => logger.debug('Updater', String(msg)),
    }
    autoUpdater.autoDownload = false
    autoUpdater.autoInstallOnAppQuit = false

    autoUpdater.on('checking-for-update', () => logger.info('Updater', 'Vérification des mises à jour...'))
    autoUpdater.on('update-not-available', (info) => logger.info('Updater', `Pas de mise à jour. Version actuelle : ${info.version}`))
    autoUpdater.on('error', (err) => logger.error('Updater', `Erreur : ${err.message}`))

    autoUpdater.on('update-available', (info) => {
      logger.info('Updater', `Mise à jour disponible : ${info.version}`)
      if (!this.downloading) this.announce(info.version)
    })
    autoUpdater.on('download-progress', (progress) => {
      const percent = Math.round(progress.percent)
      logger.info('Updater', `Téléchargement : ${percent}%`)
      this.send('download-progress', percent)
    })
    autoUpdater.on('update-downloaded', (info) => {
      logger.info('Updater', `Mise à jour téléchargée : ${info.version}`)
      this.downloading = false
      this.downloadedVersion = info.version
      this.send('update-downloaded', info.version)
    })
  }

  // Version déjà téléchargée : prête à installer, pas à télécharger de nouveau.
  announce(version) {
    this.send(version === this.downloadedVersion ? 'update-downloaded' : 'update-available', version)
  }

  async check() {
    if (this.downloading) return
    try {
      await this.autoUpdater.checkForUpdates()
    } catch {
      // déjà journalisé par 'error'
    }
  }

  async download() {
    if (this.downloading) return
    this.logger.info('Updater', 'Démarrage du téléchargement...')
    this.downloading = true
    try {
      await this.autoUpdater.downloadUpdate()
    } catch {
      // Échec déjà journalisé par 'error' : la recherche propose de nouveau la version.
      this.downloading = false
      this.send('download-failed')
    }
  }

  install() {
    this.logger.info('Updater', 'Installation de la mise à jour...')
    this.autoUpdater.quitAndInstall()
  }
}

module.exports = { AppUpdates }
