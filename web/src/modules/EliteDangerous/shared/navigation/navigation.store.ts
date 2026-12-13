import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { DockedStation, JumpTarget, NearbyBody, StarSystem, SystemArrival } from './navigation.types'

// Où est le commandant et où il va. Données du jeu, utilisables par n'importe quelle page Elite :
// ce store ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useNavigationStore = defineStore('eliteNavigation', () => {
  // Systèmes traversés depuis le lancement du jeu, dans l'ordre.
  const arrivals = ref<SystemArrival[]>([])
  const nearbyBody = ref<NearbyBody | null>(null)
  const dockedStation = ref<DockedStation | null>(null)
  const jumpTarget = ref<JumpTarget | null>(null)

  const lastArrival = computed<SystemArrival | null>(() => arrivals.value[arrivals.value.length - 1] ?? null)
  const currentSystem = computed<StarSystem | null>(() => lastArrival.value?.system ?? null)

  function arriveInSystem(arrival: SystemArrival) {
    if (currentSystem.value?.id64 !== arrival.system.id64) arrivals.value.push(arrival)
    nearbyBody.value = null
    dockedStation.value = null
    // Le jeu peut annoncer le saut suivant avant l'arrivée : seule la cible atteinte est effacée.
    if (jumpTarget.value?.id64 === arrival.system.id64) jumpTarget.value = null
  }

  function approachBody(body: NearbyBody) {
    nearbyBody.value = body
  }

  function leaveBody() {
    nearbyBody.value = null
  }

  function dock(station: DockedStation) {
    dockedStation.value = station
  }

  function undock() {
    dockedStation.value = null
  }

  function selectJumpTarget(target: JumpTarget) {
    jumpTarget.value = target
  }

  function clearJumpTarget() {
    jumpTarget.value = null
  }

  function reset() {
    arrivals.value = []
    nearbyBody.value = null
    dockedStation.value = null
    jumpTarget.value = null
  }

  return {
    arrivals,
    lastArrival,
    currentSystem,
    nearbyBody,
    dockedStation,
    jumpTarget,
    arriveInSystem,
    approachBody,
    leaveBody,
    dock,
    undock,
    selectJumpTarget,
    clearJumpTarget,
    reset,
  }
})
