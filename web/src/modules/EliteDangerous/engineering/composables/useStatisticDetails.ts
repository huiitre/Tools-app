import { ref } from 'vue'

const DETAILS_KEY = 'elite.engineering.statisticDetails'
const open = ref(localStorage.getItem(DETAILS_KEY) === 'true')

// Résistances et dégâts par type affichés ou non, partout où une fiche de vaisseau est montrée.
export function useStatisticDetails() {
  function toggle() {
    open.value = !open.value
    localStorage.setItem(DETAILS_KEY, String(open.value))
  }

  return { open, toggle }
}
