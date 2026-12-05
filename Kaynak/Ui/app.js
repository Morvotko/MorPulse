(() => {
  "use strict";

  const I18N = {
    tr: {
      "nav.cockpit": "Kokpit",
      "nav.overlay": "Oyun HUD'ı",
      "nav.sessions": "Oturumlar",
      "nav.system": "Sistem & Güç",

      "sidebar.startup": "Windows ile başlat",
      "sidebar.lang": "TR | EN",
      "sidebar.installDriver": "CPU sürücüsünü kur",

      "cockpit.title": "Kokpit",
      "cockpit.statusLive": "Canlı",
      "cockpit.statusDriverMissing": "Sürücü Eksik",
      "cockpit.statusReadFailed": "Okuma Hatası",
      "cockpit.resetMinMax": "Min/Maks sıfırla",
      "cockpit.cpuTag": "İŞLEMCİ",
      "cockpit.gpuTag": "EKRAN KARTI",
      "cockpit.package": "Paket",
      "cockpit.core": "Çekirdek",
      "cockpit.clock": "Saat",
      "cockpit.power": "Paket Gücü",
      "cockpit.usage": "Kullanım",
      "cockpit.hotspot": "Hot Spot / VRAM",
      "cockpit.fan": "Fan",
      "cockpit.telemetryChart": "Canlı Sıcaklık Telemetrisi",
      "cockpit.cpuShort": "CPU",
      "cockpit.gpuShort": "GPU",
      "cockpit.range60s": "60sn",
      "cockpit.range5m": "5dk",
      "cockpit.ramTitle": "Bellek Katmanları",
      "cockpit.quickRelief": "Rahatlat",
      "cockpit.ramActive": "Aktif",
      "cockpit.ramStandby": "Bekleme (Standby)",
      "cockpit.ramFree": "Boş",
      "cockpit.extraTag": "DONANIM",

      "overlay.title": "Oyun HUD'ı",
      "overlay.toggle": "Göstergeyi Aç / Kapat",
      "overlay.toggleOpen": "Göstergeyi Kapat",
      "overlay.toggleClosed": "Göstergeyi Aç",
      "overlay.previewTitle": "Canlı Sahne Önizlemesi",
      "overlay.autoSaveHint": "Değişiklikler anında kaydedilir",
      "overlay.metricsTitle": "Görünür Metrikler",
      "overlay.layout": "Düzen",
      "overlay.layoutHorizontal": "Yatay",
      "overlay.layoutVertical": "Dikey",
      "overlay.layoutMinimal": "Minimal",
      "overlay.mCpuTemp": "CPU °C",
      "overlay.mCpuLoad": "CPU %",
      "overlay.mGpuTemp": "GPU °C",
      "overlay.mGpuLoad": "GPU %",
      "overlay.mVram": "VRAM",
      "overlay.mFps": "FPS",
      "overlay.m1Low": "1% Low",
      "overlay.m01Low": "0.1% Low",
      "overlay.mMs": "MS",
      "overlay.mGraph": "Frametime Grafiği",
      "overlay.mPower": "Güç (W)",
      "overlay.tempWarn": "Sıcaklık uyarı renkleri",
      "overlay.appearanceTitle": "Konum, Stil & Kısayollar",
      "overlay.defaults": "Varsayılanlar",
      "overlay.corner": "Konum",
      "overlay.cornerTL": "Sol Üst",
      "overlay.cornerTR": "Sağ Üst",
      "overlay.cornerBL": "Sol Alt",
      "overlay.cornerBR": "Sağ Alt",
      "overlay.size": "Boyut",
      "overlay.offsetX": "X Ofset (px)",
      "overlay.offsetY": "Y Ofset (px)",
      "overlay.opacity": "Saydamlık",
      "overlay.textColor": "Yazı Rengi",
      "overlay.bgColor": "Arka Plan",
      "overlay.hotkey": "HUD Kısayolu",
      "overlay.recHotkey": "Kayıt Kısayolu",
      "overlay.hotkeyListening": "Tuş kombinasyonu...",
      "overlay.hotkeyOverlayFail": "HUD kısayolu kaydedilemedi (başka uygulama kullanıyor olabilir).",
      "overlay.hotkeyRecordFail": "Kayıt kısayolu kaydedilemedi (başka uygulama kullanıyor olabilir).",

      "sessions.title": "Oturumlar",
      "sessions.idle": "Hazır",
      "sessions.recording": "Kaydediliyor",
      "sessions.autoRecord": "Oyun açılınca otomatik kaydet",
      "sessions.startRecord": "Kaydı Başlat",
      "sessions.stopRecord": "Kaydı Durdur",
      "sessions.recent": "Son 25 Oturum",
      "sessions.noList": "Henüz kaydedilmiş oturum yok.",
      "sessions.empty": "İncelemek için soldan bir oturum seçin veya yeni kayıt başlatın.",
      "sessions.exportPng": "PNG Karne İndir",
      "sessions.exportCsv": "CSV İndir",
      "sessions.delete": "Sil",
      "sessions.avgFps": "Ort. FPS",
      "sessions.onePctLow": "1% Low",
      "sessions.zeroOnePctLow": "0.1% Low",
      "sessions.stutter": "Takılma",
      "sessions.maxTemps": "Maks CPU / GPU",
      "sessions.noChart": "Bu oturum için zaman çizelgesi verisi yok.",

      "system.title": "Sistem & Güç",
      "system.reliefTitle": "Bellek Basınç Kadranı",
      "system.reliefHint": "Bekleme (Standby) listesini temizlemek için kadrana tıklayın.",
      "system.autoRam": "Otomatik Temizlik",
      "system.ramPctThreshold": "RAM % Eşiği",
      "system.ramMinStandby": "Min Standby (GiB)",
      "system.powerPlans": "Windows Güç Planı",
      "system.activePlan": "Aktif",
      "system.noPowerPlans": "Güç planı bulunamadı.",
      "system.gameMode": "Oyun Otomasyonu",
      "system.gmOverlay": "Oyun açılınca HUD'ı göster",
      "system.gmPower": "Otomatik güç planı değiştir",
      "system.gmPowerPlan": "Hedef Güç Planı",
      "system.gmRam": "Oyun başlarken RAM rahatlat",
      "system.thermalAlerts": "Sıcaklık Uyarıları",
      "system.alertsEnabled": "Uyarı bildirimleri aktif",
      "system.cpuThresh": "CPU Eşiği (°C)",
      "system.gpuThresh": "GPU Eşiği (°C)",
      "system.sustainSec": "Süreklilik (sn)",
      "system.topCpu": "Anlık CPU Tüketicileri",
      "system.topRam": "Anlık Bellek Tüketicileri",
      "system.procName": "İşlem",
      "system.procCpu": "CPU %",
      "system.procRam": "Bellek",
      "system.noProcesses": "Veri bekleniyor..."
    },
    en: {
      "nav.cockpit": "Cockpit",
      "nav.overlay": "Game HUD",
      "nav.sessions": "Sessions",
      "nav.system": "System & Power",

      "sidebar.startup": "Start with Windows",
      "sidebar.lang": "TR | EN",
      "sidebar.installDriver": "Install CPU driver",

      "cockpit.title": "Cockpit",
      "cockpit.statusLive": "Live",
      "cockpit.statusDriverMissing": "Driver Missing",
      "cockpit.statusReadFailed": "Read Error",
      "cockpit.resetMinMax": "Reset Min/Max",
      "cockpit.cpuTag": "PROCESSOR",
      "cockpit.gpuTag": "GRAPHICS",
      "cockpit.package": "Package",
      "cockpit.core": "Core",
      "cockpit.clock": "Clock",
      "cockpit.power": "Package Power",
      "cockpit.usage": "Usage",
      "cockpit.hotspot": "Hot Spot / VRAM",
      "cockpit.fan": "Fan",
      "cockpit.telemetryChart": "Live Thermal Telemetry",
      "cockpit.cpuShort": "CPU",
      "cockpit.gpuShort": "GPU",
      "cockpit.range60s": "60s",
      "cockpit.range5m": "5m",
      "cockpit.ramTitle": "Memory Layers",
      "cockpit.quickRelief": "Relieve",
      "cockpit.ramActive": "Active",
      "cockpit.ramStandby": "Standby",
      "cockpit.ramFree": "Free",
      "cockpit.extraTag": "HARDWARE",

      "overlay.title": "Game HUD",
      "overlay.toggle": "Toggle Overlay",
      "overlay.toggleOpen": "Hide Overlay",
      "overlay.toggleClosed": "Show Overlay",
      "overlay.previewTitle": "Live Scene Preview",
      "overlay.autoSaveHint": "Changes are saved automatically",
      "overlay.metricsTitle": "Visible Metrics",
      "overlay.layout": "Layout",
      "overlay.layoutHorizontal": "Horizontal",
      "overlay.layoutVertical": "Vertical",
      "overlay.layoutMinimal": "Minimal",
      "overlay.mCpuTemp": "CPU °C",
      "overlay.mCpuLoad": "CPU %",
      "overlay.mGpuTemp": "GPU °C",
      "overlay.mGpuLoad": "GPU %",
      "overlay.mVram": "VRAM",
      "overlay.mFps": "FPS",
      "overlay.m1Low": "1% Low",
      "overlay.m01Low": "0.1% Low",
      "overlay.mMs": "MS",
      "overlay.mGraph": "Frametime Graph",
      "overlay.mPower": "Power (W)",
      "overlay.tempWarn": "Thermal warning colors",
      "overlay.appearanceTitle": "Position, Style & Hotkeys",
      "overlay.defaults": "Defaults",
      "overlay.corner": "Position",
      "overlay.cornerTL": "Top Left",
      "overlay.cornerTR": "Top Right",
      "overlay.cornerBL": "Bottom Left",
      "overlay.cornerBR": "Bottom Right",
      "overlay.size": "Size",
      "overlay.offsetX": "X Offset (px)",
      "overlay.offsetY": "Y Offset (px)",
      "overlay.opacity": "Opacity",
      "overlay.textColor": "Text Color",
      "overlay.bgColor": "Background",
      "overlay.hotkey": "HUD Hotkey",
      "overlay.recHotkey": "Record Hotkey",
      "overlay.hotkeyListening": "Press key combo...",
      "overlay.hotkeyOverlayFail": "HUD hotkey could not be registered (may be in use).",
      "overlay.hotkeyRecordFail": "Record hotkey could not be registered (may be in use).",

      "sessions.title": "Sessions",
      "sessions.idle": "Idle",
      "sessions.recording": "Recording",
      "sessions.autoRecord": "Auto-record when game starts",
      "sessions.startRecord": "Start Recording",
      "sessions.stopRecord": "Stop Recording",
      "sessions.recent": "Last 25 Sessions",
      "sessions.noList": "No recorded sessions yet.",
      "sessions.empty": "Select a session on the left to inspect, or start a new recording.",
      "sessions.exportPng": "Export PNG Card",
      "sessions.exportCsv": "Export CSV",
      "sessions.delete": "Delete",
      "sessions.avgFps": "Avg FPS",
      "sessions.onePctLow": "1% Low",
      "sessions.zeroOnePctLow": "0.1% Low",
      "sessions.stutter": "Stutter",
      "sessions.maxTemps": "Max CPU / GPU",
      "sessions.noChart": "No timeline data for this session.",

      "system.title": "System & Power",
      "system.reliefTitle": "Memory Pressure Dial",
      "system.reliefHint": "Click the dial to purge the Standby memory list.",
      "system.autoRam": "Auto Clean",
      "system.ramPctThreshold": "RAM % Threshold",
      "system.ramMinStandby": "Min Standby (GiB)",
      "system.powerPlans": "Windows Power Plan",
      "system.activePlan": "Active",
      "system.noPowerPlans": "No power plans found.",
      "system.gameMode": "Game Automation",
      "system.gmOverlay": "Show HUD when game starts",
      "system.gmPower": "Auto-switch power plan",
      "system.gmPowerPlan": "Target Power Plan",
      "system.gmRam": "Relieve RAM on game launch",
      "system.thermalAlerts": "Thermal Alerts",
      "system.alertsEnabled": "Alert notifications enabled",
      "system.cpuThresh": "CPU Threshold (°C)",
      "system.gpuThresh": "GPU Threshold (°C)",
      "system.sustainSec": "Sustain (sec)",
      "system.topCpu": "Live CPU Consumers",
      "system.topRam": "Live Memory Consumers",
      "system.procName": "Process",
      "system.procCpu": "CPU %",
      "system.procRam": "Memory",
      "system.noProcesses": "Waiting for data..."
    }
  };

  const DEFAULT_SETTINGS = {
    language: "tr",
    cpuThreshold: 85,
    gpuThreshold: 80,
    thermalAlertsEnabled: true,
    thermalSustainSeconds: 5,
    autoRamCleanEnabled: false,
    autoRamCleanThresholdPercent: 85,
    autoRamCleanMinStandbyGb: 2.0,
    gameModeAutoOverlay: false,
    gameModeAutoPowerPlan: false,
    gameModeTargetPowerPlanGuid: "",
    gameModeAutoRamClean: false,
    autoRecordSessions: true,
    overlayHotkey: "Ctrl+Shift+O",
    recordHotkey: "Ctrl+Shift+R"
  };

  const DEFAULT_OVERLAY = {
    showCpu: true,
    showCpuLoad: false,
    showGpu: true,
    showGpuLoad: false,
    showVram: false,
    showPower: false,
    showFps: true,
    showLow1Percent: false,
    showLow01Percent: false,
    showFrameTime: false,
    showFrametimeGraph: false,
    temperatureWarnings: true,
    corner: "topLeft",
    layout: "horizontal",
    offsetX: 0,
    offsetY: 0,
    sizePercent: 100,
    opacityPercent: 93,
    textRgb: 0xEDF3FB,
    backgroundRgb: 0x101620
  };

  const OVERLAY_METRIC_MAP = {
    cpuTemp: "showCpu",
    cpuLoad: "showCpuLoad",
    gpuTemp: "showGpu",
    gpuLoad: "showGpuLoad",
    vram: "showVram",
    fps: "showFps",
    fps1Low: "showLow1Percent",
    fps01Low: "showLow01Percent",
    frametimeMs: "showFrameTime",
    frametimeGraph: "showFrametimeGraph",
    power: "showPower"
  };

  const appState = {
    activeTab: "cockpit",
    chartRangeSeconds: 60,
    settings: { ...DEFAULT_SETTINGS },
    overlayPreferences: { ...DEFAULT_OVERLAY },
    overlayEnabled: false,
    startupEnabled: false,
    driverMissing: false,
    readFailed: false,
    recording: { isRecording: false, gameName: null, elapsedSeconds: 0 },
    powerPlans: [],
    sessions: [],
    selectedSessionId: null,
    history: [],
    samples: [],
    ram: null,
    processes: { topCpu: [], topRam: [] },
    lastMemoryMessage: null,
    chartHoverIndex: -1
  };

  const $ = (sel, root = document) => root.querySelector(sel);
  const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));

  function postHost(type, payload = {}) {
    try {
      window.chrome?.webview?.postMessage(JSON.stringify({ type, ...payload }));
    } catch (_) {
      // Ignore outside WebView2
    }
  }

  function lang() {
    return appState.settings?.language === "en" ? "en" : "tr";
  }

  function t(key) {
    const l = lang();
    return I18N[l]?.[key] ?? I18N.tr[key] ?? key;
  }

  function applyI18n() {
    document.documentElement.lang = lang();
    for (const el of $$("[data-i18n]")) {
      const key = el.getAttribute("data-i18n");
      if (key) el.textContent = t(key);
    }
    renderStatusPill();
    renderOverlayToggleButton();
    renderRecordingStatus();
    renderPowerPlans();
    renderSessionsList();
    renderSelectedSession();
    renderReliefMessage();
  }

  function rgbIntToHex(rgb) {
    const clamped = Number.isFinite(rgb) ? Math.max(0, Math.min(0xFFFFFF, rgb | 0)) : 0;
    return "#" + clamped.toString(16).padStart(6, "0");
  }

  function hexToRgbInt(hex) {
    if (typeof hex !== "string") return 0;
    const clean = hex.replace(/^#/, "");
    const parsed = parseInt(clean, 16);
    return Number.isFinite(parsed) ? Math.max(0, Math.min(0xFFFFFF, parsed)) : 0;
  }

  function rgbIntToRgba(rgb, alpha) {
    const r = (rgb >> 16) & 255;
    const g = (rgb >> 8) & 255;
    const b = rgb & 255;
    return `rgba(${r}, ${g}, ${b}, ${alpha})`;
  }

  function fmtNum(val, decimals = 0) {
    if (typeof val !== "number" || !Number.isFinite(val)) return "--";
    return decimals > 0 ? val.toFixed(decimals) : String(Math.round(val));
  }

  function fmtDuration(totalSec) {
    const sec = Math.max(0, Math.floor(Number(totalSec) || 0));
    const h = Math.floor(sec / 3600);
    const m = Math.floor((sec % 3600) / 60);
    const s = sec % 60;
    const mm = String(m).padStart(2, "0");
    const ss = String(s).padStart(2, "0");
    return h > 0 ? `${h}:${mm}:${ss}` : `${mm}:${ss}`;
  }

  function fmtDate(iso) {
    if (!iso) return "--";
    try {
      const d = new Date(iso);
      return d.toLocaleString(lang() === "en" ? "en-US" : "tr-TR", {
        day: "2-digit",
        month: "short",
        hour: "2-digit",
        minute: "2-digit"
      });
    } catch {
      return iso;
    }
  }

  function showToast(message, level = "info") {
    const container = $("#toast-container");
    if (!container || !message) return;

    const el = document.createElement("div");
    el.className = "toast";
    if (level === "warning" || level === "warn") el.classList.add("warn");
    else if (level === "error" || level === "crit") el.classList.add("crit");
    el.textContent = message;
    container.appendChild(el);

    setTimeout(() => {
      el.remove();
    }, 4200);
  }

  // --- Navigation ---
  function switchTab(tab) {
    if (!tab || !$(`#view-${tab}`)) return;
    appState.activeTab = tab;

    for (const btn of $$(".nav-item")) {
      btn.classList.toggle("active", btn.dataset.tab === tab);
    }
    for (const view of $$(".view")) {
      view.classList.toggle("active", view.id === `view-${tab}`);
    }

    postHost("tabChanged", { tab });

    if (tab === "cockpit") requestAnimationFrame(drawTelemetryChart);
    if (tab === "sessions") requestAnimationFrame(drawSessionChart);
    if (tab === "overlay") renderOverlayPreview();
  }

  // --- Status & Sidebar ---
  function renderStatusPill() {
    const pill = $("#cockpit-status");
    if (!pill) return;
    pill.classList.remove("warn", "crit");
    if (appState.driverMissing) {
      pill.textContent = t("cockpit.statusDriverMissing");
      pill.classList.add("warn");
    } else if (appState.readFailed) {
      pill.textContent = t("cockpit.statusReadFailed");
      pill.classList.add("crit");
    } else {
      pill.textContent = t("cockpit.statusLive");
    }

    const driverBtn = $("#btn-driver");
    if (driverBtn) {
      driverBtn.classList.toggle("hidden", !appState.driverMissing);
    }
  }

  function renderSidebarControls() {
    const startup = $("#chk-startup");
    if (startup) startup.checked = !!appState.startupEnabled;
    renderStatusPill();
  }

  // --- Cockpit Gauges & Telemetry ---
  function updateDial(slotId, value, threshold) {
    const slot = $(slotId);
    if (!slot) return;
    const fill = $(".dial-fill", slot);
    const valEl = $(".dial-value", slot);
    if (!fill || !valEl) return;

    const len = typeof fill.getTotalLength === "function" ? fill.getTotalLength() || 207.35 : 207.35;
    fill.style.strokeDasharray = String(len);

    if (typeof value !== "number" || !Number.isFinite(value)) {
      fill.style.strokeDashoffset = String(len);
      fill.classList.remove("warn", "crit");
      valEl.textContent = "--°";
      return;
    }

    const ratio = Math.max(0, Math.min(1, value / 100));
    fill.style.strokeDashoffset = String(len * (1 - ratio));
    valEl.textContent = `${Math.round(value)}°`;

    fill.classList.remove("warn", "crit");
    if (value >= threshold) fill.classList.add("crit");
    else if (value >= threshold - 10) fill.classList.add("warn");
  }

  function findSample(key) {
    return appState.samples.find((s) => s.key === key);
  }

  function renderCockpitTelemetry() {
    const cpuTemp = findSample("cpu-temperature");
    const cpuClock = findSample("cpu-clock");
    const cpuPower = findSample("cpu-power");
    const cpuLoad = findSample("cpu-load");

    const gpuTemp = findSample("gpu-temperature");
    const gpuClock = findSample("gpu-clock");
    const gpuPower = findSample("gpu-power");
    const gpuLoad = findSample("gpu-load");
    const gpuHotSpot = findSample("gpu-hotspot");
    const gpuVramUsed = findSample("gpu-vram-used");
    const gpuVramTotal = findSample("gpu-vram-total");
    const gpuFan = findSample("gpu-fan");

    const cpuNameEl = $("#cpu-name");
    if (cpuNameEl) cpuNameEl.textContent = cpuTemp?.component || cpuLoad?.component || "--";

    const cpuMinMaxEl = $("#cpu-minmax");
    if (cpuMinMaxEl) {
      cpuMinMaxEl.textContent = `${fmtNum(cpuTemp?.minimum)} / ${fmtNum(cpuTemp?.maximum)} °C`;
    }

    updateDial("#gauge-cpu", cpuTemp?.value, appState.settings.cpuThreshold);

    const cpuClockEl = $("#cpu-clock");
    if (cpuClockEl) cpuClockEl.textContent = cpuClock?.value != null ? `${fmtNum(cpuClock.value)} ${cpuClock.unit || "MHz"}` : "-- MHz";
    const cpuPowerEl = $("#cpu-power");
    if (cpuPowerEl) cpuPowerEl.textContent = cpuPower?.value != null ? `${fmtNum(cpuPower.value, 1)} ${cpuPower.unit || "W"}` : "-- W";
    const cpuUsageEl = $("#cpu-usage");
    if (cpuUsageEl) cpuUsageEl.textContent = cpuLoad?.value != null ? `${fmtNum(cpuLoad.value)} %` : "-- %";

    const gpuNameEl = $("#gpu-name");
    if (gpuNameEl) gpuNameEl.textContent = gpuTemp?.component || gpuLoad?.component || "--";

    const gpuMinMaxEl = $("#gpu-minmax");
    if (gpuMinMaxEl) {
      gpuMinMaxEl.textContent = `${fmtNum(gpuTemp?.minimum)} / ${fmtNum(gpuTemp?.maximum)} °C`;
    }

    updateDial("#gauge-gpu", gpuTemp?.value, appState.settings.gpuThreshold);

    const gpuClockEl = $("#gpu-clock");
    if (gpuClockEl) gpuClockEl.textContent = gpuClock?.value != null ? `${fmtNum(gpuClock.value)} ${gpuClock.unit || "MHz"}` : "-- MHz";
    const gpuPowerEl = $("#gpu-power");
    if (gpuPowerEl) gpuPowerEl.textContent = gpuPower?.value != null ? `${fmtNum(gpuPower.value, 1)} ${gpuPower.unit || "W"}` : "-- W";
    const gpuUsageEl = $("#gpu-usage");
    if (gpuUsageEl) gpuUsageEl.textContent = gpuLoad?.value != null ? `${fmtNum(gpuLoad.value)} %` : "-- %";

    const gpuHotVramEl = $("#gpu-hotspot-vram");
    if (gpuHotVramEl) {
      const hs = gpuHotSpot?.value != null ? `${fmtNum(gpuHotSpot.value)}°` : "--°";
      let vramStr = "--";
      if (gpuVramUsed?.value != null) {
        const cap = gpuVramUsed.capacity ?? gpuVramTotal?.value;
        const unit = gpuVramUsed.unit || "GiB";
        const dec = unit === "GiB" ? 1 : 0;
        vramStr = cap != null
          ? `${fmtNum(gpuVramUsed.value, dec)}/${fmtNum(cap, dec)} ${unit}`
          : `${fmtNum(gpuVramUsed.value, dec)} ${unit}`;
      }
      gpuHotVramEl.textContent = `${hs} / ${vramStr}`;
    }

    const gpuFanEl = $("#gpu-fan");
    if (gpuFanEl) {
      gpuFanEl.textContent = gpuFan?.value != null ? `${fmtNum(gpuFan.value)} ${gpuFan.unit || "%"}` : "-- %";
    }

    renderRam();
    renderExtraDevices();
    if (appState.activeTab === "cockpit") {
      drawTelemetryChart();
    }
  }

  function renderRam() {
    const ram = appState.ram;
    const summaryEl = $("#ram-summary");
    const activeBar = $("#ram-bar-active");
    const standbyBar = $("#ram-bar-standby");
    const freeBar = $("#ram-bar-free");
    const activeVal = $("#ram-val-active");
    const standbyVal = $("#ram-val-standby");
    const freeVal = $("#ram-val-free");

    if (!ram || !ram.totalGiB) {
      if (summaryEl) summaryEl.textContent = "-- / -- GiB";
      return;
    }

    const total = Math.max(0.1, ram.totalGiB);
    const activePct = Math.max(0, Math.min(100, (ram.activeGiB / total) * 100));
    const standbyPct = Math.max(0, Math.min(100 - activePct, (ram.standbyGiB / total) * 100));
    const freePct = Math.max(0, 100 - activePct - standbyPct);

    if (summaryEl) summaryEl.textContent = `${ram.usedGiB.toFixed(1)} / ${ram.totalGiB.toFixed(1)} GiB`;
    if (activeBar) activeBar.style.width = `${activePct.toFixed(1)}%`;
    if (standbyBar) standbyBar.style.width = `${standbyPct.toFixed(1)}%`;
    if (freeBar) freeBar.style.width = `${freePct.toFixed(1)}%`;
    if (activeVal) activeVal.textContent = `${ram.activeGiB.toFixed(1)} GiB`;
    if (standbyVal) standbyVal.textContent = `${ram.standbyGiB.toFixed(1)} GiB`;
    if (freeVal) freeVal.textContent = `${ram.freeGiB.toFixed(1)} GiB`;

    // System tab relief dial
    const reliefPctEl = $("#relief-pct");
    const reliefArc = $(".relief-arc");
    const pct = Math.max(0, Math.min(100, Math.round(ram.loadPercent ?? ((ram.usedGiB / total) * 100))));
    if (reliefPctEl) reliefPctEl.textContent = `${pct}%`;
    if (reliefArc) {
      const circ = 314.16;
      reliefArc.style.strokeDasharray = String(circ);
      reliefArc.style.strokeDashoffset = String(circ * (1 - pct / 100));
    }
  }

  function renderExtraDevices() {
    const container = $("#extra-devices");
    if (!container) return;

    const groups = new Map();
    for (const s of appState.samples) {
      if (!s || s.componentKey === "cpu" || s.componentKey === "gpu" || s.componentKey === "ram") continue;
      const gKey = `${s.componentKey || "other"}::${s.component || ""}`;
      if (!groups.has(gKey)) {
        groups.set(gKey, { component: s.component || t("cockpit.extraTag"), rows: [] });
      }
      groups.get(gKey).rows.push(s);
    }

    container.innerHTML = "";
    for (const group of groups.values()) {
      const card = document.createElement("article");
      card.className = "card";

      const top = document.createElement("div");
      top.className = "gauge-card-top";
      const meta = document.createElement("div");
      meta.className = "device-meta";
      const tag = document.createElement("span");
      tag.className = "device-tag";
      tag.textContent = t("cockpit.extraTag");
      const name = document.createElement("h3");
      name.className = "device-name";
      name.textContent = group.component;
      meta.append(tag, name);
      top.appendChild(meta);

      const list = document.createElement("dl");
      list.className = "metric-list";
      for (const s of group.rows) {
        const row = document.createElement("div");
        row.className = "metric-row";
        const dt = document.createElement("dt");
        dt.textContent = s.label || s.key;
        const dd = document.createElement("dd");
        dd.className = "tabular";
        const dec = s.unit === "°C" || s.unit === "W" ? 1 : 0;
        dd.textContent = s.value != null ? `${fmtNum(s.value, dec)} ${s.unit || ""}`.trim() : "--";
        row.append(dt, dd);
        list.appendChild(row);
      }

      card.append(top, list);
      container.appendChild(card);
    }
  }

  // --- Live Telemetry Canvas Chart ---
  function getVisibleHistory() {
    const pts = appState.history;
    if (!pts.length) return [];
    const latestTs = pts[pts.length - 1].timestampMs;
    if (!latestTs) return pts.slice(-appState.chartRangeSeconds);
    const cutoff = latestTs - appState.chartRangeSeconds * 1000;
    const filtered = pts.filter((p) => p.timestampMs >= cutoff);
    return filtered.length >= 2 ? filtered : pts.slice(-Math.min(pts.length, 60));
  }

  function drawTelemetryChart() {
    const canvas = $("#telemetry-chart");
    if (!canvas) return;
    const rect = canvas.getBoundingClientRect();
    if (rect.width < 10 || rect.height < 10) return;

    const dpr = window.devicePixelRatio || 1;
    const w = Math.floor(rect.width);
    const h = Math.floor(rect.height);
    if (canvas.width !== w * dpr || canvas.height !== h * dpr) {
      canvas.width = w * dpr;
      canvas.height = h * dpr;
    }

    const ctx = canvas.getContext("2d");
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, w, h);

    const padL = 34;
    const padR = 10;
    const padT = 10;
    const padB = 20;
    const plotW = Math.max(10, w - padL - padR);
    const plotH = Math.max(10, h - padT - padB);

    const minY = 20;
    const maxY = 105;

    // Grid lines
    ctx.strokeStyle = "rgba(255, 255, 255, 0.06)";
    ctx.lineWidth = 1;
    ctx.fillStyle = "#64748B";
    ctx.font = "11px 'Segoe UI', sans-serif";
    ctx.textAlign = "right";
    ctx.textBaseline = "middle";

    for (const temp of [30, 50, 70, 90]) {
      const y = padT + plotH * (1 - (temp - minY) / (maxY - minY));
      ctx.beginPath();
      ctx.moveTo(padL, y);
      ctx.lineTo(padL + plotW, y);
      ctx.stroke();
      ctx.fillText(`${temp}°`, padL - 6, y);
    }

    const pts = getVisibleHistory();
    if (pts.length < 2) return;

    const toX = (i) => padL + (i / (pts.length - 1)) * plotW;
    const toY = (val) => padT + plotH * (1 - (Math.max(minY, Math.min(maxY, val)) - minY) / (maxY - minY));

    const drawSeries = (getter, color) => {
      ctx.strokeStyle = color;
      ctx.lineWidth = 2;
      ctx.lineJoin = "round";
      ctx.lineCap = "round";
      ctx.beginPath();
      let started = false;
      for (let i = 0; i < pts.length; i++) {
        const v = getter(pts[i]);
        if (typeof v !== "number" || !Number.isFinite(v)) {
          started = false;
          continue;
        }
        const x = toX(i);
        const y = toY(v);
        if (!started) {
          ctx.moveTo(x, y);
          started = true;
        } else {
          ctx.lineTo(x, y);
        }
      }
      ctx.stroke();
    };

    drawSeries((p) => p.cpuTemp, "#34D399");
    drawSeries((p) => p.gpuTemp, "#38BDF8");

    if (appState.chartHoverIndex >= 0 && appState.chartHoverIndex < pts.length) {
      const idx = appState.chartHoverIndex;
      const hx = toX(idx);
      ctx.strokeStyle = "rgba(255, 255, 255, 0.22)";
      ctx.lineWidth = 1;
      ctx.beginPath();
      ctx.moveTo(hx, padT);
      ctx.lineTo(hx, padT + plotH);
      ctx.stroke();
    }
  }

  function setupTelemetryChartHover() {
    const canvas = $("#telemetry-chart");
    const tooltip = $("#chart-tooltip");
    if (!canvas || !tooltip) return;

    canvas.addEventListener("mousemove", (e) => {
      const pts = getVisibleHistory();
      if (pts.length < 2) {
        tooltip.classList.add("hidden");
        return;
      }
      const rect = canvas.getBoundingClientRect();
      const padL = 34;
      const padR = 10;
      const plotW = Math.max(10, rect.width - padL - padR);
      const relX = Math.max(0, Math.min(plotW, e.clientX - rect.left - padL));
      const idx = Math.round((relX / plotW) * (pts.length - 1));
      appState.chartHoverIndex = idx;

      const pt = pts[idx];
      const ago = Math.max(0, Math.round((pts[pts.length - 1].timestampMs - pt.timestampMs) / 1000));
      const cpuStr = pt.cpuTemp != null ? `${Math.round(pt.cpuTemp)}°C` : "--";
      const gpuStr = pt.gpuTemp != null ? `${Math.round(pt.gpuTemp)}°C` : "--";
      tooltip.textContent = `-${ago}s  |  CPU ${cpuStr}  •  GPU ${gpuStr}`;
      tooltip.classList.remove("hidden");

      const tipX = Math.min(rect.width - 150, Math.max(8, e.clientX - rect.left + 12));
      const tipY = Math.max(8, e.clientY - rect.top - 32);
      tooltip.style.left = `${tipX}px`;
      tooltip.style.top = `${tipY}px`;
      drawTelemetryChart();
    });

    canvas.addEventListener("mouseleave", () => {
      appState.chartHoverIndex = -1;
      tooltip.classList.add("hidden");
      drawTelemetryChart();
    });
  }

  // --- Overlay (Game HUD) ---
  function renderOverlayToggleButton() {
    const btn = $("#btn-toggle-overlay");
    if (!btn) return;
    const span = $("span[data-i18n]", btn);
    if (span) {
      span.textContent = appState.overlayEnabled ? t("overlay.toggleOpen") : t("overlay.toggleClosed");
    }
    btn.classList.toggle("btn-recording", !!appState.overlayEnabled);
  }

  function renderOverlayControls() {
    const p = appState.overlayPreferences;
    const s = appState.settings;

    const badge = $("#overlay-hotkey-badge");
    if (badge) badge.textContent = s.overlayHotkey || "Ctrl+Shift+O";

    const layoutEl = $("#ov-layout");
    if (layoutEl) layoutEl.value = p.layout || "horizontal";

    for (const chip of $$("#ov-metrics-group .metric-chip")) {
      const prop = OVERLAY_METRIC_MAP[chip.dataset.metric];
      chip.classList.toggle("active", !!(prop && p[prop]));
    }

    const tempWarn = $("#ov-temp-warn");
    if (tempWarn) tempWarn.checked = !!p.temperatureWarnings;

    const corner = $("#ov-corner");
    if (corner) corner.value = p.corner || "topLeft";

    const size = $("#ov-size");
    if (size) size.value = String(p.sizePercent ?? 100);

    const offX = $("#ov-offset-x");
    if (offX) offX.value = String(p.offsetX ?? 0);

    const offY = $("#ov-offset-y");
    if (offY) offY.value = String(p.offsetY ?? 0);

    const opacity = $("#ov-opacity");
    if (opacity) opacity.value = String(p.opacityPercent ?? 93);

    const textCol = $("#ov-text-color");
    if (textCol) textCol.value = rgbIntToHex(p.textRgb ?? DEFAULT_OVERLAY.textRgb);

    const bgCol = $("#ov-bg-color");
    if (bgCol) bgCol.value = rgbIntToHex(p.backgroundRgb ?? DEFAULT_OVERLAY.backgroundRgb);

    const ovHk = $("#ov-hotkey");
    if (ovHk && !ovHk.classList.contains("listening")) ovHk.value = s.overlayHotkey || "Ctrl+Shift+O";

    const recHk = $("#rec-hotkey");
    if (recHk && !recHk.classList.contains("listening")) recHk.value = s.recordHotkey || "Ctrl+Shift+R";

    renderOverlayToggleButton();
    renderOverlayPreview();
  }

  function renderOverlayPreview() {
    const box = $("#overlay-preview-box");
    const stage = $("#overlay-preview-stage");
    if (!box || !stage) return;

    const p = appState.overlayPreferences;
    const alpha = Math.max(0.25, Math.min(1, (p.opacityPercent ?? 93) / 100));
    box.style.color = rgbIntToHex(p.textRgb ?? DEFAULT_OVERLAY.textRgb);
    box.style.backgroundColor = rgbIntToRgba(p.backgroundRgb ?? DEFAULT_OVERLAY.backgroundRgb, alpha);

    const scale = Math.max(0.6, Math.min(1.7, (p.sizePercent ?? 100) / 100));
    const ox = Math.round((p.offsetX ?? 0) * 0.25);
    const oy = Math.round((p.offsetY ?? 0) * 0.25);

    box.style.top = "";
    box.style.bottom = "";
    box.style.left = "";
    box.style.right = "";

    const basePad = 14;
    const corner = p.corner || "topLeft";
    if (corner === "topLeft") {
      box.style.top = `${basePad + oy}px`;
      box.style.left = `${basePad + ox}px`;
      box.style.transformOrigin = "top left";
    } else if (corner === "topRight") {
      box.style.top = `${basePad + oy}px`;
      box.style.right = `${basePad - ox}px`;
      box.style.transformOrigin = "top right";
    } else if (corner === "bottomLeft") {
      box.style.bottom = `${basePad - oy}px`;
      box.style.left = `${basePad + ox}px`;
      box.style.transformOrigin = "bottom left";
    } else {
      box.style.bottom = `${basePad - oy}px`;
      box.style.right = `${basePad - ox}px`;
      box.style.transformOrigin = "bottom right";
    }
    box.style.transform = `scale(${scale.toFixed(2)})`;

    const cpuVal = findSample("cpu-temperature")?.value ?? 62;
    const cpuLoadVal = findSample("cpu-load")?.value ?? 34;
    const gpuVal = findSample("gpu-temperature")?.value ?? 68;
    const gpuLoadVal = findSample("gpu-load")?.value ?? 87;
    const vramVal = findSample("gpu-vram-used")?.value ?? 5.4;
    const powerVal = (findSample("cpu-power")?.value ?? 58) + (findSample("gpu-power")?.value ?? 145);

    const items = [];
    if (p.showCpu) items.push(`CPU ${Math.round(cpuVal)}°C`);
    if (p.showCpuLoad) items.push(`CPU ${Math.round(cpuLoadVal)}%`);
    if (p.showGpu) items.push(`GPU ${Math.round(gpuVal)}°C`);
    if (p.showGpuLoad) items.push(`GPU ${Math.round(gpuLoadVal)}%`);
    if (p.showVram) items.push(`VRAM ${Number(vramVal).toFixed(1)}G`);
    if (p.showFps) items.push(`FPS 144`);
    if (p.showLow1Percent) items.push(`1% 112`);
    if (p.showLow01Percent) items.push(`0.1% 94`);
    if (p.showFrameTime) items.push(`6.9 ms`);
    if (p.showPower) items.push(`${Math.round(powerVal)}W`);

    const sep = p.layout === "vertical" ? "<br>" : p.layout === "minimal" ? " · " : "  |  ";
    let html = items.length ? items.join(sep) : "MorPulse HUD";
    if (p.showFrametimeGraph) {
      html += `<div style="margin-top:4px"><svg width="110" height="18" viewBox="0 0 110 18" fill="none"><polyline points="0,12 12,10 24,11 36,6 48,12 60,11 72,9 84,12 96,10 110,11" stroke="currentColor" stroke-width="1.5" opacity="0.85"/></svg></div>`;
    }
    box.innerHTML = html;
  }

  function pushOverlayUpdate(patch) {
    appState.overlayPreferences = { ...appState.overlayPreferences, ...patch };
    renderOverlayControls();
    postHost("updateOverlay", { preferences: appState.overlayPreferences });
  }

  function pushSettingsUpdate(patch) {
    appState.settings = { ...appState.settings, ...patch };
    postHost("updateSettings", { settings: appState.settings });
  }

  function bindHotkeyInput(inputEl, settingKey) {
    if (!inputEl) return;
    inputEl.addEventListener("click", () => {
      inputEl.classList.add("listening");
      inputEl.value = t("overlay.hotkeyListening");
    });

    inputEl.addEventListener("blur", () => {
      inputEl.classList.remove("listening");
      inputEl.value = appState.settings[settingKey] || "";
    });

    inputEl.addEventListener("keydown", (e) => {
      if (!inputEl.classList.contains("listening")) return;
      e.preventDefault();
      e.stopPropagation();

      if (e.key === "Escape") {
        inputEl.blur();
        return;
      }

      if (["Control", "Shift", "Alt", "Meta"].includes(e.key)) return;

      const parts = [];
      if (e.ctrlKey) parts.push("Ctrl");
      if (e.altKey) parts.push("Alt");
      if (e.shiftKey) parts.push("Shift");
      if (!parts.length) return;

      let keyName = e.key.length === 1 ? e.key.toUpperCase() : e.key;
      if (keyName === " ") keyName = "Space";
      parts.push(keyName);
      const combo = parts.join("+");

      inputEl.classList.remove("listening");
      inputEl.value = combo;
      pushSettingsUpdate({ [settingKey]: combo });
      if (settingKey === "overlayHotkey") {
        const badge = $("#overlay-hotkey-badge");
        if (badge) badge.textContent = combo;
      }
    });
  }

  // --- Sessions ---
  function renderRecordingStatus() {
    const rec = appState.recording || { isRecording: false, gameName: null, elapsedSeconds: 0 };
    const statusEl = $("#rec-status-text");
    const timerEl = $("#rec-timer");
    const btn = $("#btn-toggle-record");
    const autoChk = $("#chk-auto-record");

    if (autoChk) autoChk.checked = !!appState.settings.autoRecordSessions;
    if (timerEl) timerEl.textContent = fmtDuration(rec.elapsedSeconds);

    if (statusEl) {
      statusEl.classList.toggle("recording", !!rec.isRecording);
      statusEl.textContent = rec.isRecording
        ? `${t("sessions.recording")}${rec.gameName ? ` • ${rec.gameName}` : ""}`
        : t("sessions.idle");
    }

    if (btn) {
      btn.classList.toggle("btn-recording", !!rec.isRecording);
      const span = $("span[data-i18n]", btn);
      if (span) {
        span.textContent = rec.isRecording ? t("sessions.stopRecord") : t("sessions.startRecord");
      }
    }
  }

  function renderSessionsList() {
    const listEl = $("#sessions-list");
    if (!listEl) return;

    const sessions = (appState.sessions || []).slice(0, 25);
    listEl.innerHTML = "";

    if (!sessions.length) {
      const empty = document.createElement("div");
      empty.className = "muted-meta";
      empty.style.padding = "12px 6px";
      empty.textContent = t("sessions.noList");
      listEl.appendChild(empty);
      appState.selectedSessionId = null;
      return;
    }

    if (!appState.selectedSessionId || !sessions.some((s) => s.id === appState.selectedSessionId)) {
      appState.selectedSessionId = sessions[0].id;
    }

    for (const s of sessions) {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "session-item";
      if (s.id === appState.selectedSessionId) btn.classList.add("active");

      const title = document.createElement("div");
      title.style.fontWeight = "600";
      title.style.fontSize = "12px";
      title.textContent = s.gameName || "Session";

      const meta = document.createElement("div");
      meta.className = "muted-meta tabular";
      meta.style.fontSize = "11px";
      meta.textContent = `${fmtDate(s.startedAtUtc)} • ${fmtDuration(s.durationSeconds)} • ${Math.round(s.avgFps || 0)} FPS`;

      btn.append(title, meta);
      btn.addEventListener("click", () => {
        appState.selectedSessionId = s.id;
        renderSessionsList();
        renderSelectedSession();
      });
      listEl.appendChild(btn);
    }
  }

  function getSelectedSession() {
    return (appState.sessions || []).find((s) => s.id === appState.selectedSessionId) || null;
  }

  function renderSelectedSession() {
    const emptyEl = $("#session-empty");
    const detailEl = $("#session-detail");
    const s = getSelectedSession();

    if (!s) {
      emptyEl?.classList.remove("hidden");
      detailEl?.classList.add("hidden");
      return;
    }

    emptyEl?.classList.add("hidden");
    detailEl?.classList.remove("hidden");

    const titleEl = $("#sess-title");
    if (titleEl) titleEl.textContent = s.gameName || "--";
    const metaEl = $("#sess-meta");
    if (metaEl) metaEl.textContent = `${fmtDate(s.startedAtUtc)}  •  ${fmtDuration(s.durationSeconds)}`;

    const avgEl = $("#sess-avg-fps");
    if (avgEl) avgEl.textContent = s.avgFps > 0 ? fmtNum(s.avgFps, 1) : "--";
    const l1El = $("#sess-1low");
    if (l1El) l1El.textContent = s.low1PercentFps > 0 ? fmtNum(s.low1PercentFps, 1) : "--";
    const l01El = $("#sess-01low");
    if (l01El) l01El.textContent = s.low01PercentFps > 0 ? fmtNum(s.low01PercentFps, 1) : "--";
    const stEl = $("#sess-stutter");
    if (stEl) stEl.textContent = String(s.stutterCount ?? 0);
    const maxEl = $("#sess-max-temps");
    if (maxEl) {
      const c = s.maxCpuTemp != null ? `${Math.round(s.maxCpuTemp)}°` : "--°";
      const g = s.maxGpuTemp != null ? `${Math.round(s.maxGpuTemp)}°` : "--°";
      maxEl.textContent = `${c} / ${g}`;
    }

    if (appState.activeTab === "sessions") {
      requestAnimationFrame(drawSessionChart);
    }
  }

  function drawSessionChart() {
    const canvas = $("#session-chart");
    const s = getSelectedSession();
    if (!canvas || !s) return;

    const rect = canvas.getBoundingClientRect();
    if (rect.width < 10 || rect.height < 10) return;

    const dpr = window.devicePixelRatio || 1;
    const w = Math.floor(rect.width);
    const h = Math.floor(rect.height);
    if (canvas.width !== w * dpr || canvas.height !== h * dpr) {
      canvas.width = w * dpr;
      canvas.height = h * dpr;
    }

    const ctx = canvas.getContext("2d");
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, w, h);

    const timeline = s.timeline || [];
    if (timeline.length < 2) {
      ctx.fillStyle = "#64748B";
      ctx.font = "12px 'Segoe UI', sans-serif";
      ctx.textAlign = "center";
      ctx.textBaseline = "middle";
      ctx.fillText(t("sessions.noChart"), w / 2, h / 2);
      return;
    }

    const padL = 36;
    const padR = 36;
    const padT = 14;
    const padB = 22;
    const plotW = Math.max(10, w - padL - padR);
    const plotH = Math.max(10, h - padT - padB);

    const maxFps = Math.max(60, ...timeline.map((p) => p.fps || 0)) * 1.1;
    const toX = (i) => padL + (i / (timeline.length - 1)) * plotW;
    const toFpsY = (v) => padT + plotH * (1 - Math.max(0, Math.min(1, v / maxFps)));
    const toTempY = (v) => padT + plotH * (1 - Math.max(0, Math.min(1, (v - 20) / 85)));

    ctx.strokeStyle = "rgba(255, 255, 255, 0.06)";
    ctx.lineWidth = 1;
    for (let i = 0; i <= 3; i++) {
      const y = padT + (plotH * i) / 3;
      ctx.beginPath();
      ctx.moveTo(padL, y);
      ctx.lineTo(padL + plotW, y);
      ctx.stroke();
    }

    const drawLine = (getter, yFn, color) => {
      ctx.strokeStyle = color;
      ctx.lineWidth = 2;
      ctx.beginPath();
      let started = false;
      for (let i = 0; i < timeline.length; i++) {
        const v = getter(timeline[i]);
        if (typeof v !== "number" || !Number.isFinite(v) || v <= 0) {
          started = false;
          continue;
        }
        const x = toX(i);
        const y = yFn(v);
        if (!started) {
          ctx.moveTo(x, y);
          started = true;
        } else {
          ctx.lineTo(x, y);
        }
      }
      ctx.stroke();
    };

    drawLine((p) => p.fps, toFpsY, "#9D7CF4");
    drawLine((p) => p.cpuTemp, toTempY, "#34D399");
    drawLine((p) => p.gpuTemp, toTempY, "#38BDF8");
  }

  function exportSessionPngCard() {
    const s = getSelectedSession();
    if (!s) return;

    const w = 960;
    const h = 540;
    const off = document.createElement("canvas");
    off.width = w;
    off.height = h;
    const ctx = off.getContext("2d");

    ctx.fillStyle = "#080A0F";
    ctx.fillRect(0, 0, w, h);

    ctx.strokeStyle = "rgba(255, 255, 255, 0.12)";
    ctx.lineWidth = 1.5;
    ctx.strokeRect(20, 20, w - 40, h - 40);

    ctx.fillStyle = "#9D7CF4";
    ctx.font = "600 13px 'Segoe UI', sans-serif";
    ctx.fillText("MORPULSE v2.0  •  SESSION SCORECARD", 44, 56);

    ctx.fillStyle = "#F1F5F9";
    ctx.font = "700 28px 'Segoe UI', sans-serif";
    ctx.fillText(s.gameName || "Game Session", 44, 96);

    ctx.fillStyle = "#94A3B8";
    ctx.font = "14px 'Segoe UI', sans-serif";
    ctx.fillText(`${fmtDate(s.startedAtUtc)}   •   ${fmtDuration(s.durationSeconds)}`, 44, 122);

    const stats = [
      [t("sessions.avgFps"), s.avgFps > 0 ? fmtNum(s.avgFps, 1) : "--"],
      [t("sessions.onePctLow"), s.low1PercentFps > 0 ? fmtNum(s.low1PercentFps, 1) : "--"],
      [t("sessions.zeroOnePctLow"), s.low01PercentFps > 0 ? fmtNum(s.low01PercentFps, 1) : "--"],
      [t("sessions.stutter"), String(s.stutterCount ?? 0)],
      [t("sessions.maxTemps"), `${s.maxCpuTemp != null ? Math.round(s.maxCpuTemp) : "--"}° / ${s.maxGpuTemp != null ? Math.round(s.maxGpuTemp) : "--"}°`]
    ];

    const boxW = (w - 88 - 40) / 5;
    stats.forEach(([label, val], idx) => {
      const bx = 44 + idx * (boxW + 10);
      const by = 148;
      ctx.fillStyle = "#0E1118";
      ctx.fillRect(bx, by, boxW, 74);
      ctx.strokeStyle = "rgba(255, 255, 255, 0.08)";
      ctx.strokeRect(bx, by, boxW, 74);

      ctx.fillStyle = "#94A3B8";
      ctx.font = "12px 'Segoe UI', sans-serif";
      ctx.fillText(label, bx + 14, by + 26);

      ctx.fillStyle = "#F1F5F9";
      ctx.font = "700 20px 'Segoe UI', sans-serif";
      ctx.fillText(val, bx + 14, by + 56);
    });

    const timeline = s.timeline || [];
    if (timeline.length >= 2) {
      const gx = 44;
      const gy = 250;
      const gw = w - 88;
      const gh = 236;
      ctx.fillStyle = "#0E1118";
      ctx.fillRect(gx, gy, gw, gh);
      ctx.strokeStyle = "rgba(255, 255, 255, 0.08)";
      ctx.strokeRect(gx, gy, gw, gh);

      const maxFps = Math.max(60, ...timeline.map((p) => p.fps || 0)) * 1.1;
      const plot = (getter, yScale, color) => {
        ctx.strokeStyle = color;
        ctx.lineWidth = 2.5;
        ctx.beginPath();
        let started = false;
        timeline.forEach((p, i) => {
          const v = getter(p);
          if (typeof v !== "number" || !Number.isFinite(v) || v <= 0) {
            started = false;
            return;
          }
          const x = gx + 16 + (i / (timeline.length - 1)) * (gw - 32);
          const y = gy + 16 + (gh - 32) * (1 - yScale(v));
          if (!started) {
            ctx.moveTo(x, y);
            started = true;
          } else {
            ctx.lineTo(x, y);
          }
        });
        ctx.stroke();
      };

      plot((p) => p.fps, (v) => Math.max(0, Math.min(1, v / maxFps)), "#9D7CF4");
      plot((p) => p.cpuTemp, (v) => Math.max(0, Math.min(1, (v - 20) / 85)), "#34D399");
      plot((p) => p.gpuTemp, (v) => Math.max(0, Math.min(1, (v - 20) / 85)), "#38BDF8");
    }

    const dataUrl = off.toDataURL("image/png");
    postHost("exportSessionPng", { id: s.id, dataUrl });
  }

  // --- System & Power ---
  function renderReliefMessage() {
    const el = $("#relief-message");
    if (!el) return;
    if (appState.lastMemoryMessage) {
      el.textContent = lang() === "en"
        ? appState.lastMemoryMessage.messageEn || t("system.reliefHint")
        : appState.lastMemoryMessage.messageTr || t("system.reliefHint");
    } else {
      el.textContent = t("system.reliefHint");
    }
  }

  function renderPowerPlans() {
    const listEl = $("#power-plans-list");
    const selEl = $("#sel-gm-power");
    const plans = appState.powerPlans || [];

    if (listEl) {
      listEl.innerHTML = "";
      if (!plans.length) {
        const empty = document.createElement("div");
        empty.className = "muted-meta";
        empty.textContent = t("system.noPowerPlans");
        listEl.appendChild(empty);
      } else {
        for (const plan of plans) {
          const btn = document.createElement("button");
          btn.type = "button";
          btn.className = "power-plan-btn";
          if (plan.isActive) btn.classList.add("active");

          const name = document.createElement("span");
          name.textContent = plan.name;
          btn.appendChild(name);

          if (plan.isActive) {
            const badge = document.createElement("span");
            badge.className = "status-pill";
            badge.textContent = t("system.activePlan");
            btn.appendChild(badge);
          }

          btn.addEventListener("click", () => {
            postHost("selectPowerPlan", { guid: plan.guid });
          });
          listEl.appendChild(btn);
        }
      }
    }

    if (selEl) {
      const current = appState.settings.gameModeTargetPowerPlanGuid || "";
      selEl.innerHTML = "";
      for (const plan of plans) {
        const opt = document.createElement("option");
        opt.value = plan.guid;
        opt.textContent = plan.name;
        selEl.appendChild(opt);
      }
      if (current && plans.some((p) => p.guid === current)) {
        selEl.value = current;
      } else if (plans.length) {
        selEl.value = plans[0].guid;
      }
    }
  }

  function renderSystemSettings() {
    const s = appState.settings;
    const setCheck = (id, val) => { const el = $(id); if (el) el.checked = !!val; };
    const setVal = (id, val) => { const el = $(id); if (el && document.activeElement !== el) el.value = String(val); };

    setCheck("#chk-auto-ram", s.autoRamCleanEnabled);
    setVal("#num-auto-ram-pct", s.autoRamCleanThresholdPercent ?? 85);
    setVal("#num-auto-ram-gb", s.autoRamCleanMinStandbyGb ?? 2.0);

    setCheck("#chk-gm-overlay", s.gameModeAutoOverlay);
    setCheck("#chk-gm-power", s.gameModeAutoPowerPlan);
    setCheck("#chk-gm-ram", s.gameModeAutoRamClean);

    setCheck("#chk-thermal-alerts", s.thermalAlertsEnabled);
    setVal("#num-cpu-thresh", s.cpuThreshold ?? 85);
    setVal("#num-gpu-thresh", s.gpuThreshold ?? 80);
    setVal("#num-sustain-sec", s.thermalSustainSeconds ?? 5);

    renderPowerPlans();
    renderReliefMessage();
  }

  function renderProcesses() {
    const cpuBody = $("#proc-top-cpu tbody");
    const ramBody = $("#proc-top-ram tbody");
    const snap = appState.processes || { topCpu: [], topRam: [] };

    const fillTable = (tbody, rows, formatter) => {
      if (!tbody) return;
      tbody.innerHTML = "";
      if (!rows || !rows.length) {
        const tr = document.createElement("tr");
        const td = document.createElement("td");
        td.colSpan = 2;
        td.className = "muted-meta";
        td.textContent = t("system.noProcesses");
        tr.appendChild(td);
        tbody.appendChild(tr);
        return;
      }
      for (const r of rows) {
        const tr = document.createElement("tr");
        const nameTd = document.createElement("td");
        nameTd.textContent = r.name || "--";
        const valTd = document.createElement("td");
        valTd.className = "num";
        valTd.textContent = formatter(r);
        tr.append(nameTd, valTd);
        tbody.appendChild(tr);
      }
    };

    fillTable(cpuBody, snap.topCpu, (r) => `${(r.cpuPercent ?? 0).toFixed(1)} %`);
    fillTable(ramBody, snap.topRam, (r) => {
      const mb = r.ramMb ?? 0;
      return mb >= 1024 ? `${(mb / 1024).toFixed(2)} GiB` : `${Math.round(mb)} MiB`;
    });
  }

  // --- Host Message Receiver ---
  window.__morpulseReceive = (msg) => {
    if (!msg || typeof msg !== "object") return;
    const data = msg.payload ?? msg;

    switch (msg.type) {
      case "state": {
        if (data.settings) appState.settings = { ...DEFAULT_SETTINGS, ...data.settings };
        if (data.overlayPreferences) appState.overlayPreferences = { ...DEFAULT_OVERLAY, ...data.overlayPreferences };
        if (typeof data.overlayEnabled === "boolean") appState.overlayEnabled = data.overlayEnabled;
        if (typeof data.startupEnabled === "boolean") appState.startupEnabled = data.startupEnabled;
        if (typeof data.driverMissing === "boolean") appState.driverMissing = data.driverMissing;
        if (typeof data.readFailed === "boolean") appState.readFailed = data.readFailed;
        if (data.recording) appState.recording = data.recording;
        if (Array.isArray(data.powerPlans)) appState.powerPlans = data.powerPlans;
        if (Array.isArray(data.sessions)) appState.sessions = data.sessions;
        if (Array.isArray(data.history)) appState.history = data.history;

        applyI18n();
        renderSidebarControls();
        renderOverlayControls();
        renderRecordingStatus();
        renderSessionsList();
        renderSelectedSession();
        renderSystemSettings();
        renderCockpitTelemetry();
        break;
      }

      case "telemetry": {
        if (Array.isArray(data.samples)) appState.samples = data.samples;
        if (data.point) {
          appState.history.push(data.point);
          if (appState.history.length > 360) {
            appState.history.splice(0, appState.history.length - 360);
          }
        }
        if (data.ram) appState.ram = data.ram;
        if (typeof data.driverMissing === "boolean") appState.driverMissing = data.driverMissing;
        if (typeof data.readFailed === "boolean") appState.readFailed = data.readFailed;
        if (data.recording) appState.recording = data.recording;

        renderStatusPill();
        renderCockpitTelemetry();
        renderRecordingStatus();
        if (appState.activeTab === "overlay") renderOverlayPreview();
        break;
      }

      case "processes": {
        appState.processes = data || { topCpu: [], topRam: [] };
        renderProcesses();
        break;
      }

      case "memoryResult": {
        appState.lastMemoryMessage = data;
        renderReliefMessage();
        const msgText = lang() === "en" ? data?.messageEn : data?.messageTr;
        if (msgText) showToast(msgText, data?.success ? "info" : "warning");
        break;
      }

      case "toast": {
        showToast(msg.message, msg.level || "info");
        break;
      }

      case "hotkeyStatus": {
        if (msg.overlayOk === false) showToast(t("overlay.hotkeyOverlayFail"), "warning");
        if (msg.recordOk === false) showToast(t("overlay.hotkeyRecordFail"), "warning");
        break;
      }
    }
  };

  // --- Event Wiring ---
  function bindEvents() {
    for (const btn of $$(".nav-item")) {
      btn.addEventListener("click", () => switchTab(btn.dataset.tab));
    }

    $("#chk-startup")?.addEventListener("change", (e) => {
      postHost("setStartup", { enabled: !!e.target.checked });
    });

    $("#btn-lang")?.addEventListener("click", () => {
      const nextLang = lang() === "tr" ? "en" : "tr";
      pushSettingsUpdate({ language: nextLang });
      applyI18n();
    });

    $("#btn-driver")?.addEventListener("click", () => {
      postHost("installDriver");
    });

    $("#btn-reset-minmax")?.addEventListener("click", () => {
      postHost("resetMinMax");
    });

    for (const seg of $$(".seg-btn[data-range]")) {
      seg.addEventListener("click", () => {
        const range = Number(seg.dataset.range) || 60;
        appState.chartRangeSeconds = range;
        for (const s of $$(".seg-btn[data-range]")) {
          s.classList.toggle("active", s === seg);
        }
        drawTelemetryChart();
      });
    }

    $("#btn-quick-relief")?.addEventListener("click", () => {
      postHost("relieveMemory");
    });

    // Overlay events
    $("#btn-toggle-overlay")?.addEventListener("click", () => {
      postHost("toggleOverlay");
    });

    $("#ov-layout")?.addEventListener("change", (e) => {
      pushOverlayUpdate({ layout: e.target.value });
    });

    for (const chip of $$("#ov-metrics-group .metric-chip")) {
      chip.addEventListener("click", () => {
        const prop = OVERLAY_METRIC_MAP[chip.dataset.metric];
        if (!prop) return;
        pushOverlayUpdate({ [prop]: !appState.overlayPreferences[prop] });
      });
    }

    $("#ov-temp-warn")?.addEventListener("change", (e) => {
      pushOverlayUpdate({ temperatureWarnings: !!e.target.checked });
    });

    $("#btn-ov-defaults")?.addEventListener("click", () => {
      appState.overlayPreferences = { ...DEFAULT_OVERLAY };
      renderOverlayControls();
      postHost("updateOverlay", { preferences: appState.overlayPreferences });
    });

    $("#ov-corner")?.addEventListener("change", (e) => {
      pushOverlayUpdate({ corner: e.target.value });
    });

    $("#ov-size")?.addEventListener("input", (e) => {
      pushOverlayUpdate({ sizePercent: Number(e.target.value) || 100 });
    });

    $("#ov-offset-x")?.addEventListener("change", (e) => {
      pushOverlayUpdate({ offsetX: Number(e.target.value) || 0 });
    });

    $("#ov-offset-y")?.addEventListener("change", (e) => {
      pushOverlayUpdate({ offsetY: Number(e.target.value) || 0 });
    });

    $("#ov-opacity")?.addEventListener("input", (e) => {
      pushOverlayUpdate({ opacityPercent: Number(e.target.value) || 93 });
    });

    $("#ov-text-color")?.addEventListener("input", (e) => {
      pushOverlayUpdate({ textRgb: hexToRgbInt(e.target.value) });
    });

    $("#ov-bg-color")?.addEventListener("input", (e) => {
      pushOverlayUpdate({ backgroundRgb: hexToRgbInt(e.target.value) });
    });

    bindHotkeyInput($("#ov-hotkey"), "overlayHotkey");
    bindHotkeyInput($("#rec-hotkey"), "recordHotkey");

    // Sessions events
    $("#chk-auto-record")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ autoRecordSessions: !!e.target.checked });
    });

    $("#btn-toggle-record")?.addEventListener("click", () => {
      postHost("toggleRecord");
    });

    $("#btn-export-png")?.addEventListener("click", exportSessionPngCard);

    $("#btn-export-csv")?.addEventListener("click", () => {
      const s = getSelectedSession();
      if (s) postHost("exportSessionCsv", { id: s.id });
    });

    $("#btn-delete-session")?.addEventListener("click", () => {
      const s = getSelectedSession();
      if (s) postHost("deleteSession", { id: s.id });
    });

    // System & Power events
    $("#btn-relief-dial")?.addEventListener("click", (e) => {
      const btn = e.currentTarget;
      btn.classList.add("pulsing");
      setTimeout(() => btn.classList.remove("pulsing"), 220);
      postHost("relieveMemory");
    });

    $("#chk-auto-ram")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ autoRamCleanEnabled: !!e.target.checked });
    });

    $("#num-auto-ram-pct")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ autoRamCleanThresholdPercent: Number(e.target.value) || 85 });
    });

    $("#num-auto-ram-gb")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ autoRamCleanMinStandbyGb: Number(e.target.value) || 2.0 });
    });

    $("#chk-gm-overlay")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ gameModeAutoOverlay: !!e.target.checked });
    });

    $("#chk-gm-power")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ gameModeAutoPowerPlan: !!e.target.checked });
    });

    $("#sel-gm-power")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ gameModeTargetPowerPlanGuid: e.target.value || "" });
    });

    $("#chk-gm-ram")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ gameModeAutoRamClean: !!e.target.checked });
    });

    $("#chk-thermal-alerts")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ thermalAlertsEnabled: !!e.target.checked });
    });

    $("#num-cpu-thresh")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ cpuThreshold: Number(e.target.value) || 85 });
    });

    $("#num-gpu-thresh")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ gpuThreshold: Number(e.target.value) || 80 });
    });

    $("#num-sustain-sec")?.addEventListener("change", (e) => {
      pushSettingsUpdate({ thermalSustainSeconds: Number(e.target.value) || 5 });
    });

    setupTelemetryChartHover();

    window.addEventListener("resize", () => {
      if (appState.activeTab === "cockpit") drawTelemetryChart();
      if (appState.activeTab === "sessions") drawSessionChart();
    });
  }

  document.addEventListener("DOMContentLoaded", () => {
    bindEvents();
    applyI18n();
    renderOverlayControls();
    renderRecordingStatus();
    renderProcesses();
    postHost("ready");
  });
})();
