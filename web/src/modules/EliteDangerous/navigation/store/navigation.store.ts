import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { DockedStation, JumpTarget, NearbyBody, StarSystem, SystemArrival } from '@/modules/EliteDangerous/navigation/types/navigation.types'
import type { NextJump, PlottedRoute } from '@/modules/EliteDangerous/navigation/types/plottedRoute.types'
import { describeNextJump } from '@/modules/EliteDangerous/navigation/utils/nextJump'

// Où est le commandant et où il va. Données du jeu, utilisables par n'importe quelle page Elite :
// ce store ne connaît ni la source de ces données, ni les pages qui les lisent.
export const useNavigationStore = defineStore('eliteNavigation', () => {
  // Systèmes traversés depuis le lancement du jeu, dans l'ordre.
  const arrivals = ref<SystemArrival[]>([])
  const nearbyBody = ref<NearbyBody | null>(null)
  const dockedStation = ref<DockedStation | null>(null)
  const jumpTarget = ref<JumpTarget | null>(null)
  const plottedRoute = ref<PlottedRoute | null>(null)
  // Début de la charge du FSD vers un autre système, jusqu'à l'arrivée ; null hors saut.
  const jumpStartedAt = ref<string | null>(null)
  // Système vers lequel le saut en cours emmène ; le jeu sélectionne le suivant pendant le tunnel.
  const jumpingTo = ref<JumpTarget | null>(null)
  const galaxyMapOpen = ref(false)

  const lastArrival = computed<SystemArrival | null>(() => arrivals.value[arrivals.value.length - 1] ?? null)
  const currentSystem = computed<StarSystem | null>(() => lastArrival.value?.system ?? null)
  const nextJump = computed<NextJump | null>(() => {
    const target = jumpingTo.value ?? jumpTarget.value
    return target ? describeNextJump(target, plottedRoute.value) : null
  })

  function arriveInSystem(arrival: SystemArrival) {
    if (currentSystem.value?.id64 !== arrival.system.id64) arrivals.value.push(arrival)
    nearbyBody.value = null
    dockedStation.value = null
    jumpStartedAt.value = null
    jumpingTo.value = null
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

  function startJump(timestamp: string, destination: JumpTarget) {
    jumpStartedAt.value = timestamp
    jumpingTo.value = destination
  }

  function cancelJump() {
    jumpStartedAt.value = null
    jumpingTo.value = null
  }

  function setGalaxyMapOpen(open: boolean) {
    galaxyMapOpen.value = open
  }

  function plotRoute(route: PlottedRoute) {
    plottedRoute.value = route.steps.length > 0 ? route : null
  }

  function reset() {
    arrivals.value = []
    nearbyBody.value = null
    dockedStation.value = null
    jumpTarget.value = null
    plottedRoute.value = null
    jumpStartedAt.value = null
    jumpingTo.value = null
    galaxyMapOpen.value = false
  }

  return {
    arrivals,
    lastArrival,
    currentSystem,
    nearbyBody,
    dockedStation,
    jumpTarget,
    plottedRoute,
    nextJump,
    jumpStartedAt,
    galaxyMapOpen,
    startJump,
    cancelJump,
    setGalaxyMapOpen,
    arriveInSystem,
    approachBody,
    leaveBody,
    dock,
    undock,
    selectJumpTarget,
    clearJumpTarget,
    plotRoute,
    reset,
  }
})
