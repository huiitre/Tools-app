const crypto = require('crypto')
const { app, ipcMain } = require('electron')
const { McpPrefs } = require('../mcp/McpPrefs.cjs')
const { McpServer, HOST, PATH } = require('../mcp/McpServer.cjs')
const logger = require('../logger/LoggerService.cjs')

const SVC = 'Mcp'
// Fixe : l'adresse est écrite dans la configuration de l'assistant.
const PORT = 47815
const ANSWER_TIMEOUT_MS = 120_000

// Serveur MCP : les outils vivent dans la fenêtre principale (session, stores), ce process ne fait que relayer.
function registerMcpIpc(getMainWindow) {
  const prefs = new McpPrefs()
  const pending = new Map()
  let windowReady = false
  let lastError = null
  let running = false

  function ask(kind, payload) {
    const win = getMainWindow()
    if (!windowReady || !win || win.isDestroyed()) return Promise.reject(new Error("Tools n'est pas prêt : ouvre sa fenêtre et connecte-toi."))
    return new Promise((resolve, reject) => {
      const id = crypto.randomUUID()
      const timer = setTimeout(() => {
        pending.delete(id)
        reject(new Error("Tools n'a pas répondu à temps."))
      }, ANSWER_TIMEOUT_MS)
      pending.set(id, { resolve, reject, timer })
      win.webContents.send('mcp:request', { id, kind, ...payload })
    })
  }

  const server = new McpServer({
    listTools: () => ask('list', {}),
    callTool: (name, args) => ask('call', { name, args }),
    onError: (error) => logger.warn(SVC, error.message),
  })

  function state() {
    const { enabled, allowChanges, token } = prefs.read()
    return { enabled, allowChanges, token, running, error: lastError, url: `http://${HOST}:${PORT}${PATH}` }
  }

  async function apply() {
    const { enabled, token } = prefs.read()
    lastError = null
    if (!enabled) {
      await server.stop()
      running = false
      return
    }
    try {
      await server.start({ port: PORT, token, version: app.getVersion(), allowChanges: () => prefs.read().allowChanges })
      running = true
      logger.info(SVC, `Serveur à l'écoute sur ${HOST}:${PORT}`)
    } catch (error) {
      running = false
      lastError = error.code === 'EADDRINUSE' ? `Le port ${PORT} est déjà pris, peut-être par un autre Tools ouvert.` : error.message
      logger.warn(SVC, lastError)
    }
  }

  ipcMain.handle('mcp:state', () => state())
  ipcMain.handle('mcp:configure', async (_, change) => {
    prefs.save({ enabled: change.enabled === true, allowChanges: change.allowChanges === true })
    await apply()
    return state()
  })
  // La fenêtre répond aux demandes tant qu'un compte est connecté.
  ipcMain.on('mcp:ready', (_, ready) => {
    windowReady = ready === true
  })
  ipcMain.on('mcp:reply', (_, { id, ok, value, message }) => {
    const request = pending.get(id)
    if (!request) return
    pending.delete(id)
    clearTimeout(request.timer)
    if (ok) request.resolve(value)
    else request.reject(new Error(message))
  })

  apply()
}

module.exports = { registerMcpIpc }
