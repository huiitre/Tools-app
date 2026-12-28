<script setup lang="ts">
import { computed, ref } from 'vue'
import BaseModal from '@/components/ui/BaseModal.vue'
import { useBourseStore } from '../store/bourse.store'
import type { AccountKind } from '../types/bourse.types'
import toast from '@/services/toast'
import { errorMessage } from '@/services/errorMessage'

const emit = defineEmits<{ (e: 'close'): void }>()
const store = useBourseStore()

const broker = ref(store.brokers[0]?.code ?? '')
const kind = ref<AccountKind>('PEA')
const label = ref('')
const openedOn = ref('')
const saving = ref(false)
const error = ref<string | null>(null)
const today = new Date().toISOString().slice(0, 10)

const canSave = computed(() => !!broker.value && !!label.value.trim() && !!openedOn.value && !saving.value)

async function save() {
  if (!canSave.value) return
  saving.value = true
  error.value = null
  try {
    await store.createAccount({ broker: broker.value, kind: kind.value, label: label.value.trim(), openedOn: openedOn.value })
    toast.success('Compte créé')
    emit('close')
  } catch (e: any) {
    error.value = errorMessage(e, 'Création impossible')
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <BaseModal title="Nouveau compte titres" @close="emit('close')">
    <label>
      Courtier
      <select v-model="broker">
        <option v-for="b in store.brokers" :key="b.code" :value="b.code">{{ b.name }}</option>
      </select>
    </label>
    <label>
      Type
      <select v-model="kind">
        <option value="PEA">PEA</option>
        <option value="CTO">Compte-titres ordinaire</option>
      </select>
    </label>
    <label>
      Nom
      <input v-model="label" type="text" maxlength="100" placeholder="Mon PEA" @keydown.enter="save" />
    </label>
    <label>
      Date d'ouverture <small>(point de départ des 5 ans du PEA)</small>
      <input v-model="openedOn" type="date" :max="today" />
    </label>
    <p class="hint">Le numéro de compte n'est jamais demandé ni conservé.</p>

    <template #footer>
      <span v-if="error" class="error" role="alert">{{ error }}</span>
      <button class="secondary" type="button" :disabled="saving" @click="emit('close')">Annuler</button>
      <button type="button" :aria-busy="saving" :disabled="!canSave" @click="save">Créer</button>
    </template>
  </BaseModal>
</template>

<style lang="scss" scoped>
.hint { margin: 0; font-size: 0.8rem; color: var(--pico-muted-color); }
.error { margin-right: auto; font-size: 0.85rem; color: var(--pico-del-color); }
</style>
