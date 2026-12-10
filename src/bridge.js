(() => {
  const callbacks = {};
  for (const type of ['Status', 'Properties', 'Thumbnail', 'Playback', 'Timeline']) {
    window['wallpaperRegisterMedia' + type + 'Listener'] = fn => { callbacks[type] = fn; };
  }
  window.wallpaperRegisterAudioListener = fn => { callbacks.Audio = fn; };
  window.wallpaperMediaIntegration = { PLAYBACK_PLAYING: 1, PLAYBACK_PAUSED: 2 };
  window.chrome.webview.addEventListener('message', ({data}) => {
    if (data.type === 'Settings') {
      window.wallpaperPropertyListener?.applyUserProperties({lowpower: {value: data.lowPower}});
    } else {
      callbacks[data.type]?.(data.value);
    }
  });
})();
