<script setup lang="ts">
import { computed, onMounted, watch } from 'vue'
import { useAppUpdate } from '@/composables/useAppUpdate'
import { useEnv } from '@/composables/useEnv'
import { isNewerVersion } from '@/modules/Downloads/utils/isNewerVersion'
import type { ParsedRelease } from '@/modules/Downloads/composables/useReleases'

const props = defineProps<{ latest: ParsedRelease }>()
const emit = defineEmits<{ outdated: [] }>()

const { updateState, downloadProgress, offeredVersion, checking, checkForUpdate, startDownload, applyUpdate } = useAppUpdate()
const { isElectron } = useEnv()
const version = __APP_VERSION__

// La note de version paraît une à deux minutes avant les fichiers de l'application.
const isPublishing = computed(() => {
  return isElectron && updateState.value !== 'downloading' && isNewerVersion(props.latest.version, offeredVersion.value ?? version)
})

// Version sortie pendant que la page est ouverte : les notes affichées sont à relire.
watch(offeredVersion, offered => {
  if (offered && isNewerVersion(offered, props.latest.version)) emit('outdated')
}, { immediate: true })

onMounted(checkForUpdate)
</script>

<template>
  <template v-if="isPublishing">
    <p v-if="!checking" class="update-publishing">
      La {{ latest.version }} est en cours de publication, elle sera disponible dans quelques minutes.
    </p>
  </template>

  <div v-else-if="updateState !== 'idle'" class="update-banner">
    <template v-if="updateState === 'available'">
      <span>Mise à jour : {{ version }} → <strong>{{ offeredVersion }}</strong></span>
      <button class="update-action" :aria-busy="checking" :disabled="checking" @click="startDownload">Mettre à jour</button>
    </template>

    <template v-else-if="updateState === 'downloading'">
      <span>Téléchargement en cours... {{ downloadProgress }}%</span>
      <progress :value="downloadProgress" max="100"></progress>
    </template>

    <template v-else>
      <span>{{ isElectron ? `La ${offeredVersion} est prête.` : 'La mise à jour est disponible.' }}</span>
      <button class="update-action" @click="applyUpdate">
        {{ isElectron ? 'Installer et redémarrer' : 'Recharger la page' }}
      </button>
    </template>
  </div>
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
