import { computed, type Ref } from 'vue'
import { useNavigationStore } from '@/modules/EliteDangerous/navigation/store/navigation.store'
import type { GalaxyPosition, SearchCriteria } from '../types/search.types'

// Départ d'une recherche, rempli avec la position du commandant. stored : départ gardé de la dernière fois.
export function useSearchOrigin(criteria: Ref<SearchCriteria>, stored: string | null) {
  const navigation = useNavigationStore()
  // Départ rempli par la page, et non tapé.
  let prefilledOrigin: string | null = null
  // La première position connue remplace le départ de la dernière fois.
  let previousOrigin = stored

  const origin = computed(() => criteria.value.origin?.trim() || navigation.currentSystem?.name || '')

  // À l'ouverture de la page seulement : un saut ne change pas le départ sous les yeux de l'utilisateur.
  // Position inconnue (navigateur, jeu jamais lancé) : le champ reste tel quel.
  function prefillOrigin() {
    const here = navigation.currentSystem?.name
    const typed = criteria.value.origin?.trim()
    if (!here || (typed && typed !== prefilledOrigin && typed !== previousOrigin)) return
    criteria.value.origin = here
    prefilledOrigin = here
    previousOrigin = null
  }

  // Départ à enregistrer : rempli par la page, il n'en fait pas partie et vaudra la position du moment.
  const originToSave = (typed: string | null) => typed === prefilledOrigin ? null : typed

  // Position lue dans le jeu : elle vaut aussi pour un système traversé que Spansh ne connaît pas encore.
  function knownPosition(name: string): GalaxyPosition | null {
    const known = navigation.arrivals.find(arrival => arrival.system.name.toLowerCase() === name.toLowerCase())?.system
    return known ? { x: known.x, y: known.y, z: known.z } : null
  }

  return { origin, prefillOrigin, originToSave, knownPosition }
}
