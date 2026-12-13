import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import type { R2rExpeditionDetail, R2rExpeditionSummary, R2rRouteData, R2rStep } from '../types/r2r.types'
import * as r2rFetch from '../fetch/r2r.fetch'
import { currentStep, routeSystems } from '../utils/r2rRoute'
import { copyText } from '../utils/r2rClipboard'
import toast from '@/services/toast'

const SAVE_DELAY_MS = 350

export const useR2rStore = defineStore('r2r', () => {
  const expeditions = ref<R2rExpeditionSummary[]>([])
  const currentExpedition = ref<R2rExpeditionDetail | null>(null)
  const loading = ref(false)
  // Expédition suivie en jeu : survit au changement de page et au retour à la liste.
  const trackedExpedition = ref<R2rExpeditionDetail | null>(null)
  const trackedStep = computed<R2rStep | null>(() => trackedExpedition.value ? currentStep(trackedExpedition.value) : null)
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
    // Même objet que l'expédition suivie : une case cochée d'un côté se voit aussitôt de l'autre.
    if (trackedExpedition.value?.id === id) {
      currentExpedition.value = trackedExpedition.value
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

  // Valider une planète ou un système prépare le saut suivant : son nom part dans le presse-papiers.
  function copyNextSystem(expedition: R2rExpeditionDetail, systemIndex: number) {
    const next = routeSystems(expedition)[systemIndex + 1]
    if (next) copyText(next.name)
  }

  // Une planète cochée sur le système en cours ; la dernière fait passer au système suivant.
  function toggleBody(expedition: R2rExpeditionDetail, systemIndex: number, bodyId: number, checked: boolean) {
    if (systemIndex !== expedition.currentSystemIndex) return
    const bodies = [...expedition.currentBodiesDone]

    if (checked) {
      if (!bodies.includes(bodyId)) bodies.push(bodyId)
      copyNextSystem(expedition, systemIndex)
      const allDone = routeSystems(expedition)[systemIndex]?.bodies.every(b => bodies.includes(b.id64))
      if (allDone) { scheduleSave(expedition, systemIndex + 1, []); return }
    } else {
      const i = bodies.indexOf(bodyId)
      if (i !== -1) bodies.splice(i, 1)
    }
    scheduleSave(expedition, systemIndex, bodies)
  }

  function completeSystem(expedition: R2rExpeditionDetail, systemIndex: number) {
    if (systemIndex !== expedition.currentSystemIndex) return
    copyNextSystem(expedition, systemIndex)
    scheduleSave(expedition, systemIndex + 1, [])
  }

  function isTracked(id: string): boolean {
    return trackedExpedition.value?.id === id
  }

  // Une seule expédition suivie à la fois : en suivre une autre remplace la précédente.
  function trackExpedition(expedition: R2rExpeditionDetail) {
    trackedExpedition.value = expedition
  }

  function stopTracking() {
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
  }

  return {
    expeditions,
    currentExpedition,
    trackedExpedition,
    trackedStep,
    loading,
    fetchExpeditions,
    loadExpedition,
    closeExpedition,
    saveProgress,
    toggleBody,
    completeSystem,
    isTracked,
    trackExpedition,
    stopTracking,
    importExpedition,
    renameExpedition,
    exportExpedition,
    removeExpedition,
  }
})