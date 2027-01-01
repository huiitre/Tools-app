import { onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import type { SearchPageStore } from './store/searchPage.types'

// Ouverture d'une page de recherche : départ, recherches enregistrées, recherche demandée par un bouton du site.
export function useSearchPage(store: SearchPageStore) {
  const navigation = useNavigationStore()
  const route = useRoute()
  const router = useRouter()

  async function search() {
    if (!store.origin) {
      toast.warning('Indique un système de départ')
      return
    }
    try {
      await store.run()
    } catch (error) {
      toast.error(errorMessage(error, 'Erreur lors de la recherche'))
    }
  }

  // Bouton du site : la recherche demandée est ouverte et lancée. L'adresse est vidée, un rechargement ne la relance pas.
  async function openRequested() {
    const code = route.query.search
    if (typeof code !== 'string') return
    await router.replace({ query: {} })
    const requested = store.searches.find(search => search.code === code)
    if (!requested) {
      toast.warning("Cette recherche n'existe plus")
      return
    }
    store.applySearch(requested)
    await search()
  }

  // Page ouverte avant la fin de la lecture du journal : le départ se remplit dès que la position est connue, une seule fois.
  store.prefillOrigin()
  if (!navigation.currentSystem) watch(() => navigation.currentSystem, store.prefillOrigin, { once: true })

  onMounted(async () => {
    try {
      await store.loadSearches()
    } catch {
      toast.error('Erreur lors du chargement des recherches enregistrées')
      return
    }
    await openRequested()
  })

  return { search }
}
