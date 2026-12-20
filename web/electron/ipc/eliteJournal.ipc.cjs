const { app, dialog, ipcMain } = require('electron')
const { JournalPrefs } = require('../eliteJournal/JournalPrefs.cjs')
const { JournalService } = require('../eliteJournal/JournalService.cjs')

// Journal d'Elite Dangerous : la fenêtre principale démarre la lecture et reçoit tous les événements.
function registerEliteJournalIpc(getMainWindow) {
  const toMainWindow = (channel, payload) => {
    const win = getMainWindow()
    if (win && !win.isDestroyed()) win.webContents.send(channel, payload)
  }

  const service = new JournalService(new JournalPrefs(), app.getPath('home'), {
    onBatch: (batch) => toMainWindow('elite-journal:batch', batch),
    onStatus: (status) => toMainWindow('elite-journal:status', status),
    onGameStateFile: (file) => toMainWindow('elite-journal:state-file', file),
    onGameRunning: (running) => toMainWindow('elite-journal:game-running', running),
  })

  ipcMain.handle('elite-journal:start', () => service.start())
  ipcMain.handle('elite-journal:stop', () => service.stop())
  ipcMain.handle('elite-journal:set-folder', (_, folder) => service.setFolder(folder))
  ipcMain.handle('elite-journal:browse-folder', async () => {
    const { canceled, filePaths } = await dialog.showOpenDialog(getMainWindow(), {
      title: 'Dossier du journal Elite Dangerous',
      defaultPath: service.getStatus().folder ?? app.getPath('home'),
      properties: ['openDirectory', 'showHiddenFiles'],
    })
    return canceled ? null : filePaths[0]
  })
}

module.exports = { registerEliteJournalIpc }
