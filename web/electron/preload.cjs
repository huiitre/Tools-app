const { contextBridge, ipcRenderer } = require('electron')

contextBridge.exposeInMainWorld('electron', {
  onUpdateAvailable: (callback) => ipcRenderer.on('update-available', (_, version) => callback(version)),
  onDownloadProgress: (callback) => ipcRenderer.on('download-progress', (_, percent) => callback(percent)),
  onUpdateReady: (callback) => ipcRenderer.on('update-downloaded', (_, version) => callback(version)),
  onDownloadFailed: (callback) => ipcRenderer.on('download-failed', () => callback()),
  checkUpdate: () => ipcRenderer.invoke('check-update'),
  startDownload: () => ipcRenderer.send('start-download'),
  applyUpdate: () => ipcRenderer.send('apply-update'),
  openSwitcher: () => {
    ipcRenderer.invoke('switcher:open')
  },
  onSwitcherClosed: (callback) => ipcRenderer.on('switcher:closed', () => callback()),
  offSwitcherClosed: () => ipcRenderer.removeAllListeners('switcher:closed'),
  closeSwitcher: () => ipcRenderer.invoke('switcher:close'),

  // Proxy
  startProxy: (config) => ipcRenderer.invoke('proxy:start', config),
  stopProxy: () => ipcRenderer.invoke('proxy:stop'),
  updateProxyModules: (modules) => ipcRenderer.send('proxy:update-modules', modules),
  onProxyStatus: (callback) => ipcRenderer.on('proxy:status', (event, status) => callback(status)),
  onProxyHdvPrices: (callback) => ipcRenderer.on('proxy:hdv-prices', (event, data) => callback(data)),
  onProxyHdvCategory: (callback) => ipcRenderer.on('proxy:hdv-category', (event, data) => callback(data)),
  onProxyScanProgress: (callback) => ipcRenderer.on('proxy:scan-progress', (event, data) => callback(data)),
  
  onProxyBankOpened: (callback) => ipcRenderer.on('proxy:bank-opened', (event) => callback()),
  onProxyBankItems: (callback) => ipcRenderer.on('proxy:bank-items', (event, items) => callback(items)),
  onProxyBankKamas: (callback) => ipcRenderer.on('proxy:bank-kamas', (event, kamas) => callback(kamas)),

  // Sniffer (Old)
  startSniffing: (forcedConfig = null) => ipcRenderer.invoke('sniffer:start', forcedConfig),
  stopSniffing: () => ipcRenderer.invoke('sniffer:stop'),
  onSnifferData: (callback) => ipcRenderer.on('sniffer:data', (event, data) => callback(data)),
  detectCandidates: () => ipcRenderer.invoke('sniffer:detect-candidates'),
  getActiveConfig: () => ipcRenderer.invoke('sniffer:get-active-config'),
  updateSnifferModules: (config) => ipcRenderer.invoke('sniffer:update-modules', config),
  checkSnifferRequirements: () => ipcRenderer.invoke('sniffer:check-requirements'),

  // Bank
  startBankSniffing: () => ipcRenderer.invoke('sniffer:bank-start'),
  stopBankSniffing: () => ipcRenderer.invoke('sniffer:bank-stop'),
  onBankItemsUpdate: (callback) => ipcRenderer.on('bank-items-update', (event, items) => callback(items)),
  onBankItemCaptured: (callback) => ipcRenderer.on('bank-item-captured', (event, item) => callback(item)),
  onBankFullDump: (callback) => ipcRenderer.on('bank-full-dump', (event) => callback()),

  // Autofocus
  startAutofocus: (config) => ipcRenderer.invoke('autofocus:start', config),
  stopAutofocus: () => ipcRenderer.invoke('autofocus:stop'),
  setAutofocusMapping: (mapping) => ipcRenderer.invoke('autofocus:set-mapping', mapping),
  onAutofocusMappingUpdated: (callback) => ipcRenderer.on('autofocus:mapping-updated', (event, mapping) => callback(mapping)),

  // Capture Dofus 3 (tshark partagé : autofocus + prix HDV)
  getCaptureStatus: () => ipcRenderer.invoke('capture:get-status'),
  checkCaptureRequirements: () => ipcRenderer.invoke('capture:check-requirements'),
  startPriceCapture: () => ipcRenderer.invoke('capture:start-prices'),
  stopPriceCapture: () => ipcRenderer.invoke('capture:stop-prices'),
  startWindowDetection: () => ipcRenderer.invoke('capture:start-detection'),
  stopWindowDetection: () => ipcRenderer.invoke('capture:stop-detection'),
  stopAllCaptures: () => ipcRenderer.invoke('capture:stop-all'),
  onCaptureStatus: (callback) => ipcRenderer.on('capture:status', (_, status) => callback(status)),
  onCapturePriceList: (callback) => ipcRenderer.on('capture:price-list', (_, payload) => callback(payload)),
  onCaptureItemOffers: (callback) => ipcRenderer.on('capture:item-offers', (_, payload) => callback(payload)),

  // Logs
  getElectronLogs: () => ipcRenderer.invoke('electron:get-logs'),
  clearElectronLogs: () => ipcRenderer.invoke('electron:clear-logs'),
  onElectronLog: (callback) => ipcRenderer.on('electron:log', (_, entry) => callback(entry)),
  offElectronLog: () => ipcRenderer.removeAllListeners('electron:log'),

  writeClipboard: (text) => ipcRenderer.invoke('clipboard:write-text', text),

  // Overlays (process hôte à part)
  openOverlay: (options) => ipcRenderer.invoke('overlay:open', options),
  updateOverlay: (id, state) => ipcRenderer.invoke('overlay:update', id, state),
  closeOverlay: (id) => ipcRenderer.invoke('overlay:close', id),
  onOverlayEvent: (callback) => ipcRenderer.on('overlay:event', (_, event) => callback(event)),
  onOverlayClosed: (callback) => ipcRenderer.on('overlay:closed', (_, closed) => callback(closed)),

  // Journal Elite Dangerous
  startEliteJournal: () => ipcRenderer.invoke('elite-journal:start'),
  stopEliteJournal: () => ipcRenderer.invoke('elite-journal:stop'),
  setEliteJournalFolder: (folder) => ipcRenderer.invoke('elite-journal:set-folder', folder),
  browseEliteJournalFolder: () => ipcRenderer.invoke('elite-journal:browse-folder'),
  onEliteJournalBatch: (callback) => ipcRenderer.on('elite-journal:batch', (_, batch) => callback(batch)),
  onEliteJournalStatus: (callback) => ipcRenderer.on('elite-journal:status', (_, status) => callback(status)),
  onEliteGameStateFile: (callback) => ipcRenderer.on('elite-journal:state-file', (_, file) => callback(file)),
  onEliteGameRunning: (callback) => ipcRenderer.on('elite-journal:game-running', (_, running) => callback(running)),

  // Serveur MCP (assistants IA)
  getMcpState: () => ipcRenderer.invoke('mcp:state'),
  configureMcp: (change) => ipcRenderer.invoke('mcp:configure', change),
  setMcpReady: (ready) => ipcRenderer.send('mcp:ready', ready),
  onMcpRequest: (callback) => ipcRenderer.on('mcp:request', (_, request) => callback(request)),
  replyMcp: (reply) => ipcRenderer.send('mcp:reply', reply),

  // Google OAuth
  openExternal: (url) => ipcRenderer.invoke('shell:open-external', url),
  startGoogleLoopback: () => ipcRenderer.invoke('auth:google-loopback-start'),
  onGoogleAuthToken: (callback) => ipcRenderer.on('google-auth-token', (_, token) => callback(token)),
})
