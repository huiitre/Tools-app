import { defineStore } from 'pinia'
import { computed, ref, watch } from 'vue'
import type { R2rExpeditionDetail, R2rExpeditionSummary, R2rRouteData, R2rTracking } from '../types/r2r.types'
import * as r2rFetch from '../fetch/r2r.fetch'
import { routeSystems } from '../utils/r2rRoute'
import { copyText } from '../utils/r2rClipboard'
import { isRoutePaused, setRoutePaused } from '../utils/r2rPausedRoutes'
import { stepAfterArrival, trackingFrom } from '../utils/r2rProgress'
import { useNavigationStore } from '@/modules/EliteDangerous/shared/navigation/navigation.store'
import toast from '@/services/toast'

const SAVE_DELAY_MS = 350

export const useR2rStore = defineStore('r2r', () => {
  const expeditions = ref<R2rExpeditionSummary[]>([])
  const currentExpedition = ref<R2rExpeditionDetail | null>(null)
  const loading = ref(false)
  // Expédition suivie en jeu : survit au changement de page et au retour à la liste.
  const trackedExpedition = ref<R2rExpeditionDetail | null>(null)
  // Expédition affichée hors de la page (ex. overlay), suivie ou non.
  const displayedExpedition = ref<R2rExpeditionDetail | null>(null)
  const navigation = useNavigationStore()
  const displayedTracking = computed<R2rTracking | null>(() => {
    const expedition = displayedExpedition.value
    if (!expedition) return null
    return trackingFrom(
      routeSystems(expedition),
      expedition.currentSystemIndex,
      expedition.currentBodiesDone,
      navigation.currentSystem,
      isTracked(expedition.id),
    )
  })
  let saveTimer: ReturnType<typeof setTimeout> | null = null

  async function fetchExpeditions() {
    loading.value = true
    try {
      const { data } = await r2rFetch.fetchExpeditions()
      expeditions.value = data
    } finally {
      loading.value = false
    }
  }

  async function loadExpedition(id: string) {
    // Même objet que l'expédition suivie ou affichée : une case cochée d'un côté se voit aussitôt de l'autre.
    const alreadyLoaded = [trackedExpedition.value, displayedExpedition.value].find(e => e?.id === id)
    if (alreadyLoaded) {
      currentExpedition.value = alreadyLoaded
      return
    }
    loading.value = true
    try {
      const { data } = await r2rFetch.fetchExpedition(id)
      const parsed: R2rRouteData = JSON.parse(data.routeData)
      currentExpedition.value = { ...data, parsedRouteData: parsed }
    } finally {
      loading.value = false
    }
  }

  function closeExpedition() {
    currentExpedition.value = null
  }

  function applyProgress(expedition: R2rExpeditionDetail, systemIndex: number, bodiesDone: number[]) {
    expedition.currentSystemIndex = systemIndex
    expedition.currentBodiesDone = bodiesDone
    expedition.updatedAt = new Date().toISOString()
    const summary = expeditions.value.find(e => e.id === expedition.id)
    if (summary) summary.currentSystemIndex = systemIndex
  }

  async function saveProgress(expedition: R2rExpeditionDetail, systemIndex: number, bodiesDone: number[]) {
    applyProgress(expedition, systemIndex, bodiesDone)
    await r2rFetch.updateProgress(expedition.id, systemIndex, bodiesDone)
  }

  // Affiché tout de suite, enregistré après une courte pause : plusieurs cases cochées d'affilée font un seul appel.
  function scheduleSave(expedition: R2rExpeditionDetail, systemIndex: number, bodiesDone: number[]) {
    applyProgress(expedition, systemIndex, bodiesDone)
    if (saveTimer) clearTimeout(saveTimer)
    saveTimer = setTimeout(async () => {
      try { await r2rFetch.updateProgress(expedition.id, expedition.currentSystemIndex, expedition.currentBodiesDone) }
      catch { toast.error('Erreur lors de la sauvegarde') }
    }, SAVE_DELAY_MS)
  }

  // Le nom de l'étape suivante part dans le presse-papiers, prêt à coller dans la carte de la galaxie.
  function copyNextSystem(expedition: R2rExpeditionDetail, systemIndex: number) {
    const next = routeSystems(expedition)[systemIndex + 1]
    if (next) copyText(next.name)
  }

  // Coche ou décoche une planète du système en cours, sans jamais changer de système.
  function checkBody(expedition: R2rExpeditionDetail, systemIndex: number, bodyId: number, checked: boolean) {
    if (systemIndex !== expedition.currentSystemIndex) return
    const bodies = expedition.currentBodiesDone.filter(id => id !== bodyId)
    if (checked) bodies.push(bodyId)
    scheduleSave(expedition, systemIndex, bodies)
  }

  // Depuis la page, cocher la dernière planète termine le système.
  function toggleBody(expedition: R2rExpeditionDetail, systemIndex: number, bodyId: number, checked: boolean) {
    if (systemIndex !== expedition.currentSystemIndex) return
    checkBody(expedition, systemIndex, bodyId, checked)
    if (!checked) return
    const allDone = routeSystems(expedition)[systemIndex]?.bodies.every(b => expedition.currentBodiesDone.includes(b.id64))
    if (allDone) completeSystem(expedition, systemIndex)
    else copyNextSystem(expedition, systemIndex)
  }

  function completeSystem(expedition: R2rExpeditionDetail, systemIndex: number) {
    if (systemIndex !== expedition.currentSystemIndex) return
    copyNextSystem(expedition, systemIndex)
    scheduleSave(expedition, systemIndex + 1, [])
  }

  function isTracked(id: string): boolean {
    return trackedExpedition.value?.id === id
  }

  function isDisplayed(id: string): boolean {
    return displayedExpedition.value?.id === id
  }

  // Afficher ou masquer une expédition ne change rien à son suivi.
  function displayExpedition(expedition: R2rExpeditionDetail) {
    displayedExpedition.value = expedition
  }

  function hideExpedition() {
    displayedExpedition.value = null
  }

  // Une seule expédition suivie à la fois : en suivre une autre remplace la précédente.
  function trackExpedition(expedition: R2rExpeditionDetail) {
    trackedExpedition.value = expedition
    if (!isRoutePaused(expedition.id)) {
      catchUp(trackedExpedition.value)
      return
    }
    // Reprise après un arrêt : la route repart d'où elle était ; l'enregistrer périme les sauts faits entre-temps.
    setRoutePaused(expedition.id, false)
    scheduleSave(trackedExpedition.value, expedition.currentSystemIndex, expedition.currentBodiesDone)
  }

  // À l'ouverture d'une route : suivie d'office, sauf si l'utilisateur a arrêté son suivi.
  function trackUnlessPaused(expedition: R2rExpeditionDetail) {
    if (!isRoutePaused(expedition.id)) trackExpedition(expedition)
  }

  // Au démarrage du suivi, sans rien copier : rejoue les arrivées survenues depuis la dernière sauvegarde.
  function catchUp(expedition: R2rExpeditionDetail) {
    const systems = routeSystems(expedition)
    const savedAt = Date.parse(expedition.updatedAt)
    let stepIndex = expedition.currentSystemIndex

    for (const arrival of navigation.arrivals) {
      if (Date.parse(arrival.arrivedAt) > savedAt) stepIndex = stepAfterArrival(systems, stepIndex, arrival.system.id64)
    }
    if (stepIndex !== expedition.currentSystemIndex) scheduleSave(expedition, stepIndex, [])
  }

  // Le commandant est arrivé dans un système : sur l'étape en cours ou la suivante, le nom d'après est prêt à coller.
  function followArrival(expedition: R2rExpeditionDetail, arrivedSystemId: number, byJump: boolean) {
    const systems = routeSystems(expedition)
    const stepIndex = stepAfterArrival(systems, expedition.currentSystemIndex, arrivedSystemId)
    if (stepIndex !== expedition.currentSystemIndex) scheduleSave(expedition, stepIndex, [])
    if (byJump && systems[stepIndex]?.id64 === arrivedSystemId) copyNextSystem(expedition, stepIndex)
  }

  // Synchrone : chaque arrivée est traitée, même si plusieurs sont lues d'un coup.
  watch(() => navigation.lastArrival, (arrival, previous) => {
    if (!arrival?.live || !trackedExpedition.value) return
    // Sans arrivée précédente, ce n'est pas un saut mais une connexion au jeu.
    followArrival(trackedExpedition.value, arrival.system.id64, previous !== null)
  }, { flush: 'sync' })

  // Arrêt demandé par l'utilisateur : la route ne sera plus suivie tant qu'il ne la reprend pas.
  function stopTracking() {
    if (!trackedExpedition.value) return
    setRoutePaused(trackedExpedition.value.id, true)
    trackedExpedition.value = null
  }

  async function importExpedition(formData: FormData): Promise<string> {
    const { data } = await r2rFetch.importExpedition(formData)
    await fetchExpeditions()
    return data.id
  }

  async function renameExpedition(id: string, name: string) {
    await r2rFetch.renameExpedition(id, name)
    const summary = expeditions.value.find(e => e.id === id)
    if (summary) summary.name = name
    if (currentExpedition.value?.id === id) currentExpedition.value.name = name
    if (trackedExpedition.value?.id === id) trackedExpedition.value.name = name
    if (displayedExpedition.value?.id === id) displayedExpedition.value.name = name
  }

  async function exportExpedition(id: string, filename: string) {
    const response = await r2rFetch.exportExpedition(id)
    const url = URL.createObjectURL(new Blob([response.data]))
    const a = document.createElement('a')
    a.href = url
    a.download = filename
    a.click()
    URL.revokeObjectURL(url)
  }

  async function removeExpedition(id: string) {
    await r2rFetch.deleteExpedition(id)
    expeditions.value = expeditions.value.filter(e => e.id !== id)
    if (currentExpedition.value?.id === id) currentExpedition.value = null
    if (trackedExpedition.value?.id === id) trackedExpedition.value = null
    if (displayedExpedition.value?.id === id) displayedExpedition.value = null
    setRoutePaused(id, false)
  }

  return {
    expeditions,
    currentExpedition,
    trackedExpedition,
    displayedExpedition,
    displayedTracking,
    loading,
    fetchExpeditions,
    loadExpedition,
    closeExpedition,
    saveProgress,
    checkBody,
    toggleBody,
    completeSystem,
    isTracked,
    isDisplayed,
    displayExpedition,
    hideExpedition,
    trackExpedition,
    trackUnlessPaused,
    stopTracking,
    importExpedition,
    renameExpedition,
    exportExpedition,
    removeExpedition,
  }
})