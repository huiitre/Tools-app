import { ref } from 'vue'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

// Enregistrement ou suppression : bloque le formulaire pendant l'appel et annonce le résultat.
export function useEntryAction() {
  const busy = ref(false)

  // Vrai si l'action a réussi.
  async function run(action: () => Promise<void>, done: string, failed: string): Promise<boolean> {
    busy.value = true
    try {
      await action()
      toast.success(done)
      return true
    } catch (error: any) {
      toast.error(errorMessage(error, failed))
      return false
    } finally {
      busy.value = false
    }
  }

  return { busy, run }
}
