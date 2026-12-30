<script setup lang="ts">
import { computed, ref } from 'vue'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'
import SettingField from './SettingField.vue'
import { updateModuleSettings } from './moduleSettings.fetch'
import type { SettingSection, SettingValue } from './moduleSettings.types'

const props = defineProps<{ moduleCode: string; section: SettingSection }>()

const valuesOf = (section: SettingSection): Record<string, SettingValue> =>
  Object.fromEntries(section.settings.map(setting => [setting.code, setting.value]))

const values = ref(valuesOf(props.section))
// Dernières valeurs enregistrées, pour n'envoyer que ce qui a changé.
const saved = ref(valuesOf(props.section))
const saving = ref(false)

const changes = computed(() =>
  Object.fromEntries(Object.entries(values.value).filter(([code, value]) => value !== saved.value[code])))
const canSave = computed(() => !saving.value && Object.keys(changes.value).length > 0)

async function save() {
  const sent = changes.value
  saving.value = true
  try {
    await updateModuleSettings(props.moduleCode, sent)
    saved.value = { ...saved.value, ...sent }
    toast.success('Paramètres enregistrés')
  } catch (e) {
    toast.error(errorMessage(e, 'Enregistrement impossible'))
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <section>
    <h3>{{ section.title }}</h3>
    <form class="card" @submit.prevent="save">
      <SettingField v-for="setting in section.settings" :key="setting.code" v-model="values[setting.code]" :setting="setting" />
      <button type="submit" :aria-busy="saving" :disabled="!canSave">Enregistrer</button>
    </form>
  </section>
</template>

<style lang="scss" scoped>
h3 { margin-bottom: 1rem; }

.card {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 1rem;
  margin: 0;
  padding: 1rem;
  background: var(--pico-card-background-color);
  border: 1px solid var(--pico-card-border-color);
  border-radius: var(--pico-border-radius);
  font-size: 0.85rem;
}

button {
  width: auto;
  height: 2rem;
  margin: 0;
  padding: 0 0.9rem;
  font-size: 0.85rem;
}
</style>
