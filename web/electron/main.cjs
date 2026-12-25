// Le même exécutable sert d'hôte aux overlays, dans un process à part (voir overlay/OverlayHost.cjs).
if (process.argv.includes('--overlay-host')) {
  require('./overlay/OverlayHost.cjs').start()
  return
}

const { app, BrowserWindow, clipboard, ipcMain, nativeImage, session, shell, protocol, net } = require('electron')
const { autoUpdater } = require('electron-updater')
const path = require('path')
const { createSwitcherWindow, getSwitcherWindow } = require('./windows/dofusSwitcher.cjs')
const { registerSwitcherIpc } = require('./ipc/switcher.ipc.cjs')
const { registerSnifferIpc } = require('./ipc/sniffer.ipc.cjs')
const { registerProxyIpc } = require('./ipc/proxy.ipc.cjs')
const { registerAutofocusIpc } = require('./ipc/autofocus.ipc.cjs')
const { registerLogsIpc } = require('./ipc/logs.ipc.cjs')
const { registerCaptureIpc } = require('./ipc/capture.ipc.cjs')
const { registerAuthIpc } = require('./ipc/auth.ipc.cjs')
const { registerOverlayIpc, closeAllOverlays, stopOverlayHost, writeClipboardThroughHost } = require('./ipc/overlay.ipc.cjs')
const { registerEliteJournalIpc } = require('./ipc/eliteJournal.ipc.cjs')
const { registerMcpIpc } = require('./ipc/mcp.ipc.cjs')
const logger = require('./logger/LoggerService.cjs')

// Lancée depuis le menu ou un raccourci, l'AppImage n'a pas de terminal : stdout/stderr sont des
// pipes déjà fermés, et la moindre écriture console lève EPIPE de façon asynchrone, sur le flux.
// Sans écouteur, chaque écriture devenait un popup « A JavaScript error occurred ».
for (const stream of [process.stdout, process.stderr]) {
  stream.on('error', (err) => {
    if (err.code !== 'EPIPE') throw err
  })
}

let mainWindow = null

// Vérification périodique des mises à jour (une requête GitHub ; plus souvent risquerait d'être limité).
const UPDATE_CHECK_INTERVAL_MS = 5 * 60 * 1000

function handleDeepLink(url) {
  try {
    const parsed = new URL(url)
    if (parsed.hostname === 'auth') {
      const token = parsed.searchParams.get('token')
      if (token && mainWindow) {
        mainWindow.webContents.send('google-auth-token', token)
        if (mainWindow.isMinimized()) mainWindow.restore()
        mainWindow.focus()
      }
    }
  } catch (e) {
    logger.error('Main', `Deep link error: ${e.message}`)
  }
}

// macOS : deep link sur instance existante
app.on('open-url', (event, url) => {
  event.preventDefault()
  handleDeepLink(url)
})

// Windows / Linux : instance unique + deep link via second-instance
const gotTheLock = app.requestSingleInstanceLock()
if (!gotTheLock) {
  app.quit()
} else {
  app.on('second-instance', (event, commandLine) => {
    const url = commandLine.find(arg => arg.startsWith('tools://'))
    if (url) handleDeepLink(url)
    if (mainWindow) {
      if (mainWindow.isMinimized()) mainWindow.restore()
      mainWindow.focus()
    }
  })
}

function createWindow() {
  const appIcon = nativeImage.createFromPath(path.join(__dirname, 'icon.png'))

  mainWindow = new BrowserWindow({
    width: 1600,
    height: 960,
    icon: appIcon,
    webPreferences: {
      preload: path.join(__dirname, 'preload.cjs'),
      contextIsolation: true,
      nodeIntegration: false,
      webviewTag: true,
    }
  })

  mainWindow.setIcon(appIcon)

  // Les liens externes s'ouvrent dans le navigateur du système ; la fenêtre Tools ne sert plus que de repli.
  mainWindow.webContents.setWindowOpenHandler(({ url }) => {
    if (!/^https?:\/\//.test(url)) return { action: 'allow' }
    shell.openExternal(url).catch((err) => {
      logger.warn('Main', `Navigateur système indisponible, ouverture dans Tools : ${err.message}`)
      new BrowserWindow({ width: 1200, height: 800, icon: appIcon }).loadURL(url)
    })
    return { action: 'deny' }
  })

  logger.setMainWindow(mainWindow)
  // Chargement complet seulement (démarrage, rafraîchissement) : changer de page dans Tools ne le déclenche pas.
  mainWindow.webContents.on('did-navigate', closeAllOverlays)


  // Le switcher est une fenêtre à part entière : tant qu'il reste ouvert, 'window-all-closed' ne
  // se déclenche pas et l'application (tshark compris) survit à la fermeture de la fenêtre principale.
  mainWindow.on('closed', () => {
    const switcher = getSwitcherWindow()
    if (switcher && !switcher.isDestroyed()) switcher.close()
  })
  logger.info('Main', 'Fenêtre principale créée')

  // Initialisation du mainWindow sur les services qui en ont besoin
  const autofocusService = require('./sniffer/AutofocusService.cjs')
  const snifferService = require('./sniffer/SnifferService.cjs')
  const proxyService = require('./proxy/ProxyService.cjs')
  autofocusService.setMainWindow(mainWindow)
  snifferService.setMainWindow(mainWindow)
  proxyService.setMainWindow(mainWindow)
  require('./capture/Dofus3CaptureService.cjs').setMainWindow(mainWindow)
  require('./capture/Dofus3PriceSniffer.cjs').setMainWindow(mainWindow)

  const isDev = process.env.ELECTRON_DEV === 'true'

  if (isDev) {
    mainWindow.loadURL('http://localhost:5173')
    mainWindow.webContents.openDevTools()
    logger.info('Main', 'Mode DEV — chargement http://localhost:5173')
  } else {
    mainWindow.loadURL('app://./index.html')
    const devToolsFlag = process.argv.includes('--devtools')
    if (devToolsFlag) {
      mainWindow.webContents.openDevTools()
    } else {
      mainWindow.webContents.on('devtools-opened', () => {
        mainWindow.webContents.closeDevTools()
      })
    }

    // Les logs de l'updater rejoignent ceux de l'application (page des logs) au lieu de la console.
    autoUpdater.logger = {
      info: (msg) => logger.info('Updater', String(msg)),
      warn: (msg) => logger.warn('Updater', String(msg)),
      error: (msg) => logger.error('Updater', String(msg)),
      debug: (msg) => logger.debug('Updater', String(msg)),
    }
    autoUpdater.autoDownload = false
    autoUpdater.autoInstallOnAppQuit = false

    autoUpdater.on('checking-for-update', () => {
      logger.info('Updater', 'Vérification des mises à jour...')
    })

    autoUpdater.on('update-available', (info) => {
      logger.info('Updater', `Mise à jour disponible : ${info.version}`)
      mainWindow.webContents.send('update-available')
    })

    autoUpdater.on('update-not-available', (info) => {
      logger.info('Updater', `Pas de mise à jour. Version actuelle : ${info.version}`)
    })

    autoUpdater.on('error', (err) => {
      logger.error('Updater', `Erreur : ${err.message}`)
    })

    autoUpdater.on('download-progress', (progress) => {
      const percent = Math.round(progress.percent)
      logger.info('Updater', `Téléchargement : ${percent}%`)
      mainWindow.webContents.send('download-progress', percent)
    })

    autoUpdater.on('update-downloaded', (info) => {
      logger.info('Updater', `Mise à jour téléchargée : ${info.version}`)
      mainWindow.webContents.send('update-downloaded')
    })

    ipcMain.on('start-download', () => {
      logger.info('Updater', 'Démarrage du téléchargement...')
      autoUpdater.downloadUpdate()
    })

    ipcMain.on('apply-update', () => {
      logger.info('Updater', 'Installation de la mise à jour...')
      autoUpdater.quitAndInstall()
    })

    mainWindow.webContents.on('did-finish-load', () => {
      autoUpdater.checkForUpdates()
    })

    // En plus de la vérification au chargement : une application laissée ouverte plusieurs jours
    // voyait une nouvelle version seulement au redémarrage. Arrêt dès qu'une version est trouvée,
    // pour ne pas renvoyer 'update-available' pendant le téléchargement.
    let updateFound = false
    autoUpdater.on('update-available', () => { updateFound = true })
    setInterval(() => {
      if (updateFound) return
      Promise.resolve(autoUpdater.checkForUpdates()).catch(() => {}) // déjà journalisé par 'error'
    }, UPDATE_CHECK_INTERVAL_MS)
  }

  // Vérification à l'ouverture de la note de version ; une version trouvée est annoncée par 'update-available'.
  ipcMain.handle('check-update', async () => {
    try {
      await autoUpdater.checkForUpdates()
    } catch {
      // déjà journalisé par 'error'
    }
  })

  ipcMain.handle('switcher:open', () => {
    logger.info('Main', 'Ouverture de la fenêtre Switcher')
    createSwitcherWindow()
  })

  ipcMain.handle('switcher:close', () => {
    const win = getSwitcherWindow()
    if (win && !win.isDestroyed()) {
      logger.info('Main', 'Fermeture de la fenêtre Switcher')
      win.close()
    }
  })
}

protocol.registerSchemesAsPrivileged([{
  scheme: 'app',
  privileges: { secure: true, standard: true, corsEnabled: true, supportFetchAPI: true }
}])

app.commandLine.appendSwitch('disable-features', 'ServiceWorker')

app.whenReady().then(() => {
  // Seconde instance (lien tools://, double lancement) : elle a transmis ses arguments à la
  // première via 'second-instance' et va quitter. app.quit() n'interrompt pas ce code : sans ce
  // retour, elle créait quand même une fenêtre complète et lançait la recherche de mise à jour.
  if (!gotTheLock) return

  logger.info('Main', 'App prête — enregistrement des IPC')

  // Riot auth endpoint ne renvoie pas de headers CORS — on les injecte côté Electron
  session.defaultSession.webRequest.onHeadersReceived(
    { urls: ['https://auth.riotgames.com/*'] },
    (details, callback) => {
      callback({
        responseHeaders: {
          ...details.responseHeaders,
          'Access-Control-Allow-Origin': ['*'],
          'Access-Control-Allow-Headers': ['Content-Type'],
        },
      })
    }
  )
  app.setAsDefaultProtocolClient('tools')

  ipcMain.handle('shell:open-external', (_, url) => shell.openExternal(url))
  // Le presse-papiers du navigateur exige le focus ; sans focus, sous Wayland, seul l'hôte des overlays (X11) y arrive.
  ipcMain.handle('clipboard:write-text', (_, text) => {
    if (!writeClipboardThroughHost(String(text))) clipboard.writeText(String(text))
  })

  const { pathToFileURL } = require('url')
  protocol.handle('app', (request) => {
    const url = new URL(request.url)
    const filePath = decodeURIComponent(url.pathname)
    const relativePath = filePath === '/' ? 'index.html' : filePath.slice(1)
    const fullPath = path.normalize(path.join(__dirname, '..', 'dist', relativePath))
    return net.fetch(pathToFileURL(fullPath).toString())
  })

  const { registerSwitcherIpc, switcherService } = require('./ipc/switcher.ipc.cjs')
  registerLogsIpc()
  registerSwitcherIpc()
  registerSnifferIpc()
  registerProxyIpc()
  registerAutofocusIpc(switcherService)
  registerCaptureIpc()
  registerAuthIpc(() => mainWindow)
  registerOverlayIpc(() => mainWindow)
  registerEliteJournalIpc(() => mainWindow)
  registerMcpIpc(() => mainWindow)
  createWindow()

  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) createWindow()
  })
})

// tshark est un process enfant : sans arrêt explicite il peut survivre à l'application.
app.on('before-quit', () => {
  require('./capture/Dofus3CaptureService.cjs').stopAll()
  stopOverlayHost()
})

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit()
})
