import type { CaptureStatus, CapturePriceList, CaptureItemOffers } from '@/modules/Dofus/capture/capture.types'
import type { OverlayClosed, OverlayEvent, OverlayLayout, OverlayOpenOptions, OverlayState } from '@/modules/Core/Overlay/types/overlay.types'
import type { McpReply, McpRequest, McpSettings, McpState } from '@/modules/Core/AiTools/aiTools.types'
import type { GameStateFile, JournalBatch, JournalFolderResult, JournalStatus } from '@/modules/EliteDangerous/journal/journal.types'

interface ElectronLogEntry {
  id: string
  timestamp: string
  level: 'info' | 'warn' | 'error' | 'debug'
  service: string
  message: string
  data: unknown
}

declare global {
  interface Window {
    google?: any
    // Présent seulement dans une fenêtre d'overlay (preloads/overlay.cjs).
    overlay?: {
      getState: () => Promise<OverlayState | null>
      onState: (callback: (state: OverlayState) => void) => void
      getLayout: () => Promise<OverlayLayout | null>
      onLayout: (callback: (layout: OverlayLayout | null) => void) => void
      resize: (width: number, height: number) => void
      getLocked: () => Promise<boolean>
      setLocked: (locked: boolean) => void
      dragStart: () => void
      dragStop: () => void
      isSized: () => Promise<boolean>
      resizeStart: () => void
      resizeStop: () => void
      resetSize: () => void
      emit: (name: string, payload?: unknown) => void
      copy: (text: string) => void
      close: () => void
      showTools: () => void
    }
    electron?: {
      onUpdateAvailable: (callback: (version: string) => void) => void
      onDownloadProgress: (callback: (percent: number) => void) => void
      onUpdateReady: (callback: (version: string) => void) => void
      onDownloadFailed: (callback: () => void) => void
      checkUpdate: () => Promise<void>
      startDownload: () => void
      applyUpdate: () => void
      openSwitcher: () => void
      onSwitcherClosed: (callback: () => void) => void
      offSwitcherClosed: () => void
      closeSwitcher: () => Promise<void>
      
      // Sniffer (Old)
      startSniffing: (forcedConfig?: { remoteIp: string; remotePort: string } | null) => Promise<{ success: boolean; error?: string }>;
      stopSniffing: () => Promise<{ success: boolean }>;
      onSnifferData: (callback: (data: any[]) => void) => void;
      checkSnifferRequirements: () => Promise<{ tcpdumpInstalled: boolean; hasPermissions: boolean } | null>;
      detectCandidates: () => Promise<Array<{ ip: string; port: string; processName: string; isRecommended: boolean; localPort: string }>>;
      getActiveConfig: () => Promise<{ remoteIp: string; remotePort: string } | null>;
      updateSnifferModules: (config: { hdv?: boolean; bank?: boolean }) => Promise<{ success: boolean }>;
      
      // Proxy (New)
      startProxy: (config: { remoteIp: string; remotePort: number; localPort: number; manualMode: boolean; modules: any }) => Promise<{ success: boolean; error?: string }>;
      stopProxy: () => Promise<{ success: boolean }>;
      updateProxyModules: (modules: any) => void;
      onProxyStatus: (callback: (status: any) => void) => void;
      onProxyHdvPrices: (callback: (data: any[]) => void) => void;
      onProxyHdvCategory: (callback: (data: number[]) => void) => void;
      onProxyScanProgress: (callback: (progress: any) => void) => void;
      onProxyBankOpened: (callback: () => void) => void;
      onProxyBankItems: (callback: (items: any[]) => void) => void;
      onProxyBankKamas: (callback: (kamas: number) => void) => void;

      // Bank
      startBankSniffing: () => Promise<{ success: boolean; error?: string }>;
      stopBankSniffing: () => Promise<{ success: boolean; data?: any[] }>;
      onBankItemsUpdate: (callback: (items: any[]) => void) => void;
      onBankItemCaptured: (callback: (item: any) => void) => void;
      onBankFullDump: (callback: () => void) => void;

      // Autofocus
      startAutofocus: (config: { interface?: string; mapping: Record<string, string> }) => Promise<{ success: boolean; error?: string }>;
      stopAutofocus: () => Promise<{ success: boolean }>;
      setAutofocusMapping: (mapping: Record<string, string>) => void;
      onAutofocusMappingUpdated: (callback: (mapping: Record<string, string>) => void) => void;

      // Capture Dofus 3 (tshark partagé)
      getCaptureStatus: () => Promise<CaptureStatus>;
      checkCaptureRequirements: () => Promise<CaptureStatus['requirements']>;
      startPriceCapture: () => Promise<{ success: boolean; error?: string }>;
      stopPriceCapture: () => Promise<{ success: boolean }>;
      startWindowDetection: () => Promise<{ success: boolean; error?: string }>;
      stopWindowDetection: () => Promise<{ success: boolean }>;
      stopAllCaptures: () => Promise<{ success: boolean }>;
      onCaptureStatus: (callback: (status: CaptureStatus) => void) => void;
      onCapturePriceList: (callback: (payload: CapturePriceList) => void) => void;
      onCaptureItemOffers: (callback: (payload: CaptureItemOffers) => void) => void;

      // Electron Logs
      getElectronLogs: () => Promise<ElectronLogEntry[]>;
      clearElectronLogs: () => Promise<{ success: boolean }>;
      onElectronLog: (callback: (entry: ElectronLogEntry) => void) => void;
      offElectronLog: () => void;

      writeClipboard: (text: string) => Promise<void>;

      // Overlays
      openOverlay: (options: OverlayOpenOptions) => Promise<void>;
      updateOverlay: (id: string, state: OverlayState) => Promise<void>;
      closeOverlay: (id: string) => Promise<void>;
      onOverlayEvent: (callback: (event: OverlayEvent) => void) => void;
      onOverlayClosed: (callback: (closed: OverlayClosed) => void) => void;

      // Journal Elite Dangerous
      startEliteJournal: () => Promise<JournalStatus>;
      stopEliteJournal: () => Promise<void>;
      setEliteJournalFolder: (folder: string | null) => Promise<JournalFolderResult>;
      browseEliteJournalFolder: () => Promise<string | null>;
      onEliteJournalBatch: (callback: (batch: JournalBatch) => void) => void;
      onEliteJournalStatus: (callback: (status: JournalStatus) => void) => void;
      onEliteGameStateFile: (callback: (file: GameStateFile) => void) => void;
      onEliteGameRunning: (callback: (running: boolean) => void) => void;
      // Serveur MCP (assistants IA)
      getMcpState: () => Promise<McpState>;
      configureMcp: (change: McpSettings) => Promise<McpState>;
      setMcpReady: (ready: boolean) => void;
      onMcpRequest: (callback: (request: McpRequest) => void) => void;
      replyMcp: (reply: McpReply) => void;

      // Google OAuth
      openExternal: (url: string) => Promise<void>;
      startGoogleLoopback: () => Promise<number>;
      onGoogleAuthToken: (callback: (token: string) => void) => void;
    }
    switcher?: {
      scan: () => Promise<DofusWindow[]>
      focusNext: () => Promise<void>
      focusPrev: () => Promise<void>
      focusWindow: (windowId: string) => Promise<void>
      setEnabled: (windowId: string, enabled: boolean) => Promise<DofusWindow[]>
      setOrder: (windowIds: string[]) => Promise<DofusWindow[]>
      renameWindow: (windowId: string, name: string) => Promise<DofusWindow[]>
      getWindows: () => Promise<DofusWindow[]>
      refreshWindow: (windowId: string) => Promise<DofusWindow[]>
      setPinned: (windowId: string, pinned: boolean) => Promise<DofusWindow[]>
      getPrefs: () => Promise<{ pinnedNames: string[]; autoOrder: boolean }>
      setAutoOrder: (enabled: boolean) => Promise<{ pinnedNames: string[]; autoOrder: boolean }>
      onWindowsUpdated: (callback: (windows: DofusWindow[]) => void) => void
      offWindowsUpdated: () => void
      getCurrent: () => Promise<string | null>
      configureHotkeys: (config: { prevKeycode: number | null; nextKeycode: number | null; debounce: number }) => Promise<void>
      startHotkeys: () => Promise<void>
      stopHotkeys: () => Promise<void>
      captureKey: () => Promise<number>
      onCurrentChanged: (callback: (windowId: string | null) => void) => void
      offCurrentChanged: () => void

      // Autofocus
      setAutofocusMapping: (mapping: Record<string, string>) => void
      startAutofocus: (config: { interface: string; mapping: Record<string, string> }) => Promise<void>
      stopAutofocus: () => Promise<void>

      // Logging
      log: (entry: { level: string; service: string; message: string; data?: any }) => void
    }
  }

  interface DofusWindow {
    windowId: string
    pid: number
    characterName: string | null
    enabled: boolean
    pinned?: boolean
  }
}

declare module '@vitejs/plugin-vue';

declare namespace JSX {
  interface IntrinsicElements {
    webview: {
      src?: string
      class?: string
      style?: string | Record<string, string>
      [key: string]: any
    }
  }
}

export {};
