using System.Diagnostics;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

namespace MorPulse;

internal sealed class MonitorContext : ApplicationContext
{
    private readonly ContextMenuStrip menu = new();
    private readonly TemperatureIcon trayIcon;
    private readonly Timer timer = new();
    private readonly Timer overlayTimer = new() { Interval = 250 };
    private readonly WindowsFormsSynchronizationContext dispatcher = new();
    private readonly object dispatchGate = new();
    private readonly int uiThreadId = Environment.CurrentManagedThreadId;
    private readonly HardwareReader hardware = new();
    private readonly MeasurementSession session = new();
    private readonly string settingsPath = ThresholdSettings.FilePath;
    private readonly ForegroundGame foregroundGame = new();
    private readonly FrameRate frameRate = new();
    private readonly GlobalHotkey hotkey;
    private ThresholdSettings settings;
    private OverlayPreferences overlayPreferences = OverlayPreferences.Load(OverlayPreferences.FilePath);
    private MonitorWindow? panel;
    private Task<HardwareSnapshot>? sampleTask;
    private bool overlayEnabled;
    private Task? overlayCapture;
    private Task? overlayStop;
    private CancellationTokenSource? overlayCancellation;
    private GameOverlayWindow? overlay;
    private Stopwatch? sampleClock;
    private long lastCompleteRead;
    private long reliefStarted;
    private bool requestCompleteRead;
    private bool driverMissing;
    private bool readFailed;
    private bool reopenOnNextRead;
    private bool exiting;
    private bool disposed;
    private int revision;

    public MonitorContext()
    {
        settings = ThresholdSettings.Load(settingsPath);
        menu.Items.Add("Ölçümleri aç", null, (_, _) => ShowPanel());
        menu.Items.Add("Çıkış", null, (_, _) => RunSafeAsync(QuitAsync));
        trayIcon = new TemperatureIcon(menu);
        trayIcon.MouseClick += TrayClick;
        timer.Tick += (_, _) => RunSafeAsync(ReadAsync);
        overlayTimer.Tick += (_, _) => UpdateOverlay();
        hotkey = new GlobalHotkey();
        hotkey.Pressed += () => RunSafeAsync(ToggleOverlayAsync);
        SystemEvents.PowerModeChanged += PowerChanged;
        SystemEvents.SessionEnding += SessionEnding;
        ShowPanel();
    }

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
            panel = new MonitorWindow(overlayPreferences);
            panel.ResetRequested += ResetMeasurements;
            panel.SettingsRequested += EditThresholds;
            panel.OverlayRequested += () => RunSafeAsync(ToggleOverlayAsync);
            panel.OverlayPreferencesRequested += ApplyOverlayPreferences;
            panel.DashboardShown += RenderPanel;
            panel.ReliefRequested += () => reliefStarted = Stopwatch.GetTimestamp();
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
        RenderPanel();
        requestCompleteRead = true;
        ArmTimer(immediate: true);
    }

    private void ResetMeasurements()
    {
        revision++;
        session.Reset();
        requestCompleteRead = true;
        RenderPanel();
        ArmTimer(immediate: true);
    }

    private void EditThresholds()
    {
        if (panel is null)
            return;

        using var dialog = new ThresholdDialog(settings, settingsPath);
        if (dialog.ShowDialog(panel) == DialogResult.OK)
        {
            settings = dialog.Settings;
            RenderTray();
            RenderPanel();
        }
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
                RenderPanel();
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

    private async Task ToggleOverlayAsync()
    {
        if (exiting)
            return;

        try
        {
            if (overlayEnabled)
            {
                await StopOverlayAsync();
                return;
            }

            if (overlayStop is not null)
                return;

            overlayEnabled = true;
            if (overlayPreferences.NeedsFpsCapture)
                StartFpsCapture();
            panel?.SetOverlayState(enabled: true);
            overlayTimer.Start();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            overlayEnabled = false;
            overlayTimer.Stop();
            overlay?.Hide();
            if (!exiting)
                panel?.SetOverlayState(enabled: false, message: "Oyun göstergesi değiştirilemedi.");
        }
    }

    private void StartFpsCapture()
    {
        if (overlayCapture is not null || overlayStop is not null)
            return;

        overlayCancellation = new CancellationTokenSource();
        frameRate.SelectProcess(0);
        CancellationToken token = overlayCancellation.Token;
        overlayCapture = Task.Run(() => PresentMonCapture.RunAsync(frameRate, token));
    }

    private void ApplyOverlayPreferences(OverlayPreferences next)
    {
        try
        {
            next.Save(OverlayPreferences.FilePath);
            bool previousNeedsFps = overlayPreferences.NeedsFpsCapture;
            overlayPreferences = next;
            if (overlayEnabled)
            {
                if (next.NeedsFpsCapture && !previousNeedsFps)
                    StartFpsCapture();
                else if (!next.NeedsFpsCapture && previousNeedsFps)
                    RunSafeAsync(StopFpsCaptureAsync);

                UpdateOverlay();
            }
            panel?.SetOverlayNotice(next.MetricCount == 0 ? "Ayarlar kaydedildi. Ölçüm seçilmedi." : "Ayarlar kaydedildi.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
            panel?.SetOverlayNotice("Gösterge ayarları kaydedilemedi.", error: true);
        }
    }

    private void UpdateOverlay()
    {
        if (!overlayEnabled)
            return;

        if (overlayPreferences.NeedsFpsCapture && overlayStop is null && overlayCapture is { IsCompleted: true })
        {
            RunSafeAsync(StopOverlayAsync);
            return;
        }

        GameTarget? target = overlayPreferences.MetricCount == 0 ? null : foregroundGame.Current();
        if (target is not GameTarget game)
        {
            frameRate.SelectProcess(0);
            HideOverlay();
            return;
        }

        int? fps = null;
        int? low1 = null;
        double? frameTimeMs = null;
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
            frameTimeMs = overlayPreferences.ShowFrameTime ? Math.Min(metrics.FrameTimeMs, 999.9) : null;
        }

        overlay ??= new GameOverlayWindow();
        bool wasVisible = overlay.Visible;
        float? cpu = overlayPreferences.ShowCpu ? session.Get(Metrics.CpuTemperature)?.Value : null;
        float? gpu = overlayPreferences.ShowGpu ? session.Get(Metrics.GpuTemperature)?.Value : null;
        overlay.Display(game, cpu, gpu, settings, fps, overlayPreferences, low1, frameTimeMs);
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
        overlayTimer.Stop();
        overlay?.Hide();

        if (overlayStop is not null)
        {
            if (!exiting)
                panel?.SetOverlayState(enabled: false, busy: true);
            return overlayStop;
        }

        if (overlayCapture is null || overlayCancellation is null)
        {
            frameRate.SelectProcess(0);
            if (!exiting)
            {
                panel?.SetOverlayState(enabled: false);
                ArmTimer();
            }
            return Task.CompletedTask;
        }

        if (!exiting)
            panel?.SetOverlayState(enabled: false, busy: true);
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
        string? message = null;
        try
        {
            await capture;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            message = "FPS ölçümü başlatılamadı veya durdu.";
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
                if (!overlayEnabled)
                {
                    panel?.SetOverlayState(enabled: false, message: message);
                    ArmTimer();
                }
                else if (overlayPreferences.NeedsFpsCapture)
                {
                    StartFpsCapture();
                }
            }
        }
    }

    private void ArmTimer(bool immediate = false)
    {
        if (exiting || sampleTask is not null)
            return;

        int interval = panel?.Visible == true || overlay?.Visible == true ? 2000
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
                if (panel?.Visible != true)
                    RenderTray();
                RenderPanel();
                ArmTimer(immediate: readRevision != revision || requestCompleteRead);
            }
        }
    }

    private void RenderTray()
    {
        trayIcon.Update(session, settings);
    }

    private void RenderPanel()
    {
        if (panel?.Visible == true)
            panel.Render(session, settings, driverMissing, readFailed);
    }

    private async Task QuitAsync()
    {
        if (exiting)
            return;

        exiting = true;
        timer.Stop();
        panel?.Hide();
        await StopOverlayAsync();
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
