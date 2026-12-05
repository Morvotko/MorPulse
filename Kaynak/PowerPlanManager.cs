using System.Runtime.InteropServices;

namespace MorPulse;

internal sealed record PowerPlanInfo(string Guid, string Name, bool IsActive);

internal static class PowerPlanManager
{
    private const uint ErrorSuccess = 0;
    private const uint ErrorMoreData = 234;
    private const uint ErrorNoMoreItems = 259;
    private const uint AccessScheme = 16;

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(nint userRootPowerKey, out nint activePolicyGuid);

    [DllImport("powrprof.dll")]
    private static extern uint PowerSetActiveScheme(nint userRootPowerKey, in Guid schemeGuid);

    [DllImport("powrprof.dll")]
    private static extern uint PowerEnumerate(
        nint rootPowerKey,
        nint schemeGuid,
        nint subGroupOfPowerSettingsGuid,
        uint accessFlags,
        uint index,
        nint buffer,
        ref uint bufferSize);

    [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
    private static extern uint PowerReadFriendlyName(
        nint rootPowerKey,
        in Guid schemeGuid,
        nint subGroupOfPowerSettingsGuid,
        nint powerSettingGuid,
        nint buffer,
        ref uint bufferSize);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint hMem);

    public static IReadOnlyList<PowerPlanInfo> ListPlans()
    {
        var plans = new List<PowerPlanInfo>();
        try
        {
            string? activeGuid = GetActivePlanGuid();
            int guidSize = Marshal.SizeOf<Guid>();
            nint buffer = Marshal.AllocHGlobal(guidSize);
            try
            {
                for (uint index = 0; ; index++)
                {
                    uint bufferSize = (uint)guidSize;
                    uint status = PowerEnumerate(0, 0, 0, AccessScheme, index, buffer, ref bufferSize);
                    if (status == ErrorMoreData && bufferSize > guidSize)
                    {
                        Marshal.FreeHGlobal(buffer);
                        guidSize = (int)bufferSize;
                        buffer = Marshal.AllocHGlobal(guidSize);
                        status = PowerEnumerate(0, 0, 0, AccessScheme, index, buffer, ref bufferSize);
                    }

                    if (status == ErrorNoMoreItems || status != ErrorSuccess)
                        break;

                    Guid scheme = Marshal.PtrToStructure<Guid>(buffer);
                    string guidString = scheme.ToString("D");
                    string name = ReadFriendlyName(in scheme) ?? guidString;
                    bool isActive = activeGuid is not null &&
                                    string.Equals(guidString, activeGuid, StringComparison.OrdinalIgnoreCase);
                    plans.Add(new PowerPlanInfo(guidString, name, isActive));
                }
            }
            finally
            {
                if (buffer != 0)
                    Marshal.FreeHGlobal(buffer);
            }
        }
        catch
        {
            return plans;
        }

        return plans;
    }

    public static string? GetActivePlanGuid()
    {
        nint activePtr = 0;
        try
        {
            if (PowerGetActiveScheme(0, out activePtr) != ErrorSuccess || activePtr == 0)
                return null;

            Guid scheme = Marshal.PtrToStructure<Guid>(activePtr);
            return scheme.ToString("D");
        }
        catch
        {
            return null;
        }
        finally
        {
            if (activePtr != 0)
                LocalFree(activePtr);
        }
    }

    public static bool SetActivePlan(string guidString)
    {
        if (string.IsNullOrWhiteSpace(guidString) || !System.Guid.TryParse(guidString, out Guid scheme))
            return false;

        try
        {
            return PowerSetActiveScheme(0, in scheme) == ErrorSuccess;
        }
        catch
        {
            return false;
        }
    }

    private static string? ReadFriendlyName(in Guid scheme)
    {
        uint size = 0;
        uint status = PowerReadFriendlyName(0, in scheme, 0, 0, 0, ref size);
        if ((status != ErrorSuccess && status != ErrorMoreData) || size == 0)
            return null;

        nint buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PowerReadFriendlyName(0, in scheme, 0, 0, buffer, ref size) != ErrorSuccess)
                return null;

            string? name = Marshal.PtrToStringUni(buffer);
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        }
        finally
        {
            if (buffer != 0)
                Marshal.FreeHGlobal(buffer);
        }
    }
}
