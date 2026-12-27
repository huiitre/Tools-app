<script setup lang="ts">
import { ref } from 'vue'
import BaseModal from '@/components/ui/BaseModal.vue'

// Fenêtre de modification d'une pesée ou d'un repas : formulaire (slot) et suppression à confirmer.
defineProps<{ title: string; busy: boolean }>()
const emit = defineEmits<{ (e: 'close'): void; (e: 'remove'): void }>()

const confirming = ref(false)
</script>

<template>
  <BaseModal :title="title" :locked="busy" @close="emit('close')">
    <slot />
    <template #footer>
      <template v-if="confirming">
        <span>Supprimer définitivement ?</span>
        <button type="button" class="secondary" :disabled="busy" @click="confirming = false">Annuler</button>
        <button type="button" class="danger" :disabled="busy" @click="emit('remove')">Supprimer</button>
      </template>
      <button v-else type="button" class="delete" :disabled="busy" @click="confirming = true">
        <i class="mdi mdi-trash-can-outline" aria-hidden="true" /> Supprimer
      </button>
    </template>
  </BaseModal>
</template>

<style lang="scss" scoped>
.delete {
  background: transparent;
  border: 0;
  padding: 0.25rem 0;
  color: var(--pico-del-color);
  font-size: 0.875rem;
}

.danger { background: var(--pico-del-color); border-color: var(--pico-del-color); color: #fff; }

span { font-size: 0.875rem; }
</style>
