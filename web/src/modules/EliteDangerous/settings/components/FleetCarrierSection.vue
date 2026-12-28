<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import toast from '@/services/toast'
import { fetchFleetCarrierSettings, updateFleetCarrierSettings } from '@/modules/EliteDangerous/fleetCarrier/fetch/fleetCarrier.fetch'
import type { FleetCarrierSettings } from '@/modules/EliteDangerous/fleetCarrier/types/fleetCarrier.types'
import { errorMessage } from '@/services/errorMessage'

// Bornes du catalogue de paramètres de l'API.
const MIN_MONTHS = 1
const MAX_MONTHS = 60

const settings = ref<FleetCarrierSettings | null>(null)
// Dernières valeurs enregistrées, pour n'activer le bouton que sur un changement.
const saved = ref<FleetCarrierSettings | null>(null)
const saving = ref(false)

const canSave = computed(() => {
  if (!settings.value || !saved.value || saving.value) return false
  return settings.value.balanceAlertEnabled !== saved.value.balanceAlertEnabled
    || settings.value.balanceThresholdMonths !== saved.value.balanceThresholdMonths
})

onMounted(async () => {
  try {
    const { data } = await fetchFleetCarrierSettings()
    settings.value = data
    saved.value = { ...data }
  } catch {
    toast.error('Erreur lors du chargement des réglages du fleet carrier')
  }
})

async function save() {
  if (!settings.value) return
  const sent = { ...settings.value }
  saving.value = true
  try {
    await updateFleetCarrierSettings(sent)
    saved.value = sent
    toast.success('Réglages du fleet carrier enregistrés')
  } catch (e) {
    toast.error(errorMessage(e, 'Enregistrement impossible'))
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section class="fleet-carrier-settings">
    <header class="section-header">
      <h3>Fleet carrier</h3>
      <p class="section-subtitle">Alerte quand la banque du carrier ne couvre plus assez de mois d'entretien.</p>
    </header>

    <form v-if="settings" class="card" @submit.prevent="save">
      <label class="threshold">
        Seuil d'alerte, en mois d'entretien
        <input v-model.number="settings.balanceThresholdMonths" type="number" :min="MIN_MONTHS" :max="MAX_MONTHS" step="1" required />
      </label>
      <label>
        <input v-model="settings.balanceAlertEnabled" type="checkbox" role="switch" />
        Me notifier chaque jeudi midi tant que le solde est sous le seuil
      </label>
      <p class="hint">Sans notification, la page Fleet carrier signale quand même un solde sous le seuil.</p>
      <button type="submit" :aria-busy="saving" :disabled="!canSave">Enregistrer</button>
    </form>
  </section>
</template>

<style lang="scss" scoped>
.section-header { margin-bottom: 1rem; }

.section-subtitle {
  margin: 0.25rem 0 0;
  opacity: 0.75;
  font-size: 0.9rem;
}

.card {
  margin: 0;
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  font-size: 0.85rem;
}

.threshold input {
  width: 6rem;
  height: 2rem;
  margin: 0.25rem 0 0.75rem;
  padding: 0 0.6rem;
  font-size: 0.85rem;
  display: block;
}

.hint { margin: 0.5rem 0 0.75rem; font-size: 0.8rem; color: var(--pico-muted-color); }

button {
  width: auto;
  height: 2rem;
  margin: 0;
  padding: 0 0.9rem;
  font-size: 0.85rem;
}
</style>
