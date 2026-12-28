import { onBeforeUnmount, onMounted, ref, type Ref } from 'vue'

// Heure courante, rafraîchie tant que le composant est affiché : pour un temps restant qui avance seul.
export function useNow(intervalMs: number): Ref<number> {
  const now = ref(Date.now())
  let timer: ReturnType<typeof setInterval> | null = null
  onMounted(() => { timer = setInterval(() => { now.value = Date.now() }, intervalMs) })
  onBeforeUnmount(() => { if (timer) clearInterval(timer) })
  return now
}
