(() => {
  'use strict';

  // Built-in icon catalog (keys match Android app icon registry)
  const ICONS = {
    play_pause: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="4 5 13 12 4 19 4 5"/><line x1="17" y1="5" x2="17" y2="19"/><line x1="21" y1="5" x2="21" y2="19"/></svg>',
    skip_previous: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="19 20 9 12 19 4 19 20"/><line x1="5" y1="19" x2="5" y2="5"/></svg>',
    skip_next: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="5 4 15 12 5 20 5 4"/><line x1="19" y1="5" x2="19" y2="19"/></svg>',
    stop: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="6" y="6" width="12" height="12" rx="2"/></svg>',
    volume_up: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M15.54 8.46a5 5 0 0 1 0 7.07"/><path d="M19.07 4.93a10 10 0 0 1 0 14.14"/></svg>',
    volume_down: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M15.54 8.46a5 5 0 0 1 0 7.07"/></svg>',
    volume_off: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><line x1="23" y1="9" x2="17" y2="15"/><line x1="17" y1="9" x2="23" y2="15"/></svg>',
    mic: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M12 1a3 3 0 0 0-3 3v8a3 3 0 0 0 6 0V4a3 3 0 0 0-3-3z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2"/><line x1="12" y1="19" x2="12" y2="23"/></svg>',
    mic_off: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="1" y1="1" x2="23" y2="23"/><path d="M9 9v3a3 3 0 0 0 5.12 2.12"/><path d="M15 9.34V4a3 3 0 0 0-5.94-.6"/><path d="M17 16.95A7 7 0 0 1 5 12v-2"/><line x1="12" y1="19" x2="12" y2="23"/></svg>',
    headset: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M3 18v-6a9 9 0 0 1 18 0v6"/><path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z"/></svg>',
    music_note: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M9 18V5l12-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="18" cy="16" r="3"/></svg>',
    tune: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="4" y1="21" x2="4" y2="14"/><line x1="4" y1="10" x2="4" y2="3"/><line x1="12" y1="21" x2="12" y2="12"/><line x1="12" y1="8" x2="12" y2="3"/><line x1="20" y1="21" x2="20" y2="16"/><line x1="20" y1="12" x2="20" y2="3"/><line x1="1" y1="14" x2="7" y2="14"/><line x1="9" y1="8" x2="15" y2="8"/><line x1="17" y1="16" x2="23" y2="16"/></svg>',
    videocam: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="23 7 16 12 23 17 23 7"/><rect x="1" y="5" width="15" height="14" rx="2"/></svg>',
    radio_button_checked: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="4" fill="currentColor"/></svg>',
    sensors: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="2"/><path d="M16.24 7.76a6 6 0 0 1 0 8.49m-8.48-.01a6 6 0 0 1 0-8.49m11.31-2.82a10 10 0 0 1 0 14.14m-14.14 0a10 10 0 0 1 0-14.14"/></svg>',
    history: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="1 4 1 10 7 10"/><path d="M3.51 15a9 9 0 1 0 2.13-9.36L1 10"/></svg>',
    movie: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="2" y="2" width="20" height="20" rx="2"/><line x1="7" y1="2" x2="7" y2="22"/><line x1="17" y1="2" x2="17" y2="22"/><line x1="2" y1="12" x2="22" y2="12"/></svg>',
    layers: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="12 2 2 7 12 12 22 7 12 2"/><polyline points="2 17 12 22 22 17"/><polyline points="2 12 12 17 22 12"/></svg>',
    terminal: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="4 17 10 11 4 5"/><line x1="12" y1="19" x2="20" y2="19"/></svg>',
    code: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/></svg>',
    bolt: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/></svg>',
    keyboard: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="2" y="5" width="20" height="14" rx="2"/><line x1="6" y1="9" x2="6" y2="9.01"/><line x1="10" y1="9" x2="10" y2="9.01"/><line x1="14" y1="9" x2="14" y2="9.01"/><line x1="18" y1="9" x2="18" y2="9.01"/><line x1="7" y1="15" x2="17" y2="15"/></svg>',
    screenshot: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"/><circle cx="12" cy="13" r="4"/></svg>',
    rocket: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 0 0-2.91-.09z"/><path d="M12 15l-3-3a22 22 0 0 1 2-3.95A12.88 12.88 0 0 1 22 2c0 2.72-.78 7.5-6 11a22.35 22.35 0 0 1-4 2z"/></svg>',
    globe: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg>',
    webhook: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M18 16.98h-5.99c-1.1 0-1.95.94-2.48 1.9A4 4 0 0 1 2 17c.01-.7.2-1.4.57-2"/><path d="m6 17 3.13-5.78c.53-.97.1-2.18-.5-3.1a4 4 0 1 1 6.89-4.06"/><path d="m12 6 3.13 5.73C15.66 12.7 16.9 13 18 13a4 4 0 0 1 0 8"/></svg>',
    folder: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"/></svg>',
    arrow_back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="19" y1="12" x2="5" y2="12"/><polyline points="12 19 5 12 12 5"/></svg>',
    desktop: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><rect x="2" y="3" width="20" height="14" rx="2"/><line x1="8" y1="21" x2="16" y2="21"/><line x1="12" y1="17" x2="12" y2="21"/></svg>',
    monitor_heart: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polyline points="22 12 18 12 15 21 9 3 6 12 2 12"/></svg>',
    lightbulb: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M9 18h6"/><path d="M10 22h4"/><path d="M12 2a7 7 0 0 0-4 12.7V17h8v-2.3A7 7 0 0 0 12 2z"/></svg>',
    star: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/></svg>',
    gamepad: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><line x1="6" y1="12" x2="10" y2="12"/><line x1="8" y1="10" x2="8" y2="14"/><line x1="15" y1="13" x2="15.01" y2="13"/><line x1="18" y1="11" x2="18.01" y2="11"/><rect x="2" y="6" width="20" height="12" rx="4"/></svg>',
    power: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M18.36 6.64a9 9 0 1 1-12.73 0"/><line x1="12" y1="2" x2="12" y2="12"/></svg>',
    chat: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>',
  };

  const BG_SWATCHES = ['#1C2028', '#17251E', '#1E1B2E', '#26191D', '#242018', '#182422', '#1C1E2E'];
  const ACCENT_SWATCHES = ['#3B82F6', '#10B981', '#8B5CF6', '#EF4444', '#F59E0B', '#06B6D4', '#EC4899'];

  // State
  let state = {
    deck: null,
    liveStates: {},
    obsConfig: null,
    obsStatus: null,
    audioSessions: [],
    audioDevices: [],
    activeProfileId: null,
    activePageId: null,
    selectedSlot: null,
    dragSourceSlot: null,
    saveTimer: null,
    ws: null
  };

  const $ = (id) => document.getElementById(id);

  // Toast helper
  let toastTimer = null;
  function showToast(message, isError = false) {
    const el = $('toast');
    el.textContent = message;
    el.className = 'toast' + (isError ? ' error' : '');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.classList.add('hidden'), 2800);
  }

  async function api(path, options = {}) {
    const res = await fetch(path, {
      headers: options.body instanceof FormData ? {} : { 'Content-Type': 'application/json' },
      ...options
    });
    if (!res.ok) {
      let msg = `HTTP ${res.status}`;
      try { const j = await res.json(); msg = j.error || j.message || msg; } catch {}
      throw new Error(msg);
    }
    return res.json();
  }

  function getActiveProfile() {
    if (!state.deck) return null;
    return state.deck.profiles.find(p => p.id === state.activeProfileId) || state.deck.profiles[0];
  }

  function getActivePage() {
    const profile = getActiveProfile();
    if (!profile) return null;
    return profile.pages.find(pg => pg.id === state.activePageId) || profile.pages[0];
  }

  function getButtonAtSlot(slot) {
    const page = getActivePage();
    return page ? page.buttons.find(b => b.slot === slot) || null : null;
  }

  function genId(prefix = 'id') {
    return `${prefix}-${Math.random().toString(36).slice(2, 9)}`;
  }

  function scheduleSave() {
    $('save-indicator').textContent = 'Saving...';
    clearTimeout(state.saveTimer);
    state.saveTimer = setTimeout(async () => {
      try {
        await api('/api/deck', { method: 'PUT', body: JSON.stringify(state.deck) });
        $('save-indicator').textContent = 'All changes synced to phones';
      } catch (err) {
        $('save-indicator').textContent = 'Save failed';
        showToast(err.message, true);
      }
    }, 300);
  }

  // Initial load
  async function init() {
    renderSwatches();
    renderIconPicker();
    bindTopbarEvents();
    bindInspectorEvents();
    bindModalEvents();

    const cfg = await api('/api/config');
    $('device-name-label').textContent = `${cfg.deviceName} • Port ${cfg.port}`;
    $('startup-checkbox').checked = !!cfg.startupEnabled;
    state.deck = cfg.deck;
    state.liveStates = cfg.states || {};
    state.obsConfig = cfg.obs;
    state.obsStatus = cfg.obsStatus;

    state.activeProfileId = state.deck.activeProfileId || state.deck.profiles[0]?.id;
    state.activePageId = getActiveProfile()?.pages[0]?.id;

    renderAll();
    refreshAudioSessions();
    refreshPairingCounts();
    connectLiveWs();

    if (window.location.hash === '#pair') {
      openPairModal();
    }

    setInterval(refreshPairingCounts, 5000);
    setInterval(refreshObsStatus, 5000);
  }

  function connectLiveWs() {
    const proto = location.protocol === 'https:' ? 'wss' : 'ws';
    const ws = new WebSocket(`${proto}://${location.host}/ws?client=configurator&device=DesktopUI`);
    state.ws = ws;
    ws.onmessage = (ev) => {
      try {
        const msg = JSON.parse(ev.data);
        if (msg.type === 'states_update' || msg.type === 'deck_sync') {
          state.liveStates = msg.states || {};
          updateObsPill(msg.obsConnected);
          if (state.dragSourceSlot === null) {
            patchGridLiveStates();
          }
        }
      } catch {}
    };
    ws.onclose = () => setTimeout(connectLiveWs, 3000);
  }

  // Updates live badges, glow borders, dynamic labels, and volume bars in-place without rebuilding the grid DOM
  function patchGridLiveStates() {
    const page = getActivePage();
    const grid = $('deck-grid');
    if (!page || !grid) return;
    const bySlot = new Map(page.buttons.map(b => [b.slot, b]));

    for (const cell of grid.children) {
      const slot = Number(cell.dataset.slot);
      const btnData = bySlot.get(slot);
      if (!btnData) continue;

      const live = state.liveStates[btnData.id];
      const glow = live?.glowColor || (live?.active ? btnData.accentColor : null);
      if (glow) {
        cell.style.borderColor = glow;
        cell.style.boxShadow = `0 0 18px ${glow}55, inset 0 1px 0 rgba(255,255,255,0.16)`;
      } else {
        cell.style.borderColor = '';
        cell.style.boxShadow = '';
      }

      const labelEl = cell.querySelector('.key-label');
      if (labelEl) labelEl.textContent = live?.label || btnData.label || 'Untitled';

      const displaySub = live?.sublabel ?? btnData.sublabel;
      let subEl = cell.querySelector('.key-sublabel');
      if (displaySub) {
        if (!subEl) {
          subEl = document.createElement('div');
          subEl.className = 'key-sublabel';
          cell.appendChild(subEl);
        }
        subEl.textContent = displaySub;
      } else if (subEl) {
        subEl.remove();
      }

      let badgeEl = cell.querySelector('.key-badge');
      if (live?.badge) {
        if (!badgeEl) {
          badgeEl = document.createElement('div');
          badgeEl.className = 'key-badge';
          cell.appendChild(badgeEl);
        }
        badgeEl.textContent = live.badge;
        if (live.glowColor) {
          badgeEl.style.borderColor = live.glowColor;
          badgeEl.style.color = '#fff';
          badgeEl.style.background = live.glowColor + 'cc';
        } else {
          badgeEl.style.borderColor = '';
          badgeEl.style.color = '';
          badgeEl.style.background = '';
        }
      } else if (badgeEl) {
        badgeEl.remove();
      }

      let barEl = cell.querySelector('.key-progress');
      if (typeof live?.progress === 'number') {
        if (!barEl) {
          barEl = document.createElement('div');
          barEl.className = 'key-progress';
          const fill = document.createElement('div');
          fill.className = 'key-progress-fill';
          barEl.appendChild(fill);
          cell.appendChild(barEl);
        }
        const fill = barEl.querySelector('.key-progress-fill');
        if (fill) {
          fill.style.width = `${Math.round(live.progress * 100)}%`;
          fill.style.background = live.muted ? '#ef4444' : (btnData.accentColor || '#10b981');
        }
      } else if (barEl) {
        barEl.remove();
      }
    }
  }

  async function refreshAudioSessions() {
    try {
      const data = await api('/api/audio/sessions');
      state.audioSessions = data.sessions || [];
      state.audioDevices = data.devices || [];
    } catch {}
  }

  async function refreshObsStatus() {
    try {
      state.obsStatus = await api('/api/obs/status');
      updateObsPill(state.obsStatus.connected);
      renderPageObsSceneSelect(getActivePage());
    } catch {}
  }

  async function refreshPairingCounts() {
    try {
      const info = await api('/api/pairing');
      const phones = (info.connectedClients || []).filter(c => c.clientType !== 'configurator');
      $('clients-pill-text').textContent = `${phones.length} ${phones.length === 1 ? 'Phone' : 'Phones'}`;
      $('clients-dot').className = 'dot' + (phones.length > 0 ? ' online' : '');
    } catch {}
  }

  function updateObsPill(connected) {
    $('obs-pill-text').textContent = connected ? 'OBS Connected' : 'OBS Offline';
    $('obs-dot').className = 'dot' + (connected ? ' online' : '');
  }

  // Rendering
  function renderAll() {
    renderProfileSelect();
    renderPageTabs();
    renderGrid();
    renderInspector();
    updateObsPill(state.obsStatus?.connected);
  }

  function renderProfileSelect() {
    const sel = $('profile-select');
    sel.innerHTML = '';
    for (const p of state.deck.profiles) {
      const opt = document.createElement('option');
      opt.value = p.id;
      opt.textContent = p.name;
      if (p.id === state.activeProfileId) opt.selected = true;
      sel.appendChild(opt);
    }
    const active = getActiveProfile();
    if (active) {
      const val = `${active.columns}x${active.rows}`;
      if ([...$('grid-size-select').options].some(o => o.value === val)) {
        $('grid-size-select').value = val;
      }
    }
  }

  function renderPageTabs() {
    const profile = getActiveProfile();
    const container = $('page-tabs');
    container.innerHTML = '';
    if (!profile) return;

    for (const pg of profile.pages) {
      const btn = document.createElement('button');
      btn.className = 'page-tab' + (pg.id === state.activePageId ? ' active' : '');
      btn.textContent = (pg.isFolder ? '📁 ' : '') + pg.name;
      btn.onclick = () => {
        state.activePageId = pg.id;
        state.selectedSlot = null;
        renderPageTabs();
        renderGrid();
        renderInspector();
      };
      container.appendChild(btn);
    }

    const activePg = getActivePage();
    $('active-page-title').textContent = activePg ? activePg.name.toUpperCase() : 'DECK';
    $('delete-page-btn').disabled = profile.pages.length <= 1;
    renderPageObsSceneSelect(activePg);
  }

  function renderPageObsSceneSelect(page) {
    const sel = $('page-obs-scene-select');
    if (!sel) return;
    const currentVal = page?.linkedObsScene || '';
    const scenes = state.obsStatus?.scenes || [];
    sel.innerHTML = '';

    const offOpt = document.createElement('option');
    offOpt.value = '';
    offOpt.textContent = 'Off';
    sel.appendChild(offOpt);

    const all = [...scenes];
    if (currentVal && !all.some(s => s.toLowerCase() === currentVal.toLowerCase())) {
      all.push(currentVal);
    }

    for (const sc of all) {
      const o = document.createElement('option');
      o.value = sc;
      o.textContent = sc;
      if (sc.toLowerCase() === currentVal.toLowerCase()) o.selected = true;
      sel.appendChild(o);
    }
    if (!currentVal) sel.value = '';
  }

  function renderGrid() {
    const profile = getActiveProfile();
    const page = getActivePage();
    const grid = $('deck-grid');
    if (!profile || !page) return;

    grid.style.gridTemplateColumns = `repeat(${profile.columns}, minmax(0, 1fr))`;
    grid.innerHTML = '';

    const totalSlots = profile.columns * profile.rows;
    const bySlot = new Map(page.buttons.map(b => [b.slot, b]));

    for (let slot = 0; slot < totalSlots; slot++) {
      const btnData = bySlot.get(slot);
      const cell = document.createElement('div');
      cell.className = 'deck-key' + (btnData ? '' : ' empty') + (state.selectedSlot === slot ? ' selected' : '');
      cell.dataset.slot = String(slot);
      cell.draggable = !!btnData;

      if (btnData) {
        const live = state.liveStates[btnData.id];
        cell.style.background = `linear-gradient(180deg, ${tintHex(btnData.backgroundColor, 14)} 0%, ${btnData.backgroundColor} 100%)`;

        const glow = live?.glowColor || (live?.active ? btnData.accentColor : null);
        if (glow) {
          cell.style.borderColor = glow;
          cell.style.boxShadow = `0 0 18px ${glow}55, inset 0 1px 0 rgba(255,255,255,0.16)`;
        }

        const iconWrap = document.createElement('div');
        iconWrap.className = 'key-icon-wrap';
        iconWrap.style.color = btnData.accentColor || '#3B82F6';
        if (btnData.iconUrl) {
          const img = document.createElement('img');
          img.src = btnData.iconUrl;
          img.alt = btnData.label || '';
          iconWrap.appendChild(img);
        } else {
          iconWrap.innerHTML = ICONS[btnData.icon] || ICONS.bolt;
        }
        cell.appendChild(iconWrap);

        const label = document.createElement('div');
        label.className = 'key-label';
        label.textContent = live?.label || btnData.label || 'Untitled';
        cell.appendChild(label);

        const displaySub = live?.sublabel ?? btnData.sublabel;
        if (displaySub) {
          const sub = document.createElement('div');
          sub.className = 'key-sublabel';
          sub.textContent = displaySub;
          cell.appendChild(sub);
        }

        if (live?.badge) {
          const badge = document.createElement('div');
          badge.className = 'key-badge';
          badge.textContent = live.badge;
          if (live.glowColor) {
            badge.style.borderColor = live.glowColor;
            badge.style.color = '#fff';
            badge.style.background = live.glowColor + 'cc';
          }
          cell.appendChild(badge);
        }

        if (typeof live?.progress === 'number') {
          const bar = document.createElement('div');
          bar.className = 'key-progress';
          const fill = document.createElement('div');
          fill.className = 'key-progress-fill';
          fill.style.width = `${Math.round(live.progress * 100)}%`;
          fill.style.background = live.muted ? '#ef4444' : (btnData.accentColor || '#10b981');
          bar.appendChild(fill);
          cell.appendChild(bar);
        }
      }

      cell.onclick = () => selectSlot(slot);
      cell.ondblclick = () => {
        if (btnData?.action?.type === 'folder' && btnData.action.params?.pageId) {
          const targetPg = profile.pages.find(p => p.id === btnData.action.params.pageId);
          if (targetPg) {
            state.activePageId = targetPg.id;
            state.selectedSlot = null;
            renderPageTabs();
            renderGrid();
            renderInspector();
          }
        }
      };

      // Drag and drop swap
      cell.ondragstart = (e) => {
        state.dragSourceSlot = slot;
        e.dataTransfer.effectAllowed = 'move';
      };
      cell.ondragover = (e) => {
        e.preventDefault();
        cell.classList.add('drag-over');
      };
      cell.ondragleave = () => cell.classList.remove('drag-over');
      cell.ondrop = (e) => {
        e.preventDefault();
        cell.classList.remove('drag-over');
        if (state.dragSourceSlot === null || state.dragSourceSlot === slot) return;
        swapSlots(state.dragSourceSlot, slot);
        state.dragSourceSlot = null;
      };

      grid.appendChild(cell);
    }
  }

  function swapSlots(fromSlot, toSlot) {
    const page = getActivePage();
    if (!page) return;
    const a = page.buttons.find(b => b.slot === fromSlot);
    const b = page.buttons.find(b => b.slot === toSlot);
    if (a) a.slot = toSlot;
    if (b) b.slot = fromSlot;
    state.selectedSlot = toSlot;
    renderGrid();
    renderInspector();
    scheduleSave();
  }

  function selectSlot(slot) {
    const page = getActivePage();
    if (!page) return;
    state.selectedSlot = slot;

    let btn = getButtonAtSlot(slot);
    if (!btn) {
      btn = {
        id: genId('btn'),
        slot,
        label: 'New Key',
        sublabel: '',
        icon: 'bolt',
        iconUrl: null,
        backgroundColor: '#1C2028',
        accentColor: '#3B82F6',
        action: { type: 'hotkey', params: { keys: '' } }
      };
      page.buttons.push(btn);
      scheduleSave();
    }

    renderGrid();
    renderInspector();
  }

  function renderInspector() {
    if (state.selectedSlot === null) {
      $('inspector-empty').classList.remove('hidden');
      $('inspector-body').classList.add('hidden');
      return;
    }
    const btn = getButtonAtSlot(state.selectedSlot);
    if (!btn) {
      $('inspector-empty').classList.remove('hidden');
      $('inspector-body').classList.add('hidden');
      return;
    }

    $('inspector-empty').classList.add('hidden');
    $('inspector-body').classList.remove('hidden');
    $('slot-index-label').textContent = `#${state.selectedSlot + 1}`;
    $('slot-id-label').textContent = btn.id;

    $('btn-label').value = btn.label || '';
    $('btn-sublabel').value = btn.sublabel || '';
    $('btn-bg-color').value = normalizeHex(btn.backgroundColor, '#1C2028');
    $('btn-accent-color').value = normalizeHex(btn.accentColor, '#3B82F6');
    $('action-type').value = btn.action?.type || 'none';

    $('remove-custom-icon-btn').classList.toggle('hidden', !btn.iconUrl);

    for (const el of $('icon-picker').querySelectorAll('.icon-choice')) {
      el.classList.toggle('selected', !btn.iconUrl && el.dataset.icon === btn.icon);
    }

    renderActionParams(btn);
  }

  function renderSwatches() {
    const bgEl = $('bg-swatches');
    BG_SWATCHES.forEach(c => {
      const s = document.createElement('button');
      s.type = 'button';
      s.className = 'swatch';
      s.style.background = c;
      s.onclick = () => {
        $('btn-bg-color').value = c;
        updateSelectedButton(b => { b.backgroundColor = c; });
      };
      bgEl.appendChild(s);
    });

    const acEl = $('accent-swatches');
    ACCENT_SWATCHES.forEach(c => {
      const s = document.createElement('button');
      s.type = 'button';
      s.className = 'swatch';
      s.style.background = c;
      s.onclick = () => {
        $('btn-accent-color').value = c;
        updateSelectedButton(b => { b.accentColor = c; });
      };
      acEl.appendChild(s);
    });
  }

  function renderIconPicker() {
    const picker = $('icon-picker');
    picker.innerHTML = '';
    for (const [key, svg] of Object.entries(ICONS)) {
      const el = document.createElement('button');
      el.type = 'button';
      el.className = 'icon-choice';
      el.dataset.icon = key;
      el.title = key;
      el.innerHTML = svg;
      el.onclick = () => {
        updateSelectedButton(b => {
          b.icon = key;
          b.iconUrl = null;
        });
        renderInspector();
      };
      picker.appendChild(el);
    }
  }

  function updateSelectedButton(mutator) {
    const btn = getButtonAtSlot(state.selectedSlot);
    if (!btn) return;
    mutator(btn);
    renderGrid();
    scheduleSave();
  }

  function setParam(btn, key, value) {
    if (!btn.action) btn.action = { type: 'none', params: {} };
    if (!btn.action.params) btn.action.params = {};
    btn.action.params[key] = value;
    renderGrid();
    scheduleSave();
  }

  function renderActionParams(btn) {
    const container = $('action-params-container');
    container.innerHTML = '';
    const type = btn.action?.type || 'none';
    const params = btn.action?.params || {};

    if (type === 'hotkey') {
      const wrap = document.createElement('div');
      wrap.className = 'field';
      wrap.innerHTML = `<span>Key Combination</span>`;
      const row = document.createElement('div');
      row.className = 'hotkey-input-row';
      const input = document.createElement('input');
      input.type = 'text';
      input.placeholder = 'e.g. Ctrl+Shift+M';
      input.value = params.keys || '';
      input.oninput = () => setParam(btn, 'keys', input.value);

      const recBtn = document.createElement('button');
      recBtn.type = 'button';
      recBtn.className = 'btn btn-secondary btn-sm hotkey-record-btn';
      recBtn.textContent = 'Record';
      recBtn.onclick = () => {
        recBtn.classList.add('recording');
        recBtn.textContent = 'Press keys...';
        const handler = (e) => {
          e.preventDefault();
          e.stopPropagation();
          if (['Control', 'Shift', 'Alt', 'Meta'].includes(e.key)) return;
          const parts = [];
          if (e.ctrlKey) parts.push('Ctrl');
          if (e.shiftKey) parts.push('Shift');
          if (e.altKey) parts.push('Alt');
          if (e.metaKey) parts.push('Win');
          const keyName = e.key === ' ' ? 'Space' : e.key.length === 1 ? e.key.toUpperCase() : e.key;
          parts.push(keyName);
          const combo = parts.join('+');
          input.value = combo;
          setParam(btn, 'keys', combo);
          recBtn.classList.remove('recording');
          recBtn.textContent = 'Record';
          window.removeEventListener('keydown', handler, true);
        };
        window.addEventListener('keydown', handler, true);
      };

      row.append(input, recBtn);
      wrap.append(row);
      container.appendChild(wrap);
      container.appendChild(makeNote('Supports Ctrl, Shift, Alt, Win, F1–F24, Space, Enter, Esc, arrows, and letters/numbers.'));
    } else if (type === 'macro') {
      let steps = [];
      try { steps = JSON.parse(params.steps || '[]'); } catch {}
      if (!Array.isArray(steps) || steps.length === 0) {
        steps = [{ kind: 'hotkey', value: 'Ctrl+C', ms: 100 }];
      }

      const list = document.createElement('div');
      list.className = 'macro-step-list';

      const syncSteps = () => setParam(btn, 'steps', JSON.stringify(steps));

      const rebuild = () => {
        list.innerHTML = '';
        steps.forEach((step, idx) => {
          const row = document.createElement('div');
          row.className = 'macro-step-item';

          const kindSel = document.createElement('select');
          kindSel.innerHTML = `<option value="hotkey">Hotkey</option><option value="text">Type Text</option><option value="delay">Delay (ms)</option>`;
          kindSel.value = step.kind || 'hotkey';
          kindSel.onchange = () => {
            step.kind = kindSel.value;
            syncSteps();
            rebuild();
          };

          const valInp = document.createElement('input');
          valInp.type = step.kind === 'delay' ? 'number' : 'text';
          valInp.placeholder = step.kind === 'delay' ? '150' : (step.kind === 'hotkey' ? 'Ctrl+V' : 'Text to type');
          valInp.value = step.kind === 'delay' ? String(step.ms || 150) : (step.value || '');
          valInp.oninput = () => {
            if (step.kind === 'delay') step.ms = parseInt(valInp.value, 10) || 100;
            else step.value = valInp.value;
            syncSteps();
          };

          const delBtn = document.createElement('button');
          delBtn.type = 'button';
          delBtn.className = 'btn btn-ghost btn-xs danger-text';
          delBtn.textContent = '×';
          delBtn.onclick = () => {
            steps.splice(idx, 1);
            syncSteps();
            rebuild();
          };

          row.append(kindSel, valInp, delBtn);
          list.appendChild(row);
        });
      };
      rebuild();

      const addBtn = document.createElement('button');
      addBtn.type = 'button';
      addBtn.className = 'btn btn-secondary btn-sm';
      addBtn.textContent = '+ Add Macro Step';
      addBtn.onclick = () => {
        steps.push({ kind: 'delay', value: '', ms: 120 });
        syncSteps();
        rebuild();
      };

      container.append(list, addBtn);
    } else if (type === 'launch') {
      container.appendChild(makeTextField('App Path, Folder, or URL', params.target || '', 'e.g. notepad.exe or https://youtube.com', v => setParam(btn, 'target', v)));
      container.appendChild(makeTextField('Arguments (optional)', params.args || '', 'Optional CLI args', v => setParam(btn, 'args', v)));
      container.appendChild(makeTextField('Working Directory (optional)', params.workingDir || '', 'Optional folder path', v => setParam(btn, 'workingDir', v)));
    } else if (type === 'media') {
      container.appendChild(makeSelectField('Media Command', params.command || 'play_pause', [
        ['play_pause', 'Play / Pause'],
        ['next', 'Next Track'],
        ['prev', 'Previous Track'],
        ['stop', 'Stop'],
        ['volume_mute', 'System Volume Mute'],
        ['volume_up', 'System Volume Up'],
        ['volume_down', 'System Volume Down']
      ], v => setParam(btn, 'command', v)));
    } else if (type === 'audio') {
      const targetVal = params.target || 'master';
      const opts = [
        ['master', 'Master System Volume'],
        ['mic', 'Default Microphone (Mic Mute)']
      ];
      for (const s of state.audioSessions) {
        const trackInfo = s.deviceName ? ` [${s.deviceName}]` : '';
        opts.push([s.processName, `App: ${s.displayName} (${s.processName})${trackInfo} — ${s.volume}%`]);
      }
      for (const d of state.audioDevices) {
        const prefix = d.flow === 'capture' ? 'Mic' : 'Track';
        opts.push([`${d.flow}:${d.name}`, `${prefix}: ${d.name} — ${d.volume}%`]);
      }
      if (!opts.some(o => o[0].toLowerCase() === targetVal.toLowerCase())) {
        opts.push([targetVal, `${targetVal} (custom)`]);
      }

      const targetWrap = document.createElement('div');
      targetWrap.className = 'field';
      targetWrap.innerHTML = `<div class="field-header-row"><span>Target App / Audio Track / Mic</span><button type="button" class="btn btn-ghost btn-xs" id="refresh-audio-btn">Refresh Tracks</button></div>`;
      const sel = document.createElement('select');
      opts.forEach(([v, label]) => {
        const o = document.createElement('option');
        o.value = v; o.textContent = label;
        if (v.toLowerCase() === targetVal.toLowerCase()) o.selected = true;
        sel.appendChild(o);
      });
      sel.onchange = () => {
        setParam(btn, 'target', sel.value);
        customInp.querySelector('input').value = sel.value;
      };
      targetWrap.appendChild(sel);
      container.appendChild(targetWrap);

      const customInp = makeTextField('Or App / device:<Track Name>', targetVal, 'master, mic, Discord, device:Sonar - Chat...', v => setParam(btn, 'target', v));
      container.appendChild(customInp);

      setTimeout(() => {
        const rbtn = $('refresh-audio-btn');
        if (rbtn) {
          rbtn.onclick = async () => {
            await refreshAudioSessions();
            renderActionParams(btn);
            showToast(`Found ${state.audioSessions.length} apps & ${state.audioDevices.length} audio tracks`);
          };
        }
      }, 0);

      const op = params.operation || 'mute_toggle';
      container.appendChild(makeSelectField('Operation', op, [
        ['mute_toggle', 'Toggle Mute'],
        ['volume_up', 'Volume Up (+)'],
        ['volume_down', 'Volume Down (-)'],
        ['volume_set', 'Set Exact Volume %'],
        ['mute_on', 'Mute'],
        ['mute_off', 'Unmute']
      ], v => {
        setParam(btn, 'operation', v);
        renderActionParams(btn);
      }));

      if (op === 'volume_up' || op === 'volume_down') {
        container.appendChild(makeTextField('Step (%)', params.step || '5', '5', v => setParam(btn, 'step', v), 'number'));
      } else if (op === 'volume_set') {
        container.appendChild(makeTextField('Volume Level (0–100)', params.value || '50', '50', v => setParam(btn, 'value', v), 'number'));
      }
    } else if (type === 'obs') {
      const cmd = params.command || 'toggle_record';
      container.appendChild(makeSelectField('OBS Command', cmd, [
        ['switch_scene_index', 'Auto Scene Slot #N (Dynamic — syncs with OBS)'],
        ['toggle_source_index', 'Auto Source Slot #N (Reacts to Active Scene)'],
        ['switch_scene', 'Switch Specific Scene'],
        ['set_preview_scene', 'Set Preview Scene (Studio Mode)'],
        ['toggle_studio_mode', 'Toggle Studio Mode'],
        ['trigger_transition', 'Transition Preview → Program (Cut)'],
        ['toggle_stream', 'Toggle Streaming (Go Live)'],
        ['toggle_record', 'Toggle Recording'],
        ['toggle_record_pause', 'Pause / Resume Recording'],
        ['split_record_file', 'Split Recording File'],
        ['toggle_virtual_cam', 'Toggle Virtual Camera'],
        ['toggle_replay', 'Toggle Replay Buffer'],
        ['save_replay', 'Save Replay Clip'],
        ['toggle_mute', 'Toggle OBS Audio Input Mute'],
        ['volume_up', 'OBS Audio Input Volume Up (+)'],
        ['volume_down', 'OBS Audio Input Volume Down (-)'],
        ['volume_set', 'Set OBS Audio Input Volume (%)'],
        ['toggle_source', 'Toggle Specific Source Visibility'],
        ['toggle_filter', 'Toggle Source Filter (Blur / Effects)'],
        ['save_screenshot', 'Save OBS Screenshot (PNG)']
      ], v => {
        setParam(btn, 'command', v);
        renderActionParams(btn);
      }));

      const scenes = state.obsStatus?.scenes || [];
      const inputs = state.obsStatus?.inputs || [];
      const sceneSourcesMap = state.obsStatus?.sceneSources || {};

      if (cmd === 'switch_scene_index' || cmd === 'toggle_source_index') {
        const idxOpts = Array.from({ length: 10 }, (_, i) => [String(i), `Slot #${i + 1}`]);
        container.appendChild(makeSelectField(
          cmd === 'switch_scene_index' ? 'Dynamic OBS Scene Position' : 'Dynamic Active-Scene Source Position',
          params.index || '0',
          idxOpts,
          v => setParam(btn, 'index', v)
        ));
        container.appendChild(makeNote(
          cmd === 'switch_scene_index'
            ? 'Automatically shows & switches to your Nth OBS scene—updates itself if you rename or add scenes in OBS.'
            : 'Automatically updates to show & toggle the Nth source inside whichever OBS scene is currently live!'
        ));
      }

      if (cmd === 'switch_scene' || cmd === 'set_preview_scene' || cmd === 'toggle_source') {
        if (scenes.length > 0) {
          const opts = [['', cmd === 'toggle_source' ? '— Active Scene (Auto) —' : '— Pick OBS Scene —'], ...scenes.map(s => [s, s])];
          container.appendChild(makeSelectField('Detected OBS Scene', params.sceneName || '', opts, v => {
            setParam(btn, 'sceneName', v);
            renderActionParams(btn);
          }));
        }
        container.appendChild(makeTextField(
          cmd === 'toggle_source' ? 'Scene Name (blank = current scene)' : 'Scene Name',
          params.sceneName || '',
          'e.g. Escena',
          v => setParam(btn, 'sceneName', v)
        ));
      }

      if (cmd === 'toggle_source') {
        const targetScene = params.sceneName || state.obsStatus?.currentScene || scenes[0];
        const detectedSources = (targetScene && sceneSourcesMap[targetScene]) ? sceneSourcesMap[targetScene] : [];
        if (detectedSources.length > 0) {
          const opts = [['', '— Pick Source in Scene —'], ...detectedSources.map(s => [s, s])];
          container.appendChild(makeSelectField('Detected Source', params.sourceName || '', opts, v => {
            setParam(btn, 'sourceName', v);
            renderActionParams(btn);
          }));
        }
        container.appendChild(makeTextField('Source Name', params.sourceName || '', 'e.g. Captura de ventana', v => setParam(btn, 'sourceName', v)));
      }

      if (cmd === 'toggle_filter') {
        const allSources = [...new Set([...scenes, ...inputs, ...Object.values(sceneSourcesMap).flat()])];
        if (allSources.length > 0) {
          const opts = [['', '— Pick Source / Scene —'], ...allSources.map(s => [s, s])];
          container.appendChild(makeSelectField('Target Source / Scene', params.sourceName || '', opts, v => {
            setParam(btn, 'sourceName', v);
            renderActionParams(btn);
          }));
        }
        container.appendChild(makeTextField('Source / Scene Name', params.sourceName || '', 'e.g. Webcam or Mic/Aux', v => setParam(btn, 'sourceName', v)));
        container.appendChild(makeTextField('Filter Name', params.filterName || '', 'e.g. Blur, Noise Suppression', v => setParam(btn, 'filterName', v)));
      }

      if (cmd === 'save_screenshot') {
        container.appendChild(makeTextField('Source / Scene (blank = current scene)', params.sourceName || '', 'Optional — defaults to live scene', v => setParam(btn, 'sourceName', v)));
        container.appendChild(makeNote('Saves a PNG snapshot to Pictures\\PocketDeck_Snapshots.'));
      }

      if (cmd === 'toggle_mute' || cmd === 'volume_up' || cmd === 'volume_down' || cmd === 'volume_set') {
        if (inputs.length > 0) {
          const opts = [['', '— Pick OBS Input —'], ...inputs.map(i => [i, i])];
          container.appendChild(makeSelectField('Detected OBS Input', params.inputName || '', opts, v => {
            setParam(btn, 'inputName', v);
            renderActionParams(btn);
          }));
        }
        container.appendChild(makeTextField('Input Name', params.inputName || 'Mic/Aux', 'e.g. Mic/Aux or Audio del escritorio', v => setParam(btn, 'inputName', v)));

        if (cmd === 'volume_up' || cmd === 'volume_down') {
          container.appendChild(makeTextField('Volume Step (%)', params.step || '10', '10', v => setParam(btn, 'step', v), 'number'));
        } else if (cmd === 'volume_set') {
          container.appendChild(makeTextField('Volume Level (0–100)', params.value || '75', '75', v => setParam(btn, 'value', v), 'number'));
        }
      }
    } else if (type === 'script') {
      container.appendChild(makeSelectField('Runner', params.shell || 'powershell', [
        ['powershell', 'PowerShell'],
        ['cmd', 'Command Prompt (CMD)'],
        ['exe', 'Executable']
      ], v => setParam(btn, 'shell', v)));
      container.appendChild(makeTextareaField('Command / Script', params.command || '', 'Write-Output "Hello"', v => setParam(btn, 'command', v)));
      container.appendChild(makeTextField('Working Directory (optional)', params.workingDir || '', 'Optional path', v => setParam(btn, 'workingDir', v)));

      const chk = document.createElement('label');
      chk.className = 'checkbox-field';
      const inp = document.createElement('input');
      inp.type = 'checkbox';
      inp.checked = (params.hidden || 'true') !== 'false';
      inp.onchange = () => setParam(btn, 'hidden', inp.checked ? 'true' : 'false');
      chk.append(inp, document.createTextNode('Run hidden in background'));
      container.appendChild(chk);
    } else if (type === 'webhook') {
      container.appendChild(makeSelectField('HTTP Method', params.method || 'POST', [
        ['GET', 'GET'], ['POST', 'POST'], ['PUT', 'PUT'], ['DELETE', 'DELETE']
      ], v => setParam(btn, 'method', v)));
      container.appendChild(makeTextField('URL', params.url || '', 'https://example.com/webhook', v => setParam(btn, 'url', v)));
      container.appendChild(makeTextareaField('Headers JSON (optional)', params.headers || '', '{"Authorization": "Bearer ..."}', v => setParam(btn, 'headers', v)));
      container.appendChild(makeTextareaField('JSON Body (optional)', params.body || '', '{"event": "trigger"}', v => setParam(btn, 'body', v)));
    } else if (type === 'folder') {
      const profile = getActiveProfile();
      const opts = (profile?.pages || []).map(p => [p.id, p.name]);
      container.appendChild(makeSelectField('Target Page / Folder', params.pageId || opts[0]?.[0] || '', opts, v => setParam(btn, 'pageId', v)));
    } else if (type === 'back') {
      container.appendChild(makeNote('Navigates back to the previous page/folder on the phone deck.'));
    }
  }

  function makeTextField(label, value, placeholder, onChange, type = 'text') {
    const f = document.createElement('label');
    f.className = 'field';
    const s = document.createElement('span');
    s.textContent = label;
    const i = document.createElement('input');
    i.type = type;
    i.value = value;
    i.placeholder = placeholder;
    i.oninput = () => onChange(i.value);
    f.append(s, i);
    return f;
  }

  function makeTextareaField(label, value, placeholder, onChange) {
    const f = document.createElement('label');
    f.className = 'field';
    const s = document.createElement('span');
    s.textContent = label;
    const t = document.createElement('textarea');
    t.value = value;
    t.placeholder = placeholder;
    t.oninput = () => onChange(t.value);
    f.append(s, t);
    return f;
  }

  function makeSelectField(label, value, options, onChange) {
    const f = document.createElement('label');
    f.className = 'field';
    const s = document.createElement('span');
    s.textContent = label;
    const sel = document.createElement('select');
    for (const [val, text] of options) {
      const o = document.createElement('option');
      o.value = val;
      o.textContent = text;
      if (val === value) o.selected = true;
      sel.appendChild(o);
    }
    sel.onchange = () => onChange(sel.value);
    f.append(s, sel);
    return f;
  }

  function makeNote(text) {
    const p = document.createElement('p');
    p.className = 'helper-note';
    p.textContent = text;
    return p;
  }

  // Event Bindings
  function bindTopbarEvents() {
    $('profile-select').onchange = (e) => {
      state.activeProfileId = e.target.value;
      state.deck.activeProfileId = state.activeProfileId;
      state.activePageId = getActiveProfile()?.pages[0]?.id;
      state.selectedSlot = null;
      renderAll();
      scheduleSave();
    };

    $('add-profile-btn').onclick = () => {
      const name = prompt('New profile name:', 'Streaming Deck');
      if (!name?.trim()) return;
      const newProfile = {
        id: genId('prof'),
        name: name.trim(),
        columns: 5,
        rows: 3,
        pages: [{ id: genId('pg'), name: 'Home', isFolder: false, buttons: [] }]
      };
      state.deck.profiles.push(newProfile);
      state.activeProfileId = newProfile.id;
      state.deck.activeProfileId = newProfile.id;
      state.activePageId = newProfile.pages[0].id;
      state.selectedSlot = null;
      renderAll();
      scheduleSave();
    };

    $('grid-size-select').onchange = (e) => {
      const [cols, rows] = e.target.value.split('x').map(Number);
      const profile = getActiveProfile();
      if (!profile) return;
      profile.columns = cols;
      profile.rows = rows;
      state.selectedSlot = null;
      renderGrid();
      renderInspector();
      scheduleSave();
    };

    $('page-obs-scene-select').onchange = (e) => {
      const pg = getActivePage();
      if (!pg) return;
      pg.linkedObsScene = e.target.value || null;
      scheduleSave();
      showToast(pg.linkedObsScene ? `Page will auto-open on OBS scene "${pg.linkedObsScene}"` : 'OBS auto-open disabled for this page');
    };

    $('add-page-btn').onclick = () => {
      const name = prompt('Page / Folder name:', 'Macros');
      if (!name?.trim()) return;
      const profile = getActiveProfile();
      const pg = {
        id: genId('pg'),
        name: name.trim(),
        isFolder: true,
        buttons: [{
          id: genId('btn'),
          slot: 0,
          label: 'Back',
          sublabel: '',
          icon: 'arrow_back',
          iconUrl: null,
          backgroundColor: '#181B20',
          accentColor: '#94A3B8',
          action: { type: 'back', params: {} }
        }]
      };
      profile.pages.push(pg);
      state.activePageId = pg.id;
      state.selectedSlot = null;
      renderAll();
      scheduleSave();
    };

    $('rename-page-btn').onclick = () => {
      const pg = getActivePage();
      if (!pg) return;
      const name = prompt('Rename page:', pg.name);
      if (!name?.trim()) return;
      pg.name = name.trim();
      renderPageTabs();
      scheduleSave();
    };

    $('delete-page-btn').onclick = () => {
      const profile = getActiveProfile();
      const pg = getActivePage();
      if (!profile || !pg || profile.pages.length <= 1) return;
      if (!confirm(`Delete page "${pg.name}"?`)) return;
      profile.pages = profile.pages.filter(p => p.id !== pg.id);
      state.activePageId = profile.pages[0].id;
      state.selectedSlot = null;
      renderAll();
      scheduleSave();
    };

    $('startup-checkbox').onchange = async (e) => {
      try {
        await api('/api/settings/startup', { method: 'PUT', body: JSON.stringify({ enabled: e.target.checked }) });
        showToast(e.target.checked ? 'Will start with Windows' : 'Removed from Windows startup');
      } catch (err) {
        showToast(err.message, true);
      }
    };

    $('export-deck-btn').onclick = () => {
      if (!state.deck) return;
      const blob = new Blob([JSON.stringify(state.deck, null, 2)], { type: 'application/json' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `pocketdeck-layout-${new Date().toISOString().slice(0, 10)}.json`;
      a.click();
      URL.revokeObjectURL(url);
      showToast('Deck layout exported');
    };

    $('import-deck-input').onchange = async (e) => {
      const file = e.target.files?.[0];
      if (!file) return;
      try {
        const text = await file.text();
        const parsed = JSON.parse(text);
        if (!Array.isArray(parsed.profiles) || parsed.profiles.length === 0) {
          throw new Error('Invalid deck JSON: missing profiles array');
        }
        state.deck = parsed;
        state.activeProfileId = parsed.activeProfileId || parsed.profiles[0].id;
        state.activePageId = getActiveProfile()?.pages[0]?.id;
        state.selectedSlot = null;
        renderAll();
        scheduleSave();
        showToast('Deck layout imported & synced');
      } catch (err) {
        showToast(`Import failed: ${err.message}`, true);
      } finally {
        e.target.value = '';
      }
    };

    $('open-pair-btn').onclick = openPairModal;
    $('clients-pill').onclick = openPairModal;
    $('obs-pill').onclick = openObsModal;
  }

  function bindInspectorEvents() {
    $('btn-label').oninput = (e) => updateSelectedButton(b => { b.label = e.target.value; });
    $('btn-sublabel').oninput = (e) => updateSelectedButton(b => { b.sublabel = e.target.value; });
    $('btn-bg-color').oninput = (e) => updateSelectedButton(b => { b.backgroundColor = e.target.value; });
    $('btn-accent-color').oninput = (e) => updateSelectedButton(b => { b.accentColor = e.target.value; });

    $('action-type').onchange = (e) => {
      const nextType = e.target.value;
      updateSelectedButton(b => {
        b.action = { type: nextType, params: {} };
      });
      renderInspector();
    };

    $('icon-file-input').onchange = async (e) => {
      const file = e.target.files?.[0];
      if (!file) return;
      try {
        const fd = new FormData();
        fd.append('file', file);
        const res = await api('/api/icons', { method: 'POST', body: fd });
        updateSelectedButton(b => { b.iconUrl = res.url; });
        renderInspector();
        showToast('Custom icon uploaded');
      } catch (err) {
        showToast(err.message, true);
      } finally {
        e.target.value = '';
      }
    };

    $('remove-custom-icon-btn').onclick = () => {
      updateSelectedButton(b => { b.iconUrl = null; });
      renderInspector();
    };

    $('clear-slot-btn').onclick = () => {
      const page = getActivePage();
      if (!page || state.selectedSlot === null) return;
      page.buttons = page.buttons.filter(b => b.slot !== state.selectedSlot);
      state.selectedSlot = null;
      renderGrid();
      renderInspector();
      scheduleSave();
    };

    $('test-action-btn').onclick = async () => {
      const btn = getButtonAtSlot(state.selectedSlot);
      if (!btn) return;
      try {
        const res = await api('/api/actions/test', { method: 'POST', body: JSON.stringify(btn.action) });
        showToast(res.message || (res.success ? 'Action executed' : 'Action failed'), !res.success);
      } catch (err) {
        showToast(err.message, true);
      }
    };
  }

  function bindModalEvents() {
    document.querySelectorAll('[data-close-modal]').forEach(btn => {
      btn.onclick = () => $(btn.dataset.closeModal).classList.add('hidden');
    });

    document.querySelectorAll('.modal-backdrop').forEach(bg => {
      bg.onclick = (e) => { if (e.target === bg) bg.classList.add('hidden'); };
    });

    $('pair-host-select').onchange = (e) => loadPairingModalData(e.target.value);

    $('copy-token-btn').onclick = async () => {
      try {
        await navigator.clipboard.writeText($('pair-token-val').textContent);
        showToast('Token copied');
      } catch {
        showToast('Could not access clipboard', true);
      }
    };

    $('rotate-token-btn').onclick = async () => {
      if (!confirm('Generate a new pairing token? Paired phones will need to re-scan the QR code.')) return;
      await api('/api/pairing/rotate-token', { method: 'POST' });
      await loadPairingModalData($('pair-host-select').value);
      showToast('Pairing token rotated');
    };

    $('obs-save-btn').onclick = async () => {
      const pwd = $('obs-password').value;
      await api('/api/obs/settings', {
        method: 'PUT',
        body: JSON.stringify({
          enabled: $('obs-enabled').checked,
          host: $('obs-host').value.trim() || '127.0.0.1',
          port: parseInt($('obs-port').value, 10) || 4455,
          password: pwd === '' ? '__KEEP_EXISTING__' : pwd
        })
      });
      showToast('OBS settings saved — connecting...');
      setTimeout(refreshObsModalStatus, 1000);
    };

    $('obs-reconnect-btn').onclick = async () => {
      await api('/api/obs/reconnect', { method: 'POST' });
      showToast('Reconnecting to OBS...');
      setTimeout(refreshObsModalStatus, 1000);
    };
  }

  async function openPairModal() {
    $('pair-modal').classList.remove('hidden');
    await loadPairingModalData();
  }

  async function loadPairingModalData(selectedHost) {
    const query = selectedHost ? `?host=${encodeURIComponent(selectedHost)}` : '';
    const info = await api(`/api/pairing${query}`);
    const sel = $('pair-host-select');
    sel.innerHTML = '';
    for (const ip of info.candidateHosts) {
      const o = document.createElement('option');
      o.value = ip;
      o.textContent = ip;
      if (ip === info.host) o.selected = true;
      sel.appendChild(o);
    }

    $('pair-host-val').textContent = info.host;
    $('pair-port-val').textContent = String(info.port);
    $('pair-token-val').textContent = info.token;
    $('fw-port').textContent = String(info.port);
    $('fw-cmd').textContent = `New-NetFirewallRule -DisplayName "PocketDeck" -Direction Inbound -Protocol TCP -LocalPort ${info.port} -Action Allow -Profile Private`;
    $('pair-qr-img').src = `/api/pairing/qr.png?host=${encodeURIComponent(info.host)}&t=${Date.now()}`;

    const list = $('connected-list');
    list.innerHTML = '';
    const phones = (info.connectedClients || []).filter(c => c.clientType !== 'configurator');
    if (phones.length === 0) {
      const li = document.createElement('li');
      li.textContent = 'No phones connected yet';
      list.appendChild(li);
    } else {
      for (const c of phones) {
        const li = document.createElement('li');
        li.innerHTML = `<strong>${escapeHtml(c.deviceName)}</strong><span>${escapeHtml(c.remoteIp)}</span>`;
        list.appendChild(li);
      }
    }
  }

  async function openObsModal() {
    $('obs-modal').classList.remove('hidden');
    const cfg = await api('/api/config');
    $('obs-enabled').checked = !!cfg.obs.enabled;
    $('obs-host').value = cfg.obs.host || '127.0.0.1';
    $('obs-port').value = cfg.obs.port || 4455;
    $('obs-password').value = '';
    $('obs-password').placeholder = cfg.obs.hasPassword ? '•••••••• (saved; enter new to change)' : 'Optional OBS WebSocket password';
    await refreshObsModalStatus();
  }

  async function refreshObsModalStatus() {
    const st = await api('/api/obs/status');
    state.obsStatus = st;
    updateObsPill(st.connected);
    const box = $('obs-modal-status');
    if (st.connected) {
      box.textContent = `Connected to OBS • Scene: ${st.currentScene || '—'} • ${st.scenes.length} scenes, ${st.inputs.length} inputs`;
      box.style.borderColor = 'rgba(34,197,94,0.45)';
    } else {
      box.textContent = `Disconnected${st.lastError ? ': ' + st.lastError : ''}`;
      box.style.borderColor = 'rgba(255,255,255,0.08)';
    }
  }

  function normalizeHex(hex, fallback) {
    return /^#[0-9a-fA-F]{6}$/.test(hex || '') ? hex : fallback;
  }

  function tintHex(hex, delta) {
    const clean = normalizeHex(hex, '#1C2028').slice(1);
    const r = Math.min(255, Math.max(0, parseInt(clean.slice(0, 2), 16) + delta));
    const g = Math.min(255, Math.max(0, parseInt(clean.slice(2, 4), 16) + delta));
    const b = Math.min(255, Math.max(0, parseInt(clean.slice(4, 6), 16) + delta));
    return `#${r.toString(16).padStart(2, '0')}${g.toString(16).padStart(2, '0')}${b.toString(16).padStart(2, '0')}`;
  }

  function escapeHtml(str) {
    return String(str).replace(/[&<>"']/g, m => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[m]));
  }

  init().catch(err => showToast(`Failed to load PocketDeck: ${err.message}`, true));
})();
