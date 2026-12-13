import { ref, onMounted, onUnmounted } from 'vue'
import { updateService } from '@/services/update/update.service'
import { useEnv } from './useEnv'

const updateState = ref<'idle' | 'available' | 'downloading' | 'ready'>('idle')
const downloadProgress = ref(0)

updateService.onUpdateAvailable(() => {
  updateState.value = 'available'
})

updateService.onDownloadProgress((percent) => {
  downloadProgress.value = percent
})

updateService.onUpdateReady(() => {
  updateState.value = 'ready'
})

// Surveillance périodique du web, à lancer une seule fois (bouton du header) ; Electron a la sienne.
export function useUpdatePolling() {
  const { isWeb } = useEnv()

  onMounted(() => {
    if (!isWeb) return
    const interval = setInterval(() => {
      navigator.serviceWorker.getRegistration().then(r => r?.update())
    }, 10 * 1000)
    onUnmounted(() => clearInterval(interval))
  })
}

// État partagé par tous les écrans : un téléchargement lancé d'un endroit se suit depuis les autres.
export function useAppUpdate() {
  async function checkForUpdate(): Promise<void> {
    // Version déjà trouvée : ne pas relancer une vérification pendant son téléchargement.
    if (updateState.value !== 'idle') return
    try {
      await updateService.checkForUpdate()
    } catch {
      // Hors ligne : la surveillance périodique prendra le relais.
    }
  }

  function startDownload() {
    updateState.value = 'downloading'
    downloadProgress.value = 0
    updateService.startDownload()
  }

  return {
    updateState,
    downloadProgress,
    checkForUpdate,
    startDownload,
    applyUpdate: () => updateService.applyUpdate(),
  }
}
