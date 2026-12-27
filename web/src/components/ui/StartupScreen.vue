<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useAuthStore } from '@/modules/Auth/auth.store'
import logo from '@/assets/img/Core/website_img.jpg'

const DURATION_MS = 2000

const auth = useAuthStore()
const connecting = ref(false)
let timer: number | undefined

// Affiché pendant la vérification de la session au lancement, puis deux secondes après chaque connexion.
const visible = computed(() => !auth.authInitialized || connecting.value)

watch(() => auth.user?.id, (userId) => {
  window.clearTimeout(timer)
  connecting.value = userId !== undefined
  if (connecting.value) timer = window.setTimeout(() => { connecting.value = false }, DURATION_MS)
})

onBeforeUnmount(() => window.clearTimeout(timer))
</script>

<template>
  <div v-if="visible" class="startup-screen" role="status" aria-label="Chargement de Tools">
    <img :src="logo" alt="" />
    <span class="spinner" aria-hidden="true" />
  </div>
</template>

<style lang="scss" scoped>
.startup-screen {
  position: fixed;
  inset: 0;
  z-index: 10000;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 2rem;
  background: var(--pico-background-color);
}

img {
  width: min(320px, 60vmin);
  border-radius: 1.5rem;
}

.spinner {
  width: 3rem;
  height: 3rem;
  border: 4px solid var(--pico-muted-border-color);
  border-top-color: var(--pico-primary);
  border-radius: 50%;
  animation: startup-spin 0.8s linear infinite;
}

@keyframes startup-spin {
  to { transform: rotate(360deg); }
}
</style>
