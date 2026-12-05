using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MorPulse;

internal sealed class CockpitWindow : Form
{
    private const string VirtualHostOrigin = "https://morpulse.local/";
    private const string WebView2DownloadUrl = "https://developer.microsoft.com/microsoft-edge/webview2/";
    private static readonly Color WindowBackground = Color.FromArgb(0x08, 0x0A, 0x0F);
    private static readonly Color TitleTextColor = Color.FromArgb(0x94, 0xA3, 0xB8);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static readonly IReadOnlyDictionary<string, (string ResourceName, string ContentType)> EmbeddedAssets =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            [""] = ("Ui.index.html", "text/html; charset=utf-8"),
            ["index.html"] = ("Ui.index.html", "text/html; charset=utf-8"),
            ["styles.css"] = ("Ui.styles.css", "text/css; charset=utf-8"),
            ["app.js"] = ("Ui.app.js", "application/javascript; charset=utf-8")
        };

    private readonly Icon panelIcon;
    private readonly WebView2 webView;
    private CoreWebView2Environment? webViewEnvironment;
    private bool initializationStarted;
    private bool driverInstallInProgress;

    public string ActiveTab { get; private set; } = "cockpit";

    public event Action? Ready;
    public event Action<string>? ActiveTabChanged;
    public event Action<AppSettings>? SettingsChanged;
    public event Action<OverlayPreferences>? OverlayPreferencesChanged;
    public event Action? OverlayToggleRequested;
    public event Action? RecordToggleRequested;
    public event Action? ResetMinMaxRequested;
    public event Action? RelieveMemoryRequested;
    public event Action<string>? PowerPlanSelected;
    public event Action<bool>? StartupChanged;
    public event Action<string>? DeleteSessionRequested;
    public event Action<string>? ExportSessionCsvRequested;
    public event Action<string, string>? ExportSessionPngRequested;

    public CockpitWindow()
    {
        Text = "MorPulse";
        using Stream iconStream = typeof(CockpitWindow).Assembly.GetManifestResourceStream("Panel.ico")
            ?? throw new InvalidOperationException("Uygulama simgesi bulunamadı.");
        panelIcon = new Icon(iconStream);
        Icon = panelIcon;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1160, 740);
        MinimumSize = new Size(920, 620);
        BackColor = WindowBackground;

        webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = WindowBackground
        };
        Controls.Add(webView);
    }

    public void SendJson(object payload)
    {
        if (IsDisposed || webView.IsDisposed)
            return;

        if (InvokeRequired)
        {
            BeginInvoke((Action)(() => SendJson(payload)));
            return;
        }

        if (webView.CoreWebView2 is not { } core)
            return;

        string json = JsonSerializer.Serialize(payload, JsonOptions);
        try
        {
            _ = core.ExecuteScriptAsync($"window.__morpulseReceive?.({json})");
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException or COMException)
        {
            Debug.WriteLine(ex);
        }
    }

    public void PushState(object statePayload) =>
        SendJson(new { type = "state", payload = statePayload });

    public void PushTelemetry(object telemetryPayload) =>
        SendJson(new { type = "telemetry", payload = telemetryPayload });

    public void PushProcesses(ProcessSnapshot snapshot) =>
        SendJson(new { type = "processes", payload = snapshot });

    public void PushMemoryResult(MemoryReliefResult result) =>
        SendJson(new { type = "memoryResult", payload = result });

    public void PushToast(string message, string level = "info") =>
        SendJson(new { type = "toast", message, level });

    public void PushHotkeyStatus(bool overlayOk, bool recordOk) =>
        SendJson(new { type = "hotkeyStatus", overlayOk, recordOk });

    public bool SaveSessionCsv(GameSessionReport report)
    {
        string defaultName = $"{SanitizeFileName(report.GameName)}-{report.StartedAtUtc.ToLocalTime():yyyyMMdd-HHmm}.csv";
        using SaveFileDialog dialog = new()
        {
            Filter = "CSV (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true,
            FileName = defaultName
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return false;

        File.WriteAllText(dialog.FileName, SessionStore.ToCsv(report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return true;
    }

    public bool SaveSessionPng(string defaultFileName, string dataUrl)
    {
        if (string.IsNullOrWhiteSpace(dataUrl))
            return false;

        int commaIndex = dataUrl.IndexOf(',');
        string base64 = commaIndex >= 0 ? dataUrl[(commaIndex + 1)..] : dataUrl;
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            return false;
        }

        using SaveFileDialog dialog = new()
        {
            Filter = "PNG (*.png)|*.png",
            DefaultExt = "png",
            AddExtension = true,
            FileName = SanitizeFileName(string.IsNullOrWhiteSpace(defaultFileName) ? "morpulse-oturum.png" : defaultFileName)
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return false;

        File.WriteAllBytes(dialog.FileName, bytes);
        return true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDarkTitleBar();

        if (!initializationStarted)
        {
            initializationStarted = true;
            _ = InitializeWebViewAsync();
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        if (webView.IsDisposed)
            return;

        if (Visible)
        {
            webView.Visible = true;
        }
        else
        {
            webView.Visible = false;
            _ = SuspendWebViewAsync();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized && Visible)
        {
            BeginInvoke((Action)(() =>
            {
                if (!IsDisposed && WindowState == FormWindowState.Minimized)
                {
                    Hide();
                    WindowState = FormWindowState.Normal;
                }
            }));
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs args)
    {
        if (args.CloseReason == CloseReason.UserClosing)
        {
            args.Cancel = true;
            Hide();
        }

        base.OnFormClosing(args);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (webView.CoreWebView2 is { } core)
            {
                core.WebResourceRequested -= OnWebResourceRequested;
                core.WebMessageReceived -= OnWebMessageReceived;
            }

            webView.Dispose();
            panelIcon.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ApplyDarkTitleBar()
    {
        if (SystemInformation.HighContrast)
            return;

        const int useImmersiveDarkMode = 20;
        const int captionColor = 35;
        const int captionTextColor = 36;
        int darkMode = 1;
        int caption = ColorTranslator.ToWin32(WindowBackground);
        int text = ColorTranslator.ToWin32(TitleTextColor);
        DwmSetWindowAttribute(Handle, useImmersiveDarkMode, ref darkMode, sizeof(int));
        DwmSetWindowAttribute(Handle, captionColor, ref caption, sizeof(int));
        DwmSetWindowAttribute(Handle, captionTextColor, ref text, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    private async Task InitializeWebViewAsync()
    {
        if (!EnsureWebView2RuntimeAvailable())
            return;

        try
        {
            string userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MorPulse", "webview2");

            webViewEnvironment = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            if (IsDisposed || webView.IsDisposed)
                return;

            await webView.EnsureCoreWebView2Async(webViewEnvironment);
            if (IsDisposed || webView.IsDisposed || webView.CoreWebView2 is not { } core)
                return;

            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
#if !DEBUG
            core.Settings.AreDevToolsEnabled = false;
#endif

            core.AddWebResourceRequestedFilter($"{VirtualHostOrigin}*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += OnWebResourceRequested;
            core.WebMessageReceived += OnWebMessageReceived;
            core.Navigate($"{VirtualHostOrigin}index.html");
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(ex);
        }
    }

    private bool EnsureWebView2RuntimeAvailable()
    {
        try
        {
            string version = CoreWebView2Environment.GetAvailableBrowserVersionString();
            if (!string.IsNullOrWhiteSpace(version))
                return true;
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or FileNotFoundException or COMException)
        {
            Debug.WriteLine(ex);
        }

        DialogResult choice = MessageBox.Show(
            this,
            "MorPulse arayüzü için Microsoft Edge WebView2 Runtime gerekli.\n" +
            "Microsoft Edge WebView2 Runtime is required for the MorPulse interface.\n\n" +
            "İndirme sayfası şimdi açılsın mı? / Open the download page now?",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (choice == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(WebView2DownloadUrl) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                Debug.WriteLine(ex);
            }
        }

        return false;
    }

    private void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
    {
        if (webViewEnvironment is null)
            return;

        if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out Uri? uri))
        {
            e.Response = webViewEnvironment.CreateWebResourceResponse(null, 404, "Not Found", "");
            return;
        }

        string relativePath = uri.AbsolutePath.TrimStart('/');
        if (EmbeddedAssets.TryGetValue(relativePath, out (string ResourceName, string ContentType) asset))
        {
            Stream? stream = typeof(CockpitWindow).Assembly.GetManifestResourceStream(asset.ResourceName);
            if (stream is not null)
            {
                e.Response = webViewEnvironment.CreateWebResourceResponse(
                    stream,
                    200,
                    "OK",
                    $"Content-Type: {asset.ContentType}\r\nCache-Control: no-store");
                return;
            }
        }

        e.Response = webViewEnvironment.CreateWebResourceResponse(null, 404, "Not Found", "");
    }

    private async Task SuspendWebViewAsync()
    {
        try
        {
            if (!IsDisposed && !webView.IsDisposed && webView.CoreWebView2 is { } core)
                await core.TrySuspendAsync();
        }
        catch
        {
            // Oyun performansını korumak için uyku modu hatalarını sessizce yut.
        }
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using JsonDocument doc = ParseWebMessage(e.WebMessageAsJson);
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !TryGetString(root, "type", out string messageType))
            {
                return;
            }

            switch (messageType)
            {
                case "ready":
                    Ready?.Invoke();
                    break;

                case "setTab":
                case "tabChanged":
                case "activeTabChanged":
                    if (TryGetString(root, "tab", out string tab) && !string.IsNullOrWhiteSpace(tab))
                    {
                        ActiveTab = tab;
                        ActiveTabChanged?.Invoke(tab);
                    }
                    break;

                case "saveSettings":
                case "updateSettings":
                case "settingsChanged":
                    if (DeserializePayload<AppSettings>(root, "settings", "payload") is { } settings)
                        SettingsChanged?.Invoke(settings.Normalize());
                    break;

                case "saveOverlay":
                case "updateOverlay":
                case "overlayPreferencesChanged":
                    if (DeserializePayload<OverlayPreferences>(root, "preferences", "overlay", "payload") is { } prefs)
                        OverlayPreferencesChanged?.Invoke(prefs);
                    break;

                case "toggleOverlay":
                case "overlayToggle":
                    OverlayToggleRequested?.Invoke();
                    break;

                case "toggleRecord":
                case "recordToggle":
                    RecordToggleRequested?.Invoke();
                    break;

                case "resetMinMax":
                    ResetMinMaxRequested?.Invoke();
                    break;

                case "relieveMemory":
                    RelieveMemoryRequested?.Invoke();
                    break;

                case "selectPowerPlan":
                case "powerPlanSelected":
                    if (TryGetString(root, "guid", out string guid))
                        PowerPlanSelected?.Invoke(guid);
                    break;

                case "setStartup":
                case "startupChanged":
                    if (TryGetBool(root, "enabled", out bool enabled))
                        StartupChanged?.Invoke(enabled);
                    break;

                case "deleteSession":
                    if (TryGetString(root, "id", out string deleteId))
                        DeleteSessionRequested?.Invoke(deleteId);
                    break;

                case "exportSessionCsv":
                    if (TryGetString(root, "id", out string csvId))
                        ExportSessionCsvRequested?.Invoke(csvId);
                    break;

                case "exportSessionPng":
                    if (TryGetString(root, "id", out string pngId) &&
                        TryGetString(root, "dataUrl", out string dataUrl))
                    {
                        ExportSessionPngRequested?.Invoke(pngId, dataUrl);
                    }
                    break;

                case "installDriver":
                    _ = InstallDriverAsync();
                    break;
            }
        }
        catch (JsonException ex)
        {
            Debug.WriteLine(ex);
        }
    }

    private static JsonDocument ParseWebMessage(string rawJson)
    {
        JsonDocument doc = JsonDocument.Parse(rawJson);
        if (doc.RootElement.ValueKind == JsonValueKind.String)
        {
            string? nested = doc.RootElement.GetString();
            doc.Dispose();
            return JsonDocument.Parse(string.IsNullOrWhiteSpace(nested) ? "{}" : nested);
        }

        return doc;
    }

    private static T? DeserializePayload<T>(JsonElement root, params string[] propertyNames)
    {
        foreach (string name in propertyNames)
        {
            if (TryGetPropertyIgnoreCase(root, name, out JsonElement element) &&
                element.ValueKind == JsonValueKind.Object)
            {
                return element.Deserialize<T>(JsonOptions);
            }
        }

        return root.Deserialize<T>(JsonOptions);
    }

    private static bool TryGetString(JsonElement root, string name, out string value)
    {
        if (TryGetPropertyIgnoreCase(root, name, out JsonElement element) &&
            element.ValueKind == JsonValueKind.String)
        {
            value = element.GetString() ?? string.Empty;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static bool TryGetBool(JsonElement root, string name, out bool value)
    {
        if (TryGetPropertyIgnoreCase(root, name, out JsonElement element) &&
            element.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            value = element.GetBoolean();
            return true;
        }

        value = false;
        return false;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement root, string name, out JsonElement value)
    {
        if (root.TryGetProperty(name, out value))
            return true;

        foreach (JsonProperty prop in root.EnumerateObject())
        {
            if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = prop.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private async Task InstallDriverAsync()
    {
        if (driverInstallInProgress)
            return;

        driverInstallInProgress = true;
        string runtimeRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MorPulse", "runtime");
        string directory = Path.Combine(runtimeRoot, "setup-" + Guid.NewGuid().ToString("N"));
        string installer = Path.Combine(directory, "PawnIO_setup.exe");

        try
        {
            CleanupStaleSetupDirectories(runtimeRoot);
            Directory.CreateDirectory(directory);
            using (Stream source = typeof(CockpitWindow).Assembly.GetManifestResourceStream("PawnIO_setup.exe")
                ?? throw new IOException("Kurulum dosyası bulunamadı."))
            using (FileStream output = new(installer, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await source.CopyToAsync(output);
            }

            using Process process = Process.Start(new ProcessStartInfo(installer)
            {
                UseShellExecute = false,
                WorkingDirectory = directory
            }) ?? throw new IOException("Kurulum başlatılamadı.");

            await process.WaitForExitAsync();
            if (!IsDisposed && process.ExitCode is 0 or 3010)
            {
                MessageBox.Show(
                    this,
                    "Kurulum tamamlandıysa MorPulse’u kapatıp yeniden aç.",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            if (!IsDisposed)
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(ex);
            }

            driverInstallInProgress = false;
        }
    }

    private static void CleanupStaleSetupDirectories(string runtimeRoot)
    {
        if (!Directory.Exists(runtimeRoot))
            return;

        try
        {
            foreach (string stale in Directory.EnumerateDirectories(runtimeRoot, "setup-*"))
            {
                try
                {
                    Directory.Delete(stale, recursive: true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(ex);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(ex);
        }
    }

    private static string SanitizeFileName(string fileName)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        StringBuilder sb = new(fileName.Length);
        foreach (char ch in fileName)
            sb.Append(invalid.Contains(ch) ? '_' : ch);

        return sb.ToString();
    }
}
