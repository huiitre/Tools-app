// Sous le délai du serveur MCP : une longue opération rend la main et reprend à l'appel suivant.
const LONGEST_WAIT_MS = 90_000

// Rend faux si l'opération dure encore à la fin du délai ; elle continue alors en arrière-plan.
export async function waitFor(operation: Promise<unknown>): Promise<boolean> {
  let timer: ReturnType<typeof setTimeout> | undefined
  const timeout = new Promise<boolean>(resolve => { timer = setTimeout(() => resolve(false), LONGEST_WAIT_MS) })
  try {
    return await Promise.race([operation.then(() => true), timeout])
  } finally {
    clearTimeout(timer)
  }
}
