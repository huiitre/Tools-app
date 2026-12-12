<script setup lang="ts">
import { ref } from 'vue'
import { useOverlayContent } from '../composables/useOverlayContent'

defineProps<{ message?: string }>()

const { emit } = useOverlayContent()
const last = ref('Aucun clic')

function answer(value: string) {
  last.value = `Envoyé : ${value}`
  emit('answer', value)
}
</script>

<template>
  <div class="demo">
    <div>{{ message ?? 'Overlay de démonstration' }}</div>
    <div class="buttons">
      <button @click="answer('Oui')">Oui</button>
      <button @click="answer('Non')">Non</button>
    </div>
    <div class="last">{{ last }}</div>
  </div>
</template>

<style lang="scss" scoped>
.buttons { display: flex; gap: 6px; margin-top: 6px; }

button {
  margin: 0;
  padding: 2px 10px;
  width: auto;
  background: #222;
  border: 1px solid #666;
  border-radius: 4px;
  color: inherit;
  font-size: 12px;
  cursor: pointer;
}

.last { margin-top: 6px; color: #3ecf8e; }
</style>
