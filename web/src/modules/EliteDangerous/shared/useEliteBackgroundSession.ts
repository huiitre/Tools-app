import { computed, watch } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import { RoleCode } from '@/modules/Auth/types/auth.types'
import { useEliteJournalStore } from './journal/journal.store'
import { connectNavigationToJournal } from './navigation/navigation.journal'

// Le journal est lu quelle que soit la page ouverte, tant que le compte connecté a le module Elite.
export function useEliteBackgroundSession() {
  if (!window.electron) return

  const auth = useAuthStore()
  const journal = useEliteJournalStore()
  const allowed = computed(() => !!auth.user && auth.hasModuleAccess('elite_dangerous', RoleCode.READ_ONLY))

  // Chaque domaine Elite branche ici son adaptateur.
  connectNavigationToJournal()

  watch(allowed, (now, before) => {
    if (now) journal.start()
    else if (before) journal.stop()
  }, { immediate: true })
}
