using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace MorPulse;

internal static class WindowsStartup
{
    private const string TaskName = "MorPulse";
    private const int TimeoutMilliseconds = 5000;

    public static bool IsEnabled()
    {
        try
        {
            return RunSchtasks("/Query", "/TN", TaskName) == 0;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            int deleteExitCode = RunSchtasks("/Delete", "/TN", TaskName, "/F");
            if (deleteExitCode != 0 && IsEnabled())
                throw new IOException("Windows başlangıç görevi kaldırılamadı.");
            return;
        }

        string executable = Environment.ProcessPath ?? string.Empty;
        if (string.IsNullOrWhiteSpace(executable))
            throw new IOException("Uygulama yolu bulunamadı.");

        string userId;
        using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            userId = identity.Name;

        string escapedUserId = SecurityElement.Escape(userId) ?? string.Empty;
        string escapedExecutable = SecurityElement.Escape(executable) ?? string.Empty;
        string escapedWorkingDirectory = SecurityElement.Escape(Path.GetDirectoryName(executable) ?? string.Empty) ?? string.Empty;

        string xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <Triggers>
                <LogonTrigger>
                  <Enabled>true</Enabled>
                  <UserId>{escapedUserId}</UserId>
                </LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{escapedUserId}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <AllowHardTerminate>false</AllowHardTerminate>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Enabled>true</Enabled>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{escapedExecutable}</Command>
                  <WorkingDirectory>{escapedWorkingDirectory}</WorkingDirectory>
                </Exec>
              </Actions>
            </Task>
            """;

        string tempXml = Path.Combine(Path.GetTempPath(), $"MorPulse-startup-{Guid.NewGuid():N}.xml");
        try
        {
            File.WriteAllText(tempXml, xml, Encoding.Unicode);
            int createExitCode = RunSchtasks("/Create", "/TN", TaskName, "/XML", tempXml, "/F");
            if (createExitCode != 0)
                throw new IOException("Windows başlangıç görevi oluşturulamadı.");
        }
        finally
        {
            try
            {
                if (File.Exists(tempXml))
                    File.Delete(tempXml);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(ex);
            }
        }
    }

    private static int RunSchtasks(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        try
        {
            using Process process = Process.Start(startInfo)
                ?? throw new IOException("Windows Görev Zamanlayıcı başlatılamadı.");

            if (!process.WaitForExit(TimeoutMilliseconds))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
                {
                    Debug.WriteLine(ex);
                }
                throw new IOException("Windows Görev Zamanlayıcı zaman aşımına uğradı.");
            }

            return process.ExitCode;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            throw new IOException("Windows Görev Zamanlayıcı çalıştırılamadı.", ex);
        }
    }
}
