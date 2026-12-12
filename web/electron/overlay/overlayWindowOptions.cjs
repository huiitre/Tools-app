// Au-dessus du jeu sans lui prendre le focus : type notification sous Linux (KWin), niveau 'screen-saver' ailleurs.
function overlayWindowOptions(platform, preload, position) {
  return {
    ...(platform === 'linux' ? { type: 'notification' } : {}),
    x: position.x,
    y: position.y,
    width: 320,
    height: 120,
    transparent: true,
    backgroundColor: '#00000000',
    frame: false,
    alwaysOnTop: true,
    focusable: false,
    skipTaskbar: true,
    resizable: false,
    hasShadow: false,
    show: false,
    webPreferences: {
      preload,
      contextIsolation: true,
      nodeIntegration: false,
    },
  }
}

module.exports = { overlayWindowOptions }
