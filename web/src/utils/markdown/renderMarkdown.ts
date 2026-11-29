// Adaptateur de rendu Markdown : seul fichier du front qui importe marked et DOMPurify.
import { marked } from 'marked'
import DOMPurify from 'dompurify'

// Numéro de la case en cours de rendu : DOMPurify est synchrone, le compteur est remis à zéro à chaque appel.
let taskIndex = 0

// Liens dans un nouvel onglet (Electron les renvoie au navigateur du système), cases cochables
// et repérées par leur rang, pour retrouver la ligne correspondante dans le texte source.
DOMPurify.addHook('afterSanitizeAttributes', node => {
  if (node.tagName === 'A') {
    node.setAttribute('target', '_blank')
    node.setAttribute('rel', 'noopener noreferrer')
  }
  if (node.tagName === 'INPUT' && node.getAttribute('type') === 'checkbox') {
    node.removeAttribute('disabled')
    node.setAttribute('data-task-index', String(taskIndex++))
  }
})

// Rendu affiché par v-html : toujours nettoyé, la description est du texte libre.
export function renderMarkdown(text: string): string {
  taskIndex = 0
  const html = marked.parse(text, { gfm: true, breaks: true, async: false }) as string
  return DOMPurify.sanitize(html, { ADD_ATTR: ['target'] })
}
