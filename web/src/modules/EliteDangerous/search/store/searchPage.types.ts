import type { CreatedItinerary, ResultSystem, SavedSearch } from '../types/search.types'

// Ce que les composants communs attendent du store d'une recherche, quel que soit ce qu'elle cherche.
export interface SearchPageStore {
  searches: SavedSearch[]
  activeSearch: SavedSearch | null
  activeSearchChanged: boolean
  origin: string
  searchedFrom: string
  chosenSystems: ResultSystem[]
  prefillOrigin: () => void
  loadSearches: () => Promise<void>
  applySearch: (search: SavedSearch) => void
  saveAs: (name: string, system: boolean) => Promise<void>
  updateActive: () => Promise<void>
  removeActive: () => Promise<void>
  run: () => Promise<void>
  createItinerary: (name: string, range: number) => Promise<CreatedItinerary>
}
