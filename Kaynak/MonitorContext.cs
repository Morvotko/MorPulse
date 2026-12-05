using System.Diagnostics;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace MorPulse;

internal sealed class MonitorContext : ApplicationContext
{
    private const int GameExitGraceMs = 5000;
    private static readonly TimeSpan AutoRamCleanCooldown = TimeSpan.FromMinutes(5);

    private readonly ContextMenuStrip menu = new();
    private readonly TemperatureIcon trayIcon;
    private readonly Timer timer = new();
    private readonly Timer overlayTimer = new() { Interval = 250 };
    private readonly Timer gameTimer = new() { Interval = 1000 };
    private readonly WindowsFormsSynchronizationContext dispatcher = new();
    private readonly object dispatchGate = new();
    private readonly int uiThreadId = Environment.CurrentManagedThreadId;

    private readonly HardwareReader hardware = new();
    private readonly MeasurementSession session = new();
    private readonly TelemetryHistory history = new(150);
    private readonly SessionRecorder sessionRecorder = new();
    private readonly ThermalAlertMonitor thermalAlerts = new();
    private readonly ProcessMonitor processMonitor = new();
    private readonly ForegroundGame foregroundGame = new();
    private readonly FrameRate frameRate = new();
    private readonly GlobalHotkey hotkey;

    private AppSettings settings;
    private OverlayPreferences overlayPreferences = OverlayPreferences.Load(OverlayPreferences.FilePath);
    private CockpitWindow? panel;
    private Task<HardwareSnapshot>? sampleTask;
    private Task<ProcessSnapshot>? processTask;

    private bool overlayEnabled;
    private bool autoOpenedOverlay;
    private Task? overlayCapture;
    private Task? overlayStop;
    private CancellationTokenSource? overlayCancellation;
    private GameOverlayWindow? overlay;

    private int activeGamePid;
    private string? activeGameName;
    private long gameMissingSinceMs;
    private string? savedPowerPlanGuid;
    private bool gameRamCleaned;
    private bool manualRecording;

    private Stopwatch? sampleClock;
    private long lastCompleteRead;
    private long reliefStarted;
    private long lastAutoRamCleanMs;
    private bool autoRamCleanInProgress;
    private bool requestCompleteRead;
    private bool driverMissing;
    private bool readFailed;
    private bool startupEnabled;
    private bool reopenOnNextRead;
    private bool exiting;
    private bool disposed;
    private int revision;

    public MonitorContext()
    {
        settings = AppSettings.Load(AppSettings.FilePath);

        menu.Items.Add("Kokpiti aç", null, (_, _) => ShowPanel());
        menu.Items.Add("Çıkış", null, (_, _) => RunSafeAsync(QuitAsync));
        trayIcon = new TemperatureIcon(menu);
        trayIcon.MouseClick += TrayClick;

        timer.Tick += (_, _) => RunSafeAsync(ReadAsync);
        overlayTimer.Tick += (_, _) => OnOverlayTick();
        gameTimer.Tick += (_, _) => OnGameTick();

        hotkey = new GlobalHotkey(settings.OverlayHotkey, settings.RecordHotkey);
        hotkey.OverlayPressed += () => RunSafeAsync(() => ToggleOverlayAsync(manual: true));
        hotkey.RecordPressed += ToggleManualRecording;

        SystemEvents.PowerModeChanged += PowerChanged;
        SystemEvents.SessionEnding += SessionEnding;

        ArmOverlayAndGameTimers();
        _ = LoadStartupStateAsync();
        ShowPanel();
    }

    private async Task LoadStartupStateAsync()
    {
        try
        {
            bool enabled = await Task.Run(WindowsStartup.IsEnabled);
            if (!exiting)
            {
                startupEnabled = enabled;
                PushFullState();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private bool IsEnglish => string.Equals(settings.Language, "en", StringComparison.OrdinalIgnoreCase);

    private bool ShouldCaptureFps =>
        (overlayEnabled && overlayPreferences.NeedsFpsCapture) ||
        sessionRecorder.IsRecording ||
        (settings.AutoRecordSessions && activeGamePid != 0);

    private bool NeedsGameMonitor =>
        settings.GameModeAutoOverlay ||
        settings.GameModeAutoPowerPlan ||
        settings.GameModeAutoRamClean ||
        settings.AutoRecordSessions ||
        activeGamePid != 0;

    private async void RunSafeAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }

    private void PostToUi(Action action)
    {
        lock (dispatchGate)
        {
            if (disposed || exiting)
                return;

            try
            {
                dispatcher.Post(_ =>
                {
                    if (!disposed && !exiting)
                        action();
                }, null);
            }
            catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException)
            {
                Debug.WriteLine(exception);
            }
        }
    }

    private void TrayClick(object? sender, MouseEventArgs args)
    {
        if (args.Button != MouseButtons.Left)
            return;

        if (panel?.Visible == true)
            panel.Hide();
        else
            ShowPanel();
    }

    public void RequestPanel() => PostToUi(ShowPanel);

    private void ShowPanel()
    {
        if (exiting)
            return;

        if (panel is null)
        {
            panel = new CockpitWindow();
            panel.Ready += OnPanelReady;
            panel.ActiveTabChanged += OnActiveTabChanged;
            panel.SettingsChanged += OnSettingsChanged;
            panel.OverlayPreferencesChanged += OnOverlayPreferencesChanged;
            panel.OverlayToggleRequested += () => RunSafeAsync(() => ToggleOverlayAsync(manual: true));
            panel.RecordToggleRequested += ToggleManualRecording;
            panel.ResetMinMaxRequested += ResetMeasurements;
            panel.RelieveMemoryRequested += () => RunSafeAsync(RelieveMemoryManualAsync);
            panel.PowerPlanSelected += OnPowerPlanSelected;
            panel.StartupChanged += OnStartupChanged;
            panel.DeleteSessionRequested += OnDeleteSessionRequested;
            panel.ExportSessionCsvRequested += OnExportSessionCsvRequested;
            panel.ExportSessionPngRequested += OnExportSessionPngRequested;
            panel.VisibleChanged += (_, _) =>
            {
                if (!panel.Visible && !exiting)
                    RenderTray();
                trayIcon.Visible = !panel.Visible && !exiting;
                ArmTimer();
            };
        }

        panel.WindowState = FormWindowState.Normal;
        panel.Show();
        panel.BringToFront();
        panel.Activate();
        PushFullState();
        PushTelemetry();
        requestCompleteRead = true;
        ArmTimer(immediate: true);
    }

    private void OnPanelReady()
    {
        PushFullState();
        PushTelemetry();
        panel?.PushHotkeyStatus(hotkey.IsOverlayRegistered, hotkey.IsRecordRegistered);
        if (string.Equals(panel?.ActiveTab, "system", StringComparison.OrdinalIgnoreCase))
            RunSafeAsync(SampleAndPushProcessesAsync);
    }

    private void OnActiveTabChanged(string tab)
    {
        if (string.Equals(tab, "system", StringComparison.OrdinalIgnoreCase))
        {
            PushFullState();
            RunSafeAsync(SampleAndPushProcessesAsync);
        }
    }

    private void OnSettingsChanged(AppSettings next)
    {
        AppSettings previous = settings;
        AppSettings normalized = next.Normalize();
        try
        {
            normalized.Save(AppSettings.FilePath);
            normalized.ToThresholdSettings().Save(ThresholdSettings.FilePath);
            settings = normalized;

            if (!string.Equals(previous.OverlayHotkey, normalized.OverlayHotkey, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(previous.RecordHotkey, normalized.RecordHotkey, StringComparison.OrdinalIgnoreCase))
            {
                (bool overlayOk, bool recordOk) = hotkey.UpdateHotkeys(normalized.OverlayHotkey, normalized.RecordHotkey);
                panel?.PushHotkeyStatus(overlayOk, recordOk);
            }

            RenderTray();
            ArmOverlayAndGameTimers();
            SyncFpsCapture();
            PushFullState();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
            panel?.PushToast(
                IsEnglish ? "Settings could not be saved." : "Ayarlar kaydedilemedi.",
                "warning");
        }
    }

    private void OnOverlayPreferencesChanged(OverlayPreferences next)
    {
        try
        {
            next.Save(OverlayPreferences.FilePath);
            overlayPreferences = next;
            SyncFpsCapture();
            if (overlayEnabled)
                UpdateOverlay();
            PushFullState();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
            panel?.PushToast(
                IsEnglish ? "Overlay settings could not be saved." : "Gösterge ayarları kaydedilemedi.",
                "warning");
        }
    }

    private void ResetMeasurements()
    {
        revision++;
        session.Reset();
        history.Clear();
        requestCompleteRead = true;
        PushFullState();
        PushTelemetry();
        ArmTimer(immediate: true);
    }

    private async Task RelieveMemoryManualAsync()
    {
        reliefStarted = Stopwatch.GetTimestamp();
        MemoryReliefResult result = await Task.Run(WindowsMemory.RelieveMemoryDetailed);
        if (exiting)
            return;

        panel?.PushMemoryResult(result);
        requestCompleteRead = true;
        ArmTimer(immediate: true);
    }

    private void OnPowerPlanSelected(string guid)
    {
        if (!PowerPlanManager.SetActivePlan(guid))
        {
            panel?.PushToast(
                IsEnglish ? "Power plan could not be changed." : "Güç planı değiştirilemedi.",
                "warning");
        }
        PushFullState();
    }

    private async void OnStartupChanged(bool enabled)
    {
        try
        {
            await Task.Run(() => WindowsStartup.SetEnabled(enabled));
            if (!exiting)
                startupEnabled = enabled;
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            panel?.PushToast(
                IsEnglish ? "Startup setting could not be updated." : "Başlangıç ayarı güncellenemedi.",
                "warning");
        }
        if (!exiting)
            PushFullState();
    }

    private void OnDeleteSessionRequested(string id)
    {
        SessionStore.Delete(id);
        PushFullState();
    }

    private void OnExportSessionCsvRequested(string id)
    {
        GameSessionReport? report = SessionStore.Load()
            .FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal));
        if (report is null || panel is null)
            return;

        if (panel.SaveSessionCsv(report))
        {
            panel.PushToast(
                IsEnglish ? "Session exported as CSV." : "Oturum CSV olarak dışa aktarıldı.",
                "success");
        }
    }

    private void OnExportSessionPngRequested(string id, string dataUrl)
    {
        if (panel is null)
            return;

        GameSessionReport? report = SessionStore.Load()
            .FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal));
        string defaultName = report is not null
            ? $"{report.GameName}-{report.StartedAtUtc.ToLocalTime():yyyyMMdd-HHmm}.png"
            : "morpulse-oturum.png";

        if (panel.SaveSessionPng(defaultName, dataUrl))
        {
            panel.PushToast(
                IsEnglish ? "Scorecard exported as PNG." : "Karne PNG olarak dışa aktarıldı.",
                "success");
        }
    }

    private void ToggleManualRecording()
    {
        if (exiting)
            return;

        if (sessionRecorder.IsRecording)
        {
            manualRecording = false;
            GameSessionReport? report = sessionRecorder.Stop(forceSave: true);
            if (report is not null)
            {
                SessionStore.Add(report);
                panel?.PushToast(
                    IsEnglish ? $"Session saved: {report.GameName}" : $"Oturum kaydedildi: {report.GameName}",
                    "success");
            }
            else
            {
                panel?.PushToast(
                    IsEnglish ? "Recording stopped (too short to save)." : "Kayıt durduruldu (kaydetmek için çok kısa).",
                    "info");
            }
        }
        else
        {
            string gameName = activeGameName
                ?? TryGetForegroundProcessName()
                ?? (IsEnglish ? "Manual Session" : "Manuel Oturum");
            manualRecording = true;
            sessionRecorder.Start(gameName, manual: true);
            panel?.PushToast(
                IsEnglish ? $"Recording started: {gameName}" : $"Kayıt başladı: {gameName}",
                "info");
        }

        SyncFpsCapture();
        ArmOverlayAndGameTimers();
        PushFullState();
    }

    private void PowerChanged(object sender, PowerModeChangedEventArgs args)
    {
        PostToUi(() =>
        {
            if (args.Mode == PowerModes.Resume)
            {
                reopenOnNextRead = true;
                revision++;
                session.Accept([]);
                RenderTray();
                PushTelemetry();
                ArmTimer(immediate: true);
            }
            else if (args.Mode == PowerModes.StatusChange)
            {
                ArmTimer();
            }
        });
    }

    private void SessionEnding(object sender, SessionEndingEventArgs args)
    {
        if (Environment.CurrentManagedThreadId == uiThreadId)
        {
            if (!disposed && !exiting)
                RunSafeAsync(QuitAsync);
        }
        else
        {
            PostToUi(() => RunSafeAsync(QuitAsync));
        }
    }

    private async Task ToggleOverlayAsync(bool manual)
    {
        if (exiting)
            return;

        try
        {
            if (overlayEnabled)
            {
                autoOpenedOverlay = false;
                await StopOverlayAsync();
                PushFullState();
                return;
            }

            if (overlayStop is not null)
                return;

            autoOpenedOverlay = !manual;
            overlayEnabled = true;
            SyncFpsCapture();
            ArmOverlayAndGameTimers();
            PushFullState();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            overlayEnabled = false;
            autoOpenedOverlay = false;
            overlay?.Hide();
            ArmOverlayAndGameTimers();
            if (!exiting)
            {
                panel?.PushToast(
                    IsEnglish ? "Game overlay could not be toggled." : "Oyun göstergesi değiştirilemedi.",
                    "warning");
                PushFullState();
            }
        }
    }

    private void SyncFpsCapture()
    {
        if (exiting)
            return;

        if (ShouldCaptureFps)
            StartFpsCapture();
        else
            RunSafeAsync(StopFpsCaptureAsync);
    }

    private void StartFpsCapture()
    {
        if (overlayCapture is not null || overlayStop is not null)
            return;

        overlayCancellation = new CancellationTokenSource();
        frameRate.SelectProcess(activeGamePid);
        CancellationToken token = overlayCancellation.Token;
        overlayCapture = Task.Run(() => PresentMonCapture.RunAsync(frameRate, token));
    }

    private void OnOverlayTick()
    {
        if (exiting)
            return;

        EvaluateForegroundGame();

        if (overlayEnabled)
            UpdateOverlay();
    }

    private void OnGameTick()
    {
        if (exiting || overlayTimer.Enabled)
            return;

        EvaluateForegroundGame();
    }

    private void EvaluateForegroundGame()
    {
        GameTarget? target = foregroundGame.Current();
        if (target is GameTarget game)
        {
            if (activeGamePid == 0)
            {
                StartGameSession(game);
            }
            else if (game.ProcessId == activeGamePid)
            {
                gameMissingSinceMs = 0;
            }
            else if (IsProcessExited(activeGamePid))
            {
                RunSafeAsync(() => EndGameSessionAndStartAsync(game));
                return;
            }
            else
            {
                HandleMissingGameTick();
            }
        }
        else if (activeGamePid != 0)
        {
            HandleMissingGameTick();
        }

        if (activeGamePid != 0 &&
            settings.AutoRecordSessions &&
            !sessionRecorder.IsRecording &&
            !manualRecording)
        {
            frameRate.SelectProcess(activeGamePid);
            if (frameRate.CurrentMetrics() is FrameMetrics)
            {
                sessionRecorder.Start(activeGameName ?? "Oyun", manual: false);
                ArmOverlayAndGameTimers();
                PushFullState();
            }
        }
    }

    private void HandleMissingGameTick()
    {
        long nowMs = Environment.TickCount64;
        if (gameMissingSinceMs == 0)
            gameMissingSinceMs = nowMs;

        if (nowMs - gameMissingSinceMs >= GameExitGraceMs)
            RunSafeAsync(EndGameSessionAsync);
    }

    private void StartGameSession(GameTarget game)
    {
        activeGamePid = game.ProcessId;
        activeGameName = TryGetProcessName(game.ProcessId) ?? "Oyun";
        gameMissingSinceMs = 0;
        gameRamCleaned = false;

        if (settings.GameModeAutoOverlay && !overlayEnabled)
            RunSafeAsync(() => ToggleOverlayAsync(manual: false));

        if (settings.GameModeAutoPowerPlan && !string.IsNullOrWhiteSpace(settings.GameModeTargetPowerPlanGuid))
        {
            savedPowerPlanGuid ??= PowerPlanManager.GetActivePlanGuid();
            PowerPlanManager.SetActivePlan(settings.GameModeTargetPowerPlanGuid);
        }

        if (settings.GameModeAutoRamClean && !gameRamCleaned)
        {
            gameRamCleaned = true;
            _ = Task.Run(WindowsMemory.RelieveMemoryDetailed);
        }

        SyncFpsCapture();
        if (ShouldCaptureFps)
            frameRate.SelectProcess(activeGamePid);
        ArmOverlayAndGameTimers();
    }

    private async Task EndGameSessionAndStartAsync(GameTarget nextGame)
    {
        await EndGameSessionAsync();
        if (!exiting)
            StartGameSession(nextGame);
    }

    private async Task EndGameSessionAsync()
    {
        if (activeGamePid == 0)
            return;

        activeGamePid = 0;
        activeGameName = null;
        gameMissingSinceMs = 0;
        gameRamCleaned = false;

        if (savedPowerPlanGuid is not null)
        {
            PowerPlanManager.SetActivePlan(savedPowerPlanGuid);
            savedPowerPlanGuid = null;
        }

        if (sessionRecorder.IsRecording && !manualRecording)
        {
            GameSessionReport? report = sessionRecorder.Stop(forceSave: false);
            if (report is not null)
                SessionStore.Add(report);
            PushFullState();
        }

        if (autoOpenedOverlay)
        {
            autoOpenedOverlay = false;
            await StopOverlayAsync();
            PushFullState();
        }
        else
        {
            SyncFpsCapture();
        }

        ArmOverlayAndGameTimers();
    }

    private void UpdateOverlay()
    {
        if (!overlayEnabled)
            return;

        if (ShouldCaptureFps && overlayStop is null && overlayCapture is { IsCompleted: true })
        {
            RunSafeAsync(StopOverlayAsync);
            return;
        }

        GameTarget? target = overlayPreferences.MetricCount == 0 ? null : foregroundGame.Current();
        if (target is not GameTarget game)
        {
            if (!sessionRecorder.IsRecording && !(settings.AutoRecordSessions && activeGamePid != 0))
                frameRate.SelectProcess(0);
            HideOverlay();
            return;
        }

        int? fps = null;
        int? low1 = null;
        int? low01 = null;
        double? frameTimeMs = null;
        double[]? recentFrameTimesMs = null;

        if (overlayPreferences.NeedsFpsCapture)
        {
            frameRate.SelectProcess(game.ProcessId);
            if (frameRate.CurrentMetrics() is not FrameMetrics metrics)
            {
                HideOverlay();
                return;
            }

            fps = overlayPreferences.ShowFps ? (int)Math.Round(Math.Min(metrics.Fps, 9999)) : null;
            low1 = overlayPreferences.ShowLow1Percent ? (int)Math.Round(Math.Min(metrics.Low1PercentFps, 9999)) : null;
            low01 = overlayPreferences.ShowLow1Percent ? (int)Math.Round(Math.Min(metrics.Low01PercentFps, 9999)) : null;
            frameTimeMs = overlayPreferences.ShowFrameTime ? Math.Min(metrics.FrameTimeMs, 999.9) : null;
            recentFrameTimesMs = overlayPreferences.ShowFrameTime ? metrics.RecentFrameTimesMs : null;
        }

        overlay ??= new GameOverlayWindow();
        bool wasVisible = overlay.Visible;

        var overlaySnapshot = new OverlaySnapshot(
            CpuTemp: overlayPreferences.ShowCpu ? session.Get(Metrics.CpuTemperature)?.Value : null,
            CpuLoad: overlayPreferences.ShowCpu ? session.Get(Metrics.CpuLoad)?.Value : null,
            CpuPower: overlayPreferences.ShowCpu ? session.Get(Metrics.CpuPower)?.Value : null,
            GpuTemp: overlayPreferences.ShowGpu ? session.Get(Metrics.GpuTemperature)?.Value : null,
            GpuLoad: overlayPreferences.ShowGpu ? session.Get(Metrics.GpuLoad)?.Value : null,
            GpuPower: overlayPreferences.ShowGpu ? session.Get(Metrics.GpuPower)?.Value : null,
            GpuVramUsed: overlayPreferences.ShowGpu ? session.Get(Metrics.GpuVramUsed)?.Value : null,
            GpuVramTotal: overlayPreferences.ShowGpu ? session.Get(Metrics.GpuVramTotal)?.Value : null,
            Fps: fps,
            Low1Percent: low1,
            Low01Percent: low01,
            FrameTimeMs: frameTimeMs,
            RecentFrameTimesMs: recentFrameTimesMs);

        overlay.Display(game, overlaySnapshot, settings.ToThresholdSettings(), overlayPreferences);
        if (!wasVisible)
            ArmTimer(immediate: true);
    }

    private void HideOverlay()
    {
        if (overlay?.Visible == true)
        {
            overlay.Hide();
            ArmTimer();
        }
    }

    private Task StopFpsCaptureAsync()
    {
        if (overlayStop is not null)
            return overlayStop;

        if (overlayCapture is null || overlayCancellation is null)
        {
            frameRate.SelectProcess(0);
            return Task.CompletedTask;
        }

        return BeginCaptureStop();
    }

    private Task StopOverlayAsync()
    {
        overlayEnabled = false;
        overlay?.Hide();
        ArmOverlayAndGameTimers();

        if (ShouldCaptureFps)
        {
            if (!exiting)
                ArmTimer();
            return Task.CompletedTask;
        }

        if (overlayStop is not null)
            return overlayStop;

        if (overlayCapture is null || overlayCancellation is null)
        {
            frameRate.SelectProcess(0);
            if (!exiting)
                ArmTimer();
            return Task.CompletedTask;
        }

        return BeginCaptureStop();
    }

    private Task BeginCaptureStop()
    {
        CancellationTokenSource cancellation = overlayCancellation!;
        Task capture = overlayCapture!;
        cancellation.Cancel();
        overlayStop = CompleteCaptureStopAsync(capture, cancellation);
        return overlayStop;
    }

    private async Task CompleteCaptureStopAsync(Task capture, CancellationTokenSource cancellation)
    {
        // Even an already completed capture must clear the stop state after it has been assigned.
        await Task.Yield();
        string? errorMessage = null;
        try
        {
            await capture;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            errorMessage = IsEnglish ? "FPS capture failed to start or stopped." : "FPS ölçümü başlatılamadı veya durdu.";
        }
        finally
        {
            cancellation.Dispose();
            overlayCancellation = null;
            overlayCapture = null;
            overlayStop = null;
            frameRate.SelectProcess(0);
            if (!exiting)
            {
                if (errorMessage is not null)
                    panel?.PushToast(errorMessage, "warning");

                if (ShouldCaptureFps)
                    StartFpsCapture();
                else
                    ArmTimer();
            }
        }
    }

    private void ArmOverlayAndGameTimers()
    {
        if (exiting)
            return;

        if (overlayEnabled || sessionRecorder.IsRecording)
        {
            if (!overlayTimer.Enabled)
                overlayTimer.Start();
            if (gameTimer.Enabled)
                gameTimer.Stop();
        }
        else if (NeedsGameMonitor)
        {
            if (overlayTimer.Enabled)
                overlayTimer.Stop();
            if (!gameTimer.Enabled)
                gameTimer.Start();
        }
        else
        {
            if (overlayTimer.Enabled)
                overlayTimer.Stop();
            if (gameTimer.Enabled)
                gameTimer.Stop();
        }
    }

    private void ArmTimer(bool immediate = false)
    {
        if (exiting || sampleTask is not null)
            return;

        int interval = panel?.Visible == true || overlay?.Visible == true || sessionRecorder.IsRecording ? 2000
            : SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online ? 5000 : 10000;
        int elapsed = (int)Math.Min(interval, sampleClock?.ElapsedMilliseconds ?? 0);
        timer.Stop();
        timer.Interval = immediate ? 1 : Math.Max(1, interval - elapsed);
        timer.Start();
    }

    private async Task ReadAsync()
    {
        timer.Stop();
        if (exiting || sampleTask is not null)
            return;

        bool reopen = reopenOnNextRead;
        reopenOnNextRead = false;
        bool reliefActive = reliefStarted != 0 && Stopwatch.GetElapsedTime(reliefStarted) < TimeSpan.FromMinutes(1);
        bool primaryOnly = (overlay?.Visible == true || reliefActive) && !reopen && !requestCompleteRead && lastCompleteRead != 0 &&
            Stopwatch.GetElapsedTime(lastCompleteRead) < TimeSpan.FromSeconds(reliefActive ? 15 : 8);
        requestCompleteRead = false;
        int readRevision = revision;
        sampleClock ??= new Stopwatch();
        sampleClock.Restart();
        sampleTask = Task.Run(() =>
        {
            if (reopen)
                hardware.Dispose();

            return hardware.Read(primaryOnly);
        });

        try
        {
            HardwareSnapshot snapshot = await sampleTask;
            if (!exiting && readRevision == revision)
            {
                session.Accept(snapshot.Samples, complete: !primaryOnly);
                driverMissing = snapshot.DriverMissing;
                readFailed = snapshot.ReadFailed || (primaryOnly && readFailed);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            if (!exiting && readRevision == revision)
            {
                if (primaryOnly)
                    session.MarkPrimaryUnavailable();
                else
                    session.Accept([]);
                readFailed = true;
                reopenOnNextRead = true;
            }
        }
        finally
        {
            sampleTask = null;
            if (!primaryOnly)
                lastCompleteRead = Stopwatch.GetTimestamp();

            if (!exiting)
            {
                TelemetryPoint? point = null;
                if (readRevision == revision)
                {
                    point = RecordTelemetryPoint();
                    EvaluateThermalAlerts(point);

                    if (!primaryOnly)
                        TryTriggerAutoRamClean();
                }

                if (panel?.Visible != true)
                    RenderTray();

                PushTelemetry(point);

                if (panel?.Visible == true &&
                    string.Equals(panel.ActiveTab, "system", StringComparison.OrdinalIgnoreCase))
                {
                    RunSafeAsync(SampleAndPushProcessesAsync);
                }

                ArmTimer(immediate: readRevision != revision || requestCompleteRead);
            }
        }
    }

    private TelemetryPoint RecordTelemetryPoint()
    {
        float? cpuTemp = session.Get(Metrics.CpuTemperature)?.Value;
        float? cpuLoad = session.Get(Metrics.CpuLoad)?.Value;
        float? cpuPower = session.Get(Metrics.CpuPower)?.Value;
        float? cpuClock = session.Get(Metrics.CpuClock)?.Value;
        float? gpuTemp = session.Get(Metrics.GpuTemperature)?.Value;
        float? gpuLoad = session.Get(Metrics.GpuLoad)?.Value;
        float? gpuPower = session.Get(Metrics.GpuPower)?.Value;
        float? gpuClock = session.Get(Metrics.GpuClock)?.Value;
        float? gpuVramUsed = session.Get(Metrics.GpuVramUsed)?.Value;
        float? ramLoad = session.Get(Metrics.RamLoad)?.Value;
        float? ramStandby = session.Get(Metrics.RamStandby)?.Value;

        var point = new TelemetryPoint(
            TimestampMs: DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            CpuTemp: cpuTemp,
            CpuLoad: cpuLoad,
            CpuPower: cpuPower,
            CpuClock: cpuClock,
            GpuTemp: gpuTemp,
            GpuLoad: gpuLoad,
            GpuPower: gpuPower,
            GpuClock: gpuClock,
            GpuVramUsed: gpuVramUsed,
            RamLoad: ramLoad,
            RamStandbyGiB: ramStandby);

        history.Add(point);

        if (sessionRecorder.IsRecording)
        {
            FrameMetrics? fpsMetrics = frameRate.CurrentMetrics();
            sessionRecorder.RecordSample(fpsMetrics, cpuTemp, gpuTemp, cpuPower, gpuPower);
        }

        return point;
    }

    private void EvaluateThermalAlerts(TelemetryPoint point)
    {
        IReadOnlyList<ThermalAlert> alerts = thermalAlerts.Evaluate(
            point.CpuTemp,
            point.GpuTemp,
            settings.CpuThreshold,
            settings.GpuThreshold,
            Environment.TickCount64,
            settings.ThermalAlertsEnabled,
            settings.ThermalSustainSeconds);

        foreach (ThermalAlert alert in alerts)
        {
            string title = IsEnglish ? "MorPulse Thermal Alert" : "MorPulse Sıcaklık Uyarısı";
            string message = IsEnglish
                ? $"{alert.Component} temperature reached {alert.Temperature:0.#}°C (Threshold: {alert.Threshold}°C)."
                : $"{alert.Component} sıcaklığı {alert.Temperature:0.#}°C değerine ulaştı (Eşik: {alert.Threshold}°C).";

            trayIcon.ShowAlert(title, message);
            panel?.PushToast(message, "warning");
        }
    }

    private void TryTriggerAutoRamClean()
    {
        if (!settings.AutoRamCleanEnabled || autoRamCleanInProgress)
            return;

        long nowMs = Environment.TickCount64;
        if (lastAutoRamCleanMs != 0 && nowMs - lastAutoRamCleanMs < (long)AutoRamCleanCooldown.TotalMilliseconds)
            return;

        RamBreakdown ram = WindowsMemory.GetBreakdown();
        if (ram.LoadPercent < settings.AutoRamCleanThresholdPercent ||
            ram.StandbyGiB < settings.AutoRamCleanMinStandbyGb)
        {
            return;
        }

        lastAutoRamCleanMs = nowMs;
        autoRamCleanInProgress = true;
        RunSafeAsync(RunAutoRamCleanAsync);
    }

    private async Task RunAutoRamCleanAsync()
    {
        try
        {
            MemoryReliefResult result = await Task.Run(WindowsMemory.RelieveMemoryDetailed);
            if (!exiting && result.Success && (result.StandbyFreedBytes > 0 || result.CombinedBytes > 0))
            {
                panel?.PushToast(IsEnglish ? result.MessageEn : result.MessageTr, "info");
                requestCompleteRead = true;
                ArmTimer(immediate: true);
            }
        }
        finally
        {
            autoRamCleanInProgress = false;
        }
    }

    private async Task SampleAndPushProcessesAsync()
    {
        if (exiting || processTask is not null)
            return;

        processTask = Task.Run(processMonitor.Sample);
        try
        {
            ProcessSnapshot snapshot = await processTask;
            if (!exiting && panel?.Visible == true &&
                string.Equals(panel.ActiveTab, "system", StringComparison.OrdinalIgnoreCase))
            {
                panel.PushProcesses(snapshot);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
        finally
        {
            processTask = null;
        }
    }

    private void RenderTray()
    {
        trayIcon.Update(session, settings.ToThresholdSettings());
    }

    private void PushFullState()
    {
        if (panel is null || exiting)
            return;

        panel.PushState(new
        {
            settings,
            overlayPreferences,
            overlayEnabled,
            startupEnabled,
            driverMissing,
            readFailed,
            recording = GetRecordingState(),
            powerPlans = PowerPlanManager.ListPlans(),
            sessions = SessionStore.Load(),
            history = history.GetRecent(150)
        });
    }

    private void PushTelemetry(TelemetryPoint? point = null)
    {
        if (panel?.Visible != true || exiting)
            return;

        var samplesPayload = session.Rows.Select(m => new
        {
            key = m.Sample.Key,
            componentKey = m.Sample.ComponentKey,
            component = m.Sample.Component,
            label = m.Sample.Label,
            unit = m.Sample.Unit,
            value = m.Sample.Value,
            minimum = m.Minimum,
            maximum = m.Maximum,
            source = m.Sample.Source,
            capacity = m.Sample.Capacity
        }).ToArray();

        panel.PushTelemetry(new
        {
            samples = samplesPayload,
            point,
            ram = WindowsMemory.GetBreakdown(),
            driverMissing,
            readFailed,
            recording = GetRecordingState()
        });
    }

    private object GetRecordingState() => new
    {
        isRecording = sessionRecorder.IsRecording,
        gameName = sessionRecorder.CurrentGameName,
        elapsedSeconds = sessionRecorder.ElapsedSeconds
    };

    private string? TryGetForegroundProcessName()
    {
        GameTarget? target = foregroundGame.Current();
        return target is GameTarget game ? TryGetProcessName(game.ProcessId) : null;
    }

    private static string? TryGetProcessName(int processId)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsProcessExited(int processId)
    {
        try
        {
            using Process process = Process.GetProcessById(processId);
            return process.HasExited;
        }
        catch
        {
            return true;
        }
    }

    private async Task QuitAsync()
    {
        if (exiting)
            return;

        exiting = true;
        timer.Stop();
        overlayTimer.Stop();
        gameTimer.Stop();
        panel?.Hide();

        if (savedPowerPlanGuid is not null)
        {
            PowerPlanManager.SetActivePlan(savedPowerPlanGuid);
            savedPowerPlanGuid = null;
        }

        if (sessionRecorder.IsRecording)
        {
            GameSessionReport? report = sessionRecorder.Stop(forceSave: false);
            if (report is not null)
                SessionStore.Add(report);
        }

        autoOpenedOverlay = false;
        overlayEnabled = false;
        overlay?.Hide();
        if (overlayStop is not null)
        {
            await overlayStop;
        }
        else if (overlayCapture is not null && overlayCancellation is not null)
        {
            await BeginCaptureStop();
        }

        if (sampleTask is not null)
        {
            try
            {
                await sampleTask;
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
            }
        }

        await Task.Run(hardware.Dispose);
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (dispatchGate)
            {
                if (disposed)
                {
                    base.Dispose(disposing);
                    return;
                }

                disposed = true;
                exiting = true;
                dispatcher.Dispose();
            }

            SystemEvents.PowerModeChanged -= PowerChanged;
            SystemEvents.SessionEnding -= SessionEnding;
            hotkey.Dispose();
            timer.Dispose();
            overlayTimer.Dispose();
            gameTimer.Dispose();
            try
            {
                overlayCancellation?.Cancel();
            }
            catch (ObjectDisposedException) { }

            overlay?.Dispose();
            trayIcon.Dispose();
            menu.Dispose();
            panel?.Dispose();

            Task<HardwareSnapshot>? pendingSample = sampleTask;
            if (pendingSample is null || pendingSample.IsCompleted)
            {
                hardware.Dispose();
            }
            else
            {
                try
                {
                    if (pendingSample.Wait(TimeSpan.FromSeconds(2)))
                        hardware.Dispose();
                    else
                        _ = pendingSample.ContinueWith(_ => hardware.Dispose(), TaskScheduler.Default);
                }
                catch (Exception exception)
                {
                    Debug.WriteLine(exception);
                    hardware.Dispose();
                }
            }
        }

        base.Dispose(disposing);
    }
}
