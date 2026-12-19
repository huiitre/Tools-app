import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import type { ItineraryDetail, ItinerarySummary, ItineraryRouteData, ItineraryTracking } from '../types/itinerary.types'
import * as itineraryFetch from '../fetch/itinerary.fetch'
import { routeSystems } from '../utils/itineraryRoute'
import { copyText } from '../utils/itineraryClipboard'
import { isRoutePaused, setRoutePaused } from '../utils/itineraryPausedRoutes'
import { stepAfterArrival, trackingFrom } from '../utils/itineraryProgress'
import { useNavigationStore } from '@/modules/EliteDangerous/shared/navigation/navigation.store'
import toast from '@/services/toast'

const SAVE_DELAY_MS = 350

export const useItineraryStore = defineStore('itinerary', () => {
  const itineraries = ref<ItinerarySummary[]>([])
  const currentItinerary = ref<ItineraryDetail | null>(null)
  const loading = ref(false)
  // Itinéraire suivi en jeu : survit au changement de page et au retour à la liste.
  const trackedItinerary = ref<ItineraryDetail | null>(null)
  // Itinéraire affiché hors de la page (ex. overlay), suivi ou non.
  const displayedItinerary = ref<ItineraryDetail | null>(null)
  const navigation = useNavigationStore()
  const displayedTracking = computed<ItineraryTracking | null>(() => {
    const itinerary = displayedItinerary.value
    if (!itinerary) return null
    return trackingFrom(
      routeSystems(itinerary),
      itinerary.currentSystemIndex,
      itinerary.currentBodiesDone,
      navigation.currentSystem,
      isTracked(itinerary.id),
    )
  })
  let saveTimer: ReturnType<typeof setTimeout> | null = null

  async function fetchItineraries() {
    loading.value = true
    try {
      const { data } = await itineraryFetch.fetchItineraries()
      itineraries.value = data
    } finally {
      loading.value = false
    }
  }

  async function loadItinerary(id: string) {
    // Même objet que l'itinéraire suivi ou affiché : une case cochée d'un côté se voit aussitôt de l'autre.
    const alreadyLoaded = [trackedItinerary.value, displayedItinerary.value].find(e => e?.id === id)
    if (alreadyLoaded) {
      currentItinerary.value = alreadyLoaded
      return
    }
    loading.value = true
    try {
      const { data } = await itineraryFetch.fetchItinerary(id)
      const parsed: ItineraryRouteData = JSON.parse(data.routeData)
      currentItinerary.value = { ...data, parsedRouteData: parsed }
    } finally {
      loading.value = false
    }
  }

  function closeItinerary() {
    currentItinerary.value = null
  }

  function applyProgress(itinerary: ItineraryDetail, systemIndex: number, bodiesDone: number[]) {
    itinerary.currentSystemIndex = systemIndex
    itinerary.currentBodiesDone = bodiesDone
    itinerary.updatedAt = new Date().toISOString()
    const summary = itineraries.value.find(e => e.id === itinerary.id)
    if (summary) summary.currentSystemIndex = systemIndex
  }

  async function saveProgress(itinerary: ItineraryDetail, systemIndex: number, bodiesDone: number[]) {
    applyProgress(itinerary, systemIndex, bodiesDone)
    await itineraryFetch.updateProgress(itinerary.id, systemIndex, bodiesDone)
  }

  // Affiché tout de suite, enregistré après une courte pause : plusieurs cases cochées d'affilée font un seul appel.
  function scheduleSave(itinerary: ItineraryDetail, systemIndex: number, bodiesDone: number[]) {
    applyProgress(itinerary, systemIndex, bodiesDone)
    if (saveTimer) clearTimeout(saveTimer)
    saveTimer = setTimeout(async () => {
      try { await itineraryFetch.updateProgress(itinerary.id, itinerary.currentSystemIndex, itinerary.currentBodiesDone) }
      catch { toast.error('Erreur lors de la sauvegarde') }
    }, SAVE_DELAY_MS)
  }

  // Le nom de l'étape suivante part dans le presse-papiers, prêt à coller dans la carte de la galaxie.
  function copyNextSystem(itinerary: ItineraryDetail, systemIndex: number) {
    const next = routeSystems(itinerary)[systemIndex + 1]
    if (next) copyText(next.name)
  }

  // Coche ou décoche une planète du système en cours, sans jamais changer de système.
  function checkBody(itinerary: ItineraryDetail, systemIndex: number, bodyId: number, checked: boolean) {
    if (systemIndex !== itinerary.currentSystemIndex) return
    const bodies = itinerary.currentBodiesDone.filter(id => id !== bodyId)
    if (checked) bodies.push(bodyId)
    scheduleSave(itinerary, systemIndex, bodies)
  }

  // Depuis la page, cocher la dernière planète termine le système.
  function toggleBody(itinerary: ItineraryDetail, systemIndex: number, bodyId: number, checked: boolean) {
    if (systemIndex !== itinerary.currentSystemIndex) return
    checkBody(itinerary, systemIndex, bodyId, checked)
    if (!checked) return
    const allDone = routeSystems(itinerary)[systemIndex]?.bodies.every(b => itinerary.currentBodiesDone.includes(b.id64))
    if (allDone) completeSystem(itinerary, systemIndex)
    else copyNextSystem(itinerary, systemIndex)
  }

  function completeSystem(itinerary: ItineraryDetail, systemIndex: number) {
    if (systemIndex !== itinerary.currentSystemIndex) return
    copyNextSystem(itinerary, systemIndex)
    scheduleSave(itinerary, systemIndex + 1, [])
  }

  function isTracked(id: string): boolean {
    return trackedItinerary.value?.id === id
  }

  function isDisplayed(id: string): boolean {
    return displayedItinerary.value?.id === id
  }

  // Afficher ou masquer un itinéraire ne change rien à son suivi.
  function displayItinerary(itinerary: ItineraryDetail) {
    displayedItinerary.value = itinerary
  }

  function hideItinerary() {
    displayedItinerary.value = null
  }

  // Un seul itinéraire suivi à la fois : en suivre un autre remplace le précédent.
  function trackItinerary(itinerary: ItineraryDetail) {
    trackedItinerary.value = itinerary
    if (!isRoutePaused(itinerary.id)) {
      catchUp(trackedItinerary.value)
      return
    }
    // Reprise après un arrêt : la route repart d'où elle était ; l'enregistrer périme les sauts faits entre-temps.
    setRoutePaused(itinerary.id, false)
    scheduleSave(trackedItinerary.value, itinerary.currentSystemIndex, itinerary.currentBodiesDone)
  }

  // À l'ouverture d'une route : suivie d'office, sauf si l'utilisateur a arrêté son suivi.
  function trackUnlessPaused(itinerary: ItineraryDetail) {
    if (!isRoutePaused(itinerary.id)) trackItinerary(itinerary)
  }

  // Au démarrage du suivi, sans rien copier : rejoue les arrivées survenues depuis la dernière sauvegarde.
  function catchUp(itinerary: ItineraryDetail) {
    const systems = routeSystems(itinerary)
    const savedAt = Date.parse(itinerary.updatedAt)
    let stepIndex = itinerary.currentSystemIndex

    for (const arrival of navigation.arrivals) {
      if (Date.parse(arrival.arrivedAt) > savedAt) stepIndex = stepAfterArrival(systems, stepIndex, arrival.system.id64)
    }
    if (stepIndex !== itinerary.currentSystemIndex) scheduleSave(itinerary, stepIndex, [])
  }

  // Le commandant est arrivé dans un système : sur l'étape en cours ou la suivante, le nom d'après est prêt à coller.
  function followArrival(itinerary: ItineraryDetail, arrivedSystemId: number, byJump: boolean) {
    const systems = routeSystems(itinerary)
    const stepIndex = stepAfterArrival(systems, itinerary.currentSystemIndex, arrivedSystemId)
    if (stepIndex !== itinerary.currentSystemIndex) scheduleSave(itinerary, stepIndex, [])
    if (byJump && systems[stepIndex]?.id64 === arrivedSystemId) copyNextSystem(itinerary, stepIndex)
  }

  // Synchrone : chaque arrivée est traitée, même si plusieurs sont lues d'un coup.
  watch(() => navigation.lastArrival, (arrival, previous) => {
    if (!arrival?.live || !trackedItinerary.value) return
    // Sans arrivée précédente, ce n'est pas un saut mais une connexion au jeu.
    followArrival(trackedItinerary.value, arrival.system.id64, previous !== null)
  }, { flush: 'sync' })

  // Arrêt demandé par l'utilisateur : la route ne sera plus suivie tant qu'il ne la reprend pas.
  function stopTracking() {
    if (!trackedItinerary.value) return
    setRoutePaused(trackedItinerary.value.id, true)
    trackedItinerary.value = null
  }

  async function importItinerary(formData: FormData): Promise<string> {
    const { data } = await itineraryFetch.importItinerary(formData)
    await fetchItineraries()
    return data.id
  }

  async function renameItinerary(id: string, name: string) {
    await itineraryFetch.renameItinerary(id, name)
    const summary = itineraries.value.find(e => e.id === id)
    if (summary) summary.name = name
    if (currentItinerary.value?.id === id) currentItinerary.value.name = name
    if (trackedItinerary.value?.id === id) trackedItinerary.value.name = name
    if (displayedItinerary.value?.id === id) displayedItinerary.value.name = name
  }

  async function exportItinerary(id: string, filename: string) {
    const response = await itineraryFetch.exportItinerary(id)
    const url = URL.createObjectURL(new Blob([response.data]))
    const a = document.createElement('a')
    a.href = url
    a.download = filename
    a.click()
    URL.revokeObjectURL(url)
  }

  async function removeItinerary(id: string) {
    await itineraryFetch.deleteItinerary(id)
    itineraries.value = itineraries.value.filter(e => e.id !== id)
    if (currentItinerary.value?.id === id) currentItinerary.value = null
    if (trackedItinerary.value?.id === id) trackedItinerary.value = null
    if (displayedItinerary.value?.id === id) displayedItinerary.value = null
    setRoutePaused(id, false)
  }

  return {
    itineraries,
    currentItinerary,
    trackedItinerary,
    displayedItinerary,
    displayedTracking,
    loading,
    fetchItineraries,
    loadItinerary,
    closeItinerary,
    saveProgress,
    checkBody,
    toggleBody,
    completeSystem,
    isTracked,
    isDisplayed,
    displayItinerary,
    hideItinerary,
    trackItinerary,
    trackUnlessPaused,
    stopTracking,
    importItinerary,
    renameItinerary,
    exportItinerary,
    removeItinerary,
  }
})