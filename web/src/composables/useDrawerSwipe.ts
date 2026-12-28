import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch, type CSSProperties } from 'vue'

type DrawerSide = 'left' | 'right'

export interface DrawerSwipeOptions {
  side: DrawerSide
  isOpen: () => boolean
  // Panneau affiché, null tant qu'il ne l'est pas.
  panel: () => HTMLElement | null
  // Faux quand le geste ne doit pas ouvrir le panneau (utilisateur déconnecté).
  canOpen: () => boolean
  open: () => void
  close: () => void
}

// Bords laissés au geste « retour » du téléphone.
const SCREEN_EDGE_PX = 20
// Déplacement à partir duquel on sait si le doigt défile ou tire le panneau.
const DIRECTION_PX = 10
// Doigt resté posé plus longtemps : appui long, qui déplace un élément ou sélectionne du texte.
const HOLD_MS = 250
const OPENING_RATIO = 1 / 3
const FLICK_PX_PER_MS = 0.4
// Au-delà, le doigt s'est arrêté avant de se lever : ce n'est plus un geste rapide.
const FLICK_PAUSE_MS = 80

const TOUCH_CONTROLS = 'input, textarea, select, canvas, [contenteditable="true"], [draggable="true"], .drag-handle'

interface Swipe {
  touchId: number
  startX: number
  startY: number
  startedAt: number
  lastX: number
  lastAt: number
  velocity: number
  dragging: boolean
}

function scrollsSideways(element: Element, style: CSSStyleDeclaration): boolean {
  return (style.overflowX === 'auto' || style.overflowX === 'scroll') && element.scrollWidth > element.clientWidth
}

// L'élément touché, ou ce qui le contient, se sert déjà du doigt.
function usesTouch(target: Element): boolean {
  if (target.closest(TOUCH_CONTROLS)) return true
  for (let element: Element | null = target; element && element !== document.body; element = element.parentElement) {
    const style = getComputedStyle(element)
    if (style.touchAction === 'none' || scrollsSideways(element, style)) return true
  }
  return false
}

// Une fenêtre ou un autre panneau est au-dessus de la page.
function isPageCovered(target: Element): boolean {
  if (document.querySelector('[role="dialog"], [role="alertdialog"]')) return true
  for (let element: Element | null = target; element && element !== document.body; element = element.parentElement) {
    if (getComputedStyle(element).position === 'fixed') return true
  }
  return false
}

// Panneau latéral ouvert et fermé au doigt : il suit le doigt, puis finit seul sa course.
export function useDrawerSwipe(options: DrawerSwipeOptions) {
  const openingDirection = options.side === 'left' ? 1 : -1

  // Tenu par le doigt : le panneau doit être affiché, même encore fermé.
  const dragging = ref(false)
  const followsFinger = ref(false)
  // Part visible du panneau, de 0 à 1 ; null : le style du panneau décide.
  const visibleRatio = ref<number | null>(null)
  let swipe: Swipe | null = null

  const panelStyle = computed<CSSProperties>(() => {
    if (visibleRatio.value === null) return {}
    const hidden = (visibleRatio.value - 1) * openingDirection * 100
    return { transform: `translateX(${hidden}%)`, ...(followsFinger.value ? { transition: 'none' } : {}) }
  })

  const overlayStyle = computed<CSSProperties>(() => {
    if (visibleRatio.value === null) return {}
    return { opacity: visibleRatio.value, ...(followsFinger.value ? { transition: 'none' } : {}) }
  })

  // Ouvert par un bouton après un geste : le style du panneau reprend la main.
  watch(options.isOpen, isOpen => {
    if (isOpen) visibleRatio.value = null
  })

  function onTouchStart(event: TouchEvent) {
    if (swipe) {
      // Deuxième doigt : zoom, pas un glissement.
      settle(options.isOpen())
      return
    }
    const touch = event.touches[0]
    const target = event.target
    if (event.touches.length !== 1 || !(target instanceof Element)) return
    if (touch.clientX < SCREEN_EDGE_PX || touch.clientX > window.innerWidth - SCREEN_EDGE_PX) return
    if (!options.isOpen() && (!options.canOpen() || isPageCovered(target))) return
    if (usesTouch(target)) return
    swipe = {
      touchId: touch.identifier,
      startX: touch.clientX,
      startY: touch.clientY,
      startedAt: event.timeStamp,
      lastX: touch.clientX,
      lastAt: event.timeStamp,
      velocity: 0,
      dragging: false
    }
  }

  function onTouchMove(event: TouchEvent) {
    if (!swipe) return
    const current = swipe
    const touch = Array.from(event.changedTouches).find(changed => changed.identifier === current.touchId)
    if (!touch) return

    if (!current.dragging && !startsDrag(current, touch, event)) return
    // Sans cela, le téléphone ferait défiler la page en même temps.
    if (event.cancelable) event.preventDefault()

    const elapsed = event.timeStamp - current.lastAt
    if (elapsed > 0) current.velocity = (touch.clientX - current.lastX) * openingDirection / elapsed
    current.lastX = touch.clientX
    current.lastAt = event.timeStamp

    const width = options.panel()?.offsetWidth
    const travelled = width ? (touch.clientX - current.startX) * openingDirection / width : 0
    visibleRatio.value = Math.min(1, Math.max(0, (options.isOpen() ? 1 : 0) + travelled))
  }

  // Vrai quand le doigt part de côté, dans le sens utile ; tout autre départ abandonne le geste.
  function startsDrag(current: Swipe, touch: Touch, event: TouchEvent): boolean {
    const x = touch.clientX - current.startX
    const y = touch.clientY - current.startY
    if (event.timeStamp - current.startedAt > HOLD_MS) {
      swipe = null
      return false
    }
    if (Math.max(Math.abs(x), Math.abs(y)) < DIRECTION_PX) return false

    const opens = x * openingDirection > 0
    if (Math.abs(x) <= Math.abs(y) || opens === options.isOpen()) {
      swipe = null
      return false
    }
    // Le panneau part de là où est le doigt, sans rattraper les premiers pixels.
    current.startX = touch.clientX
    current.dragging = true
    dragging.value = true
    followsFinger.value = true
    return true
  }

  function onTouchEnd(event: TouchEvent) {
    if (!swipe) return
    if (!swipe.dragging) {
      swipe = null
      return
    }
    // Le lâcher n'est pas un clic, ni sur la page ni à côté du panneau.
    if (event.cancelable) event.preventDefault()

    const isFlick = event.timeStamp - swipe.lastAt < FLICK_PAUSE_MS && Math.abs(swipe.velocity) > FLICK_PX_PER_MS
    const ratio = visibleRatio.value ?? 0
    const crossed = options.isOpen() ? ratio > 1 - OPENING_RATIO : ratio > OPENING_RATIO
    settle(isFlick ? swipe.velocity > 0 : crossed)
  }

  function onTouchCancel() {
    if (swipe) settle(options.isOpen())
  }

  async function settle(opened: boolean) {
    const wasDragging = swipe?.dragging ?? false
    swipe = null
    if (!wasDragging) return
    followsFinger.value = false
    visibleRatio.value = opened ? null : 0
    // La fin de course est appliquée avant que le panneau ne soit retiré de la page.
    await nextTick()
    dragging.value = false
    if (opened === options.isOpen()) return
    if (opened) options.open()
    else options.close()
  }

  onMounted(() => {
    // Sur window et en capture : avant le clic extérieur du panneau, qui le fermerait au lâcher.
    window.addEventListener('touchstart', onTouchStart, { capture: true, passive: true })
    window.addEventListener('touchmove', onTouchMove, { capture: true, passive: false })
    window.addEventListener('touchend', onTouchEnd, { capture: true, passive: false })
    window.addEventListener('touchcancel', onTouchCancel, { capture: true })
  })

  onBeforeUnmount(() => {
    window.removeEventListener('touchstart', onTouchStart, true)
    window.removeEventListener('touchmove', onTouchMove, true)
    window.removeEventListener('touchend', onTouchEnd, true)
    window.removeEventListener('touchcancel', onTouchCancel, true)
  })

  return { dragging, panelStyle, overlayStyle }
}
