import toast from '@/services/toast'

// Dans Electron, le presse-papiers du système : celui du navigateur échoue quand Tools n'a pas le focus.
export async function copyText(text: string): Promise<void> {
  if (!text || text === '?') return
  try {
    if (window.electron?.writeClipboard) await window.electron.writeClipboard(text)
    else await navigator.clipboard.writeText(text)
  } catch {
    const ta = document.createElement('textarea')
    ta.value = text; ta.style.cssText = 'position:fixed;opacity:0'
    document.body.appendChild(ta); ta.select()
    document.execCommand('copy'); document.body.removeChild(ta)
  }
  toast.success(`Copié : ${text}`)
}
