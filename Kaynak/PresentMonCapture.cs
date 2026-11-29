using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SicaklikGosterge;

internal static class PresentMonCapture
{
    private static readonly string SessionName = $"SicaklikGosterge-FPS-{GetSessionId()}";

    private static int GetSessionId()
    {
        using Process process = Process.GetCurrentProcess();
        return process.SessionId;
    }

    public static async Task RunAsync(FrameRate frameRate, CancellationToken cancellation)
    {
        const string resource = "PresentMon.exe";
        string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "SicaklikGosterge-FPS-" + Guid.NewGuid().ToString("N"));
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
            using Process capture = Start(executable,
                ["--output_stdout", "--no_console_stats", "--v2_metrics", "--no_track_gpu", "--no_track_input",
                 "--exclude_dropped", "--exclude", "SicaklikGosterge.exe", "--stop_existing_session",
                 ..ForegroundGame.ExcludedExecutables.SelectMany(name => new[] { "--exclude", name })]);
            try
            {
                if (!AssignProcessToJobObject(job, capture.Handle))
                    throw new Win32Exception(Marshal.GetLastWin32Error());

                Task<string> errors = capture.StandardError.ReadToEndAsync();
                await frameRate.ReadAsync(capture.StandardOutput, cancellation).ConfigureAwait(false);
                await capture.WaitForExitAsync(cancellation).ConfigureAwait(false);
                cancellation.ThrowIfCancellationRequested();

                string details = (await errors.ConfigureAwait(false)).Trim();
                throw new IOException(details.Length == 0 ? "FPS ölçümü durdu." : details);
            }
            finally
            {
                await StopAsync(capture, executable).ConfigureAwait(false);
            }
        }
        finally
        {
            try
            {
                File.Delete(executable);
                if (Directory.Exists(directory))
                    Directory.Delete(directory);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(exception);
            }
        }
    }

    private static Process Start(string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add("--session_name");
        start.ArgumentList.Add(SessionName);
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);

        return Process.Start(start) ?? throw new IOException("FPS bileşeni başlatılamadı.");
    }

    private static async Task StopAsync(Process capture, string executable)
    {
        if (capture.HasExited)
            return;

        try
        {
            using Process stop = Start(executable, "--terminate_existing_session");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                await stop.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                await capture.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            finally
            {
                if (!stop.HasExited)
                    stop.Kill();
            }
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException or OperationCanceledException)
        {
            Debug.WriteLine(exception);
        }

        if (!capture.HasExited)
        {
            try { capture.Kill(); }
            catch (InvalidOperationException) when (capture.HasExited) { }
            await capture.WaitForExitAsync().ConfigureAwait(false);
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
