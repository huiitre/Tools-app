// Outils pour assistant IA, servis par le serveur MCP de l'application.
export interface AiToolDescription {
  name: string
  title: string
  // Lue par l'IA pour choisir l'outil.
  description: string
  // Faux : l'outil modifie des données.
  readOnly: boolean
  // Schéma JSON des arguments, vérifié avant l'appel.
  inputSchema: object
}

export interface AiTool extends AiToolDescription {
  // Une erreur levée est rendue à l'IA telle quelle : son message dit quoi corriger.
  run: (args: any) => Promise<unknown>
}

export interface AiPageItem {
  label: string
  // Paramètres d'adresse que la page lit pour s'ouvrir sur l'élément.
  query?: Record<string, string>
  // L'élément a sa propre page.
  route?: string
  params?: Record<string, string>
}

// Page que l'outil commun tools_show_page peut afficher.
export interface AiPage {
  // Préfixé par le module, comme un outil.
  name: string
  // Lue par l'IA : ce que montre la page, et ce que peut être l'élément.
  description: string
  // Nom de la route vue-router.
  route: string
  query?: Record<string, string>
  // Lève une erreur si la page n'a rien à montrer en ce moment.
  check?: () => Promise<void>
  // Retrouve un élément par son nom ; absent : la page ne s'ouvre pas sur un élément.
  findItem?: (name: string) => Promise<AiPageItem>
}

// Ce qu'un module métier apporte au socle.
export interface AiToolModule {
  // Code du module dans les droits de l'utilisateur.
  code: string
  tools: AiTool[]
  pages: AiPage[]
}

export interface McpSettings {
  enabled: boolean
  allowChanges: boolean
}

export interface McpState extends McpSettings {
  // Null tant que le serveur n'a jamais été activé.
  token: string | null
  running: boolean
  error: string | null
  url: string
}

export interface McpRequest {
  id: string
  kind: 'list' | 'call'
  name?: string
  args?: object
}

export interface McpReply {
  id: string
  ok: boolean
  value?: unknown
  message?: string
}
