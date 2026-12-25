import { createRequire } from 'module'
import { afterEach, describe, expect, it } from 'vitest'

const { McpServer } = createRequire(import.meta.url)('../../electron/mcp/McpServer.cjs')

// Un port par test : fetch garde ouvertes les connexions du serveur précédent.
let port = 47899
const TOOLS = [
  { name: 'elite_read', title: 'Lire', description: 'Lit', readOnly: true, inputSchema: { type: 'object', properties: { count: { type: 'integer' } }, additionalProperties: false } },
  { name: 'elite_write', title: 'Écrire', description: 'Écrit', readOnly: false, inputSchema: { type: 'object', properties: {}, additionalProperties: false } },
]

let allowChanges = false
const server = new McpServer({
  listTools: async () => TOOLS,
  callTool: async (name: string, args: object) => {
    if (name === 'elite_write') throw new Error('Refusé pour une bonne raison')
    return { name, args }
  },
  onError: () => undefined,
})

function post(method: string, params: object, headers: Record<string, string> = {}) {
  return fetch(`http://127.0.0.1:${port}/mcp`, {
    method: 'POST',
    headers: { Authorization: 'Bearer secret', 'Content-Type': 'application/json', Accept: 'application/json, text/event-stream', ...headers },
    body: JSON.stringify({ jsonrpc: '2.0', id: 1, method, params }),
  })
}

// Un client de 2025 reçoit sa réponse en flux, un client récent en JSON simple.
async function ask(method: string, params: object = {}) {
  const text = await (await post(method, params)).text()
  const line = text.split('\n').find(candidate => candidate.startsWith('data: '))
  return JSON.parse(line ? line.slice('data: '.length) : text).result
}

describe('serveur MCP', () => {
  afterEach(async () => {
    allowChanges = false
    await server.stop()
  })
  const start = () => server.start({ port: ++port, token: 'secret', version: '1.0.0', allowChanges: () => allowChanges })

  it('refuse un jeton faux ou absent, et une page web étrangère', async () => {
    await start()
    expect((await post('tools/list', {}, { Authorization: 'Bearer faux' })).status).toBe(401)
    expect((await post('tools/list', {}, { Authorization: '' })).status).toBe(401)
    expect((await post('tools/list', {}, { Origin: 'https://example.com' })).status).toBe(403)
  })

  it("ne propose les outils d'écriture qu'une fois autorisés, sans redémarrer", async () => {
    await start()
    const names = async () => (await ask('tools/list')).tools.map((tool: { name: string }) => tool.name)
    expect(await names()).toEqual(['elite_read'])
    allowChanges = true
    expect(await names()).toEqual(['elite_read', 'elite_write'])
  })

  it('rend la réponse, vérifie les arguments et transmet le message des erreurs', async () => {
    allowChanges = true
    await start()
    const answer = await ask('tools/call', { name: 'elite_read', arguments: { count: 3 } })
    expect(JSON.parse(answer.content[0].text)).toEqual({ name: 'elite_read', args: { count: 3 } })
    expect((await ask('tools/call', { name: 'elite_read', arguments: { count: 'trois' } })).isError).toBe(true)
    const failure = await ask('tools/call', { name: 'elite_write', arguments: {} })
    expect(failure).toMatchObject({ isError: true, content: [{ text: 'Refusé pour une bonne raison' }] })
  })

  it('limite le nombre d’appels par minute', async () => {
    await start()
    const answers = []
    for (let call = 0; call < 31; call++) answers.push(await ask('tools/call', { name: 'elite_read', arguments: {} }))
    expect(answers[30]).toMatchObject({ isError: true })
  })
})
