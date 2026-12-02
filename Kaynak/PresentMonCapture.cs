using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MorPulse;

internal static class PresentMonCapture
{
    private static readonly string SessionName = $"MorPulse-FPS-{GetSessionId()}";
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan KillWaitTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ErrorReadTimeout = TimeSpan.FromSeconds(2);

    private static int GetSessionId()
    {
        using Process process = Process.GetCurrentProcess();
        return process.SessionId;
    }

    public static async Task RunAsync(FrameRate frameRate, CancellationToken cancellation)
    {
        const string resource = "PresentMon.exe";
        string runtimeRoot = GetRuntimeRoot();
        CleanupStaleDirectories(runtimeRoot);

        string directory = Path.Combine(runtimeRoot, "fps-" + Guid.NewGuid().ToString("N"));
        string executable = Path.Combine(directory, resource);
        try
        {
            using var input = typeof(PresentMonCapture).Assembly.GetManifestResourceStream(resource)
                ?? throw new IOException("FPS bileşeni bulunamadı.");
            Directory.CreateDirectory(directory);
            using (var output = new FileStream(executable, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await input.CopyToAsync(output, cancellation).ConfigureAwait(false);

            cancellation.ThrowIfCancellationRequested();
            using SafeFileHandle job = CreateCaptureJob();
            using Process capture = Start(executable, redirectOutput: true,
                ["--output_stdout", "--no_console_stats", "--v2_metrics", "--no_track_gpu", "--no_track_input",
                 "--exclude_dropped", "--exclude", "MorPulse.exe", "--stop_existing_session",
                 ..ForegroundGame.ExcludedExecutables.SelectMany(name => new[] { "--exclude", name })]);
            using var errorCancellation = new CancellationTokenSource();
            Task<string>? errors = null;
            try
            {
                if (!AssignProcessToJobObject(job, capture.Handle))
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                errors = capture.StandardError.ReadToEndAsync(errorCancellation.Token);
                await frameRate.ReadAsync(capture.StandardOutput, cancellation).ConfigureAwait(false);
                await capture.WaitForExitAsync(cancellation).ConfigureAwait(false);
                cancellation.ThrowIfCancellationRequested();

                string details = (await ObserveErrorsAsync(errors, errorCancellation, cancelImmediately: false).ConfigureAwait(false)).Trim();
                errors = null;
                throw new IOException(details.Length == 0 ? "FPS ölçümü durdu." : details);
            }
            finally
            {
                await StopAsync(capture, executable).ConfigureAwait(false);
                if (errors is not null)
                    await ObserveErrorsAsync(errors, errorCancellation, cancelImmediately: true).ConfigureAwait(false);
            }
        }
        finally
        {
            TryDeleteDirectory(directory);
        }
    }

    private static string GetRuntimeRoot()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
            localAppData = Path.GetTempPath();
        return Path.Combine(localAppData, "MorPulse", "runtime");
    }

    private static void CleanupStaleDirectories(string runtimeRoot)
    {
        if (!Directory.Exists(runtimeRoot))
            return;

        try
        {
            foreach (string staleDirectory in Directory.EnumerateDirectories(runtimeRoot, "fps-*"))
                TryDeleteDirectory(staleDirectory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
        }
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(exception);
        }
    }

    private static Process Start(string executable, bool redirectOutput, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            RedirectStandardOutput = redirectOutput,
            RedirectStandardError = redirectOutput
        };
        start.ArgumentList.Add("--session_name");
        start.ArgumentList.Add(SessionName);
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);

        return Process.Start(start) ?? throw new IOException("FPS bileşeni başlatılamadı.");
    }

    private static async Task StopAsync(Process capture, string executable)
    {
        if (HasExited(capture))
            return;

        try
        {
            using Process stop = Start(executable, redirectOutput: false, "--terminate_existing_session");
            using var timeout = new CancellationTokenSource(StopTimeout);
            try
            {
                await stop.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                await capture.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            finally
            {
                if (!HasExited(stop))
                {
                    TryKill(stop);
                    await WaitForExitBoundedAsync(stop, TimeSpan.FromMilliseconds(500)).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or OperationCanceledException)
        {
            Debug.WriteLine(exception);
        }

        if (!HasExited(capture))
        {
            TryKill(capture);
            await WaitForExitBoundedAsync(capture, KillWaitTimeout).ConfigureAwait(false);
        }
    }

    private static bool HasExited(Process process)
    {
        try
        {
            return process.HasExited;
        }
        catch (InvalidOperationException exception)
        {
            Debug.WriteLine(exception);
            return true;
        }
        catch (Win32Exception exception)
        {
            Debug.WriteLine(exception);
            return false;
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill();
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            Debug.WriteLine(exception);
        }
    }

    private static async Task WaitForExitBoundedAsync(Process process, TimeSpan timeout)
    {
        try
        {
            using var cancellation = new CancellationTokenSource(timeout);
            await process.WaitForExitAsync(cancellation.Token).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or OperationCanceledException)
        {
            Debug.WriteLine(exception);
        }
    }

    private static async Task<string> ObserveErrorsAsync(
        Task<string> errors,
        CancellationTokenSource errorCancellation,
        bool cancelImmediately)
    {
        if (cancelImmediately && !errorCancellation.IsCancellationRequested)
            errorCancellation.Cancel();

        try
        {
            using var timeout = new CancellationTokenSource(ErrorReadTimeout);
            return await errors.WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (!errorCancellation.IsCancellationRequested)
                errorCancellation.Cancel();

            _ = errors.ContinueWith(
                static task => _ = task.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
            return string.Empty;
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            Debug.WriteLine(exception);
            return string.Empty;
        }
    }

    private static SafeFileHandle CreateCaptureJob()
    {
        const uint killOnClose = 0x2000;
        const int extendedLimitInformation = 9;
        SafeFileHandle job = CreateJobObject(0, null);
        var limits = new JobLimits { Basic = new BasicLimits { Flags = killOnClose } };
        if (!job.IsInvalid && SetInformationJobObject(job, extendedLimitInformation, ref limits, Marshal.SizeOf<JobLimits>()))
            return job;

        int error = Marshal.GetLastWin32Error();
        job.Dispose();
        throw new Win32Exception(error);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public nuint MinWorkingSet, MaxWorkingSet;
        public uint ActiveProcesses;
        public nuint Affinity;
        public uint Priority, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JobLimits
    {
        public BasicLimits Basic;
        public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes;
        public nuint ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObject(nint securityAttributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int informationClass, ref JobLimits information, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, nint process);
}
