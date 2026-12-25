import { ref, onMounted, onUnmounted } from 'vue'
import toast from '@/services/toast'
import { updateService } from '@/services/update/update.service'
import { useEnv } from './useEnv'

const updateState = ref<'idle' | 'available' | 'downloading' | 'ready'>('idle')
const downloadProgress = ref(0)
// Version proposée ; null tant qu'aucune n'est trouvée, et toujours sur le web.
const offeredVersion = ref<string | null>(null)
const checking = ref(false)

updateService.onUpdateAvailable((version) => {
  offeredVersion.value = version
  updateState.value = 'available'
})

updateService.onDownloadProgress((percent) => {
  updateState.value = 'downloading'
  downloadProgress.value = percent
})

updateService.onUpdateReady((version) => {
  offeredVersion.value = version
  updateState.value = 'ready'
})

updateService.onDownloadFailed(() => {
  updateState.value = offeredVersion.value ? 'available' : 'idle'
  toast.error('Le téléchargement de la mise à jour a échoué')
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
  // Toujours relancée, même si une version est déjà trouvée : une plus récente a pu sortir depuis.
  async function checkForUpdate(): Promise<void> {
    if (updateState.value === 'downloading') return
    checking.value = true
    try {
      await updateService.checkForUpdate()
    } catch {
      // Hors ligne : la surveillance périodique prendra le relais.
    } finally {
      checking.value = false
    }
  }

  // Revérifie d'abord : c'est la dernière version publiée qui est téléchargée.
  async function startDownload(): Promise<void> {
    await checkForUpdate()
    if (updateState.value !== 'available') return
    updateState.value = 'downloading'
    downloadProgress.value = 0
    updateService.startDownload()
  }

  return {
    updateState,
    downloadProgress,
    offeredVersion,
    checking,
    checkForUpdate,
    startDownload,
    applyUpdate: () => updateService.applyUpdate(),
  }
}
