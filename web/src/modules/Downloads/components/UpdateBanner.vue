<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useAppUpdate } from '@/composables/useAppUpdate'
import { useEnv } from '@/composables/useEnv'
import { useOS } from '@/composables/useOS'
import type { ParsedRelease } from '@/modules/Downloads/composables/useReleases'

const props = defineProps<{ latest: ParsedRelease }>()

const { updateState, downloadProgress, checkForUpdate, startDownload, applyUpdate } = useAppUpdate()
const { isElectron } = useEnv()
const { isWindows } = useOS()
const version = __APP_VERSION__

// La note de version paraît une à deux minutes avant les fichiers de l'application.
const isPublishing = computed(() => {
  const installer = isWindows ? props.latest.windows : props.latest.linux
  return isElectron && updateState.value === 'idle' && props.latest.version !== version && !installer
})

onMounted(checkForUpdate)
</script>

<template>
  <div v-if="updateState !== 'idle'" class="update-banner">
    <template v-if="updateState === 'available'">
      <span>La mise à jour est disponible <small>(version installée : {{ version }})</small></span>
      <button class="update-action" @click="startDownload">Mettre à jour</button>
    </template>

    <template v-else-if="updateState === 'downloading'">
      <span>Téléchargement en cours... {{ downloadProgress }}%</span>
      <progress :value="downloadProgress" max="100"></progress>
    </template>

    <template v-else>
      <span>{{ isElectron ? 'La mise à jour est prête.' : 'La mise à jour est disponible.' }}</span>
      <button class="update-action" @click="applyUpdate">
        {{ isElectron ? 'Installer et redémarrer' : 'Recharger la page' }}
      </button>
    </template>
  </div>

  <p v-else-if="isPublishing" class="update-publishing">
    Cette version est en cours de publication, elle sera disponible dans quelques minutes.
  </p>
</template>

<style scoped>
.update-banner {
  display: flex;
  align-items: center;
  justify-content: center;
  flex-wrap: wrap;
  gap: 0.75rem 1rem;
  max-width: 520px;
  margin: 1rem auto 1.5rem;
  padding: 0.65rem 1rem;
  border: 1px solid var(--pico-primary);
  border-radius: var(--pico-border-radius);
}

.update-banner small {
  color: var(--pico-muted-color);
}

.update-banner progress {
  width: 100%;
  margin: 0;
}

.update-action {
  width: auto;
  margin: 0;
  padding: 0.4rem 1rem;
  background: var(--pico-primary-background);
  color: var(--pico-primary-inverse);
  border: none;
  font-size: 0.9rem;
}

.update-publishing {
  color: var(--pico-muted-color);
  font-style: italic;
}
</style>
