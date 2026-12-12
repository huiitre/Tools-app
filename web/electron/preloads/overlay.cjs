const { contextBridge, ipcRenderer } = require('electron')

// Pont de la fenêtre d'overlay vers son hôte : état affiché, taille, déplacement, événements.
contextBridge.exposeInMainWorld('overlay', {
  getState: () => ipcRenderer.invoke('overlay:get-state'),
  onState: (callback) => ipcRenderer.on('overlay:state', (_, state) => callback(state)),
  resize: (width, height) => ipcRenderer.send('overlay:resize', { width, height }),
  getLocked: () => ipcRenderer.invoke('overlay:get-locked'),
  setLocked: (locked) => ipcRenderer.send('overlay:set-locked', locked),
  dragStart: () => ipcRenderer.send('overlay:drag-start'),
  dragStop: () => ipcRenderer.send('overlay:drag-stop'),
  emit: (name, payload) => ipcRenderer.send('overlay:emit', name, payload),
  copy: (text) => ipcRenderer.send('overlay:copy', text),
  close: () => ipcRenderer.send('overlay:close'),
})
