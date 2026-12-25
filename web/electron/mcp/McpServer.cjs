const crypto = require('crypto')
const http = require('http')

const HOST = '127.0.0.1'
const PATH = '/mcp'
const MAX_CALLS_PER_MINUTE = 30

const INSTRUCTIONS = [
  "Tools est l'application de l'utilisateur. Ses outils lisent ses données en direct ; le préfixe du nom donne le module (elite_ : Elite Dangerous).",
  "Un outil en échec dit quoi corriger. Demande confirmation à l'utilisateur avant tout outil qui modifie ses données.",
].join(' ')
const READ_ONLY_NOTE = "Les modifications sont désactivées : l'utilisateur peut les autoriser dans Tools, Paramètres, Assistants IA."

const sha256 = (text) => crypto.createHash('sha256').update(text).digest()

// Serveur MCP local. Il ne connaît aucun outil : listTools() les décrit, callTool(name, args) les lance.
class McpServer {
  constructor({ listTools, callTool, onError }) {
    this._listTools = listTools
    this._callTool = callTool
    this._onError = onError
    this._server = null
    this._handler = null
    this._calls = []
  }

  // allowChanges() est relu à chaque demande : couper les modifications prend effet aussitôt.
  async start({ port, token, version, allowChanges }) {
    if (this._server) return
    // Chargé seulement si l'utilisateur active le serveur.
    const { createMcpHandler } = require('@modelcontextprotocol/server')
    const { toNodeHandler, localhostHostValidation, localhostOriginValidation } = require('@modelcontextprotocol/node')
    const handler = createMcpHandler(() => this._build(version, allowChanges()), { onerror: this._onError })
    const answer = toNodeHandler(handler)
    const validHost = localhostHostValidation()
    const validOrigin = localhostOriginValidation()

    const server = http.createServer((request, response) => {
      if (!validHost(request, response) || !validOrigin(request, response)) return
      if (new URL(request.url, `http://${HOST}`).pathname !== PATH) {
        response.writeHead(404).end()
        return
      }
      if (!this._authorized(request, token)) {
        response.writeHead(401, { 'WWW-Authenticate': 'Bearer' }).end()
        return
      }
      Promise.resolve(answer(request, response)).catch(this._onError)
    })
    await new Promise((resolve, reject) => {
      server.once('error', reject)
      server.listen(port, HOST, resolve)
    })
    server.on('error', this._onError)
    this._server = server
    this._handler = handler
  }

  async stop() {
    const server = this._server
    if (!server) return
    this._server = null
    await this._handler.close()
    server.closeAllConnections()
    await new Promise(resolve => server.close(resolve))
  }

  _authorized(request, token) {
    return crypto.timingSafeEqual(sha256(request.headers.authorization ?? ''), sha256(`Bearer ${token}`))
  }

  async _build(version, allowChanges) {
    const { McpServer: SdkServer, fromJsonSchema } = require('@modelcontextprotocol/server')
    const instructions = allowChanges ? INSTRUCTIONS : `${INSTRUCTIONS} ${READ_ONLY_NOTE}`
    const server = new SdkServer({ name: 'tools', title: 'Tools', version }, { instructions })
    for (const tool of await this._listTools()) {
      if (!tool.readOnly && !allowChanges) continue
      server.registerTool(tool.name, {
        title: tool.title,
        description: tool.description,
        inputSchema: fromJsonSchema(tool.inputSchema),
        annotations: { readOnlyHint: tool.readOnly, destructiveHint: !tool.readOnly },
      }, (args) => this._run(tool.name, args))
    }
    return server
  }

  async _run(name, args) {
    try {
      this._countCall()
      const answer = await this._callTool(name, args ?? {})
      return { content: [{ type: 'text', text: JSON.stringify(answer) }] }
    } catch (error) {
      return { content: [{ type: 'text', text: error.message }], isError: true }
    }
  }

  _countCall() {
    const now = Date.now()
    this._calls = this._calls.filter(at => now - at < 60_000)
    if (this._calls.length >= MAX_CALLS_PER_MINUTE) throw new Error(`Plus de ${MAX_CALLS_PER_MINUTE} appels en une minute : attends un peu.`)
    this._calls.push(now)
  }
}

module.exports = { McpServer, HOST, PATH }
