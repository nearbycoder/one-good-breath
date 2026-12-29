// The page's side of the game: a durable save, the tab's comings and goings, test commands, files in and out.
mergeInto(LibraryManager.library, {
  $ogb: { up: false, errs: 0, q: [], str: function (s) { s = s || ''; var n = lengthBytesUTF8(s) + 1, p = _malloc(n); stringToUTF8(s, p, n); return p; }, send: function (m, a) { try { SendMessage('OGB', m, a === undefined ? '' : a); } catch (e) { console.error('ogb: ' + e); } } },

  // Called once the game object named OGB is listening.
  OgbStart__deps: ['$ogb', '$WEBAudio', '$SendMessage'],
  OgbStart: function () {
    if (ogb.up) return; ogb.up = true;
    window.ogb = function (s) { ogb.send('JsScript', String(s)); return 'sent'; };
    var away = function () { ogb.send('JsHidden', '1'); }, back = function () { ogb.send('JsHidden', '0'); };
    document.addEventListener('visibilitychange', function () { if (document.hidden) away(); else back(); });
    window.addEventListener('pagehide', away); window.addEventListener('pageshow', function (e) { if (e.persisted) back(); }); document.addEventListener('freeze', away);
    window.addEventListener('beforeunload', function () { ogb.send('JsSave'); });
    window.addEventListener('blur', function () { ogb.send('JsFocus', '0'); }); window.addEventListener('focus', function () { ogb.send('JsFocus', '1'); });
    window.addEventListener('error', function () { ogb.errs++; }); window.addEventListener('unhandledrejection', function () { ogb.errs++; });
    // Sound stays off until the first touch, and iOS turns it off again after a call or a lock.
    var wake = function () { try { var a = (typeof WEBAudio !== 'undefined' && WEBAudio.audioContext) || null; if (a && a.state !== 'running' && !document.hidden) { var p = a.resume(); if (p && p.catch) p.catch(function () { }); } } catch (e) { } };
    ['pointerdown', 'pointerup', 'touchend', 'keydown'].forEach(function (n) { window.addEventListener(n, wake, { capture: true, passive: true }); }); document.addEventListener('visibilitychange', wake);
    var c = Module['canvas'] || document.querySelector('canvas');
    if (c) { c.addEventListener('webglcontextlost', function () { ogb.send('JsSave'); }); }
    var t = window.__kitTest = window.__kitTest || {}; t.ready = true; t.run = window.ogb; t.heap = function () { try { return Math.round(HEAPU8.length / 1048576); } catch (e) { return null; } };
    try { window.dispatchEvent(new Event('ogb-ready')); } catch (e) { }
  },
  // 1 while the sound card is really running. A sound started before that is queued by the engine once per frame, and all of them begin together at the first touch.
  OgbHorn__deps: ['$WEBAudio'],
  OgbHorn: function () { try { var a = typeof WEBAudio !== 'undefined' && WEBAudio.audioContext; return !a || a.state === 'running' && WEBAudio.contextIsRunning !== false ? 1 : 0; } catch (e) { return 1; } },
  OgbErrors__deps: ['$ogb'],
  OgbErrors: function () { return ogb.errs; },
  // What the address asks for: ?test=... (the kit's tester) or ?ogb=...
  OgbQuery__deps: ['$ogb'],
  OgbQuery: function (name) { var v = ''; try { v = new URLSearchParams(location.search).get(UTF8ToString(name)) || ''; } catch (e) { } return ogb.str(v); },

  // localStorage is written before the call returns, so it survives a tab that is closed in the same moment. IndexedDB (the files) follows when it can.
  OgbPut: function (k, v) { try { localStorage.setItem(UTF8ToString(k), UTF8ToString(v)); return 1; } catch (e) { return 0; } },
  OgbGet__deps: ['$ogb'],
  OgbGet: function (k) { var v = ''; try { v = localStorage.getItem(UTF8ToString(k)) || ''; } catch (e) { } return ogb.str(v); },
  OgbDrop: function (k) { try { localStorage.removeItem(UTF8ToString(k)); } catch (e) { } },
  OgbFlush__deps: ['$ogb'],
  OgbFlush: function () { try { if (typeof FS === 'undefined' || ogb.busy) { ogb.again = !!ogb.busy; return; } ogb.busy = true; FS.syncfs(false, function (e) { ogb.busy = false; if (e) console.warn('ogb: save not flushed: ' + e); if (ogb.again) { ogb.again = false; FS.syncfs(false, function () { }); } }); } catch (e) { ogb.busy = false; } },

  OgbCalm: function () { try { return window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0; } catch (e) { return 0; } },
  OgbCoarse: function () { try { return window.matchMedia && matchMedia('(pointer: coarse)').matches ? 1 : 0; } catch (e) { return 0; } },
  OgbCopy: function (s) {
    var t = UTF8ToString(s), old = function () { var a = document.createElement('textarea'); a.value = t; a.style.cssText = 'position:fixed;left:-999px;top:0'; document.body.appendChild(a); a.select(); try { document.execCommand('copy'); } catch (e) { } a.remove(); };
    try { if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(t).catch(old); else old(); } catch (e) { old(); }
  },
  OgbPaste__deps: ['$ogb'],
  OgbPaste: function () { try { navigator.clipboard.readText().then(function (t) { ogb.send('JsImport', t); }, function () { ogb.send('JsImport', ''); }); } catch (e) { ogb.send('JsImport', ''); } },
  OgbDownload: function (n, s) { try { var u = URL.createObjectURL(new Blob([UTF8ToString(s)], { type: 'text/plain' })), a = document.createElement('a'); a.href = u; a.download = UTF8ToString(n); document.body.appendChild(a); a.click(); a.remove(); setTimeout(function () { URL.revokeObjectURL(u); }, 5000); } catch (e) { console.warn('ogb: ' + e); } },
  OgbPick__deps: ['$ogb'],
  OgbPick: function () { var i = document.createElement('input'); i.type = 'file'; i.accept = '.txt,text/plain'; i.onchange = function () { var f = i.files && i.files[0]; if (!f) return; var r = new FileReader(); r.onload = function () { ogb.send('JsImport', String(r.result)); }; r.readAsText(f); }; i.click(); }
});
