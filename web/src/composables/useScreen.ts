// src/composables/useScreen.ts
import { ref, onMounted, onBeforeUnmount } from 'vue'

const DESKTOP_MIN_WIDTH = 1280;
// Téléphone, ou tablette quelle que soit sa largeur ; un PC n'y entre qu'avec une fenêtre très étroite.
const COMPACT_QUERY = '(max-width: 768px), (pointer: coarse)'

export function useScreen() {
  const isDesktop = ref(window.innerWidth >= DESKTOP_MIN_WIDTH)
  const isCompact = ref(window.matchMedia(COMPACT_QUERY).matches)

  const onResize = () => {
    isDesktop.value = window.innerWidth >= DESKTOP_MIN_WIDTH
    isCompact.value = window.matchMedia(COMPACT_QUERY).matches
  }

  onMounted(() => window.addEventListener('resize', onResize))
  onBeforeUnmount(() => window.removeEventListener('resize', onResize))

  return { isDesktop, isCompact }
}
