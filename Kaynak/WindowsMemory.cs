using System.Globalization;
using System.Runtime.InteropServices;

namespace MorPulse;

internal readonly record struct RamBreakdown(
    double TotalGiB,
    double UsedGiB,
    double ActiveGiB,
    double StandbyGiB,
    double FreeGiB,
    int LoadPercent);

internal readonly record struct MemoryReliefResult(
    bool Success,
    string MessageTr,
    string MessageEn,
    ulong StandbyFreedBytes,
    ulong CombinedBytes);

internal static class WindowsMemory
{
    private const uint ProfileSingleProcessPrivilege = 13;
    private const int SystemMemoryListInformation = 80;
    private const int SystemCombinePhysicalMemoryInformation = 130;
    private const int MemoryPurgeStandbyList = 4;
    private const int StatusInfoLengthMismatch = unchecked((int)0xC0000004);
    private const double BytesPerGiB = 1073741824.0;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CombineInformation
    {
        public nint Handle;
        public nuint PagesCombined;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryListInformation
    {
        public ulong ZeroPageCount;
        public ulong FreePageCount;
        public ulong ModifiedPageCount;
        public ulong ModifiedNoWritePageCount;
        public ulong BadPageCount;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public ulong[] PageCountByPriority;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public ulong[] RepurposedPagesByPriority;

        public ulong ModifiedPageCountPageFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

    [DllImport("ntdll.dll")]
    private static extern int RtlAdjustPrivilege(uint privilege, byte enable, byte currentThread, out byte previouslyEnabled);

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int informationClass, nint buffer, int length, out int returnLength);

    [DllImport("ntdll.dll")]
    private static extern int NtSetSystemInformation(int informationClass, ref CombineInformation information, uint size);

    [DllImport("ntdll.dll")]
    private static extern int NtSetSystemInformation(int informationClass, ref int command, int size);

    internal static RamBreakdown GetBreakdown()
    {
        double standbyGiB = TryGetStandbyBytes(out ulong standbyBytes) ? standbyBytes / BytesPerGiB : 0;
        var status = new MemoryStatusEx { dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
            return new RamBreakdown(0, 0, 0, standbyGiB, 0, 0);

        double totalGiB = status.ullTotalPhys / BytesPerGiB;
        ulong usedBytes = status.ullTotalPhys > status.ullAvailPhys ? status.ullTotalPhys - status.ullAvailPhys : 0;
        double usedGiB = usedBytes / BytesPerGiB;
        double activeGiB = Math.Max(0, usedGiB);
        double freeGiB = Math.Max(0, totalGiB - usedGiB - standbyGiB);
        int loadPercent = (int)Math.Clamp(status.dwMemoryLoad, 0u, 100u);
        return new RamBreakdown(totalGiB, usedGiB, activeGiB, standbyGiB, freeGiB, loadPercent);
    }

    internal static string RelieveMemory() => RelieveMemoryDetailed().MessageTr;

    internal static MemoryReliefResult RelieveMemoryDetailed()
    {
        int status = RtlAdjustPrivilege(ProfileSingleProcessPrivilege, 1, 0, out byte previouslyEnabled);
        if (status < 0)
            return new MemoryReliefResult(false, Failure(status), FailureEn(status), 0, 0);

        try
        {
            bool standbyBeforeOk = TryGetStandbyBytes(out ulong standbyBefore);
            int command = MemoryPurgeStandbyList;
            int purgeStatus = NtSetSystemInformation(SystemMemoryListInformation, ref command, sizeof(int));
            bool standbyAfterOk = TryGetStandbyBytes(out ulong standbyAfter);
            ulong standbyFreed = standbyBeforeOk && standbyAfterOk && standbyBefore > standbyAfter
                ? standbyBefore - standbyAfter
                : 0;

            var combineInfo = new CombineInformation();
            int combineStatus = NtSetSystemInformation(SystemCombinePhysicalMemoryInformation, ref combineInfo,
                (uint)Marshal.SizeOf<CombineInformation>());
            ulong combinedBytes = combineStatus >= 0
                ? (ulong)combineInfo.PagesCombined * (uint)Environment.SystemPageSize
                : 0;

            if (purgeStatus < 0 && combineStatus < 0)
                return new MemoryReliefResult(false, Failure(purgeStatus), FailureEn(purgeStatus), 0, 0);

            if (standbyFreed > 0 && combinedBytes > 0)
            {
                return new MemoryReliefResult(
                    true,
                    $"{FormatBytes(standbyFreed)} önbellek boşaltıldı · {FormatBytes(combinedBytes)} sayfa birleştirildi.",
                    $"{FormatBytesEn(standbyFreed)} standby cache freed · {FormatBytesEn(combinedBytes)} pages combined.",
                    standbyFreed,
                    combinedBytes);
            }

            if (standbyFreed > 0)
            {
                return new MemoryReliefResult(
                    true,
                    $"{FormatBytes(standbyFreed)} bekleme önbelleği boşaltıldı.",
                    $"{FormatBytesEn(standbyFreed)} standby cache freed.",
                    standbyFreed,
                    combinedBytes);
            }

            if (combinedBytes > 0)
            {
                return new MemoryReliefResult(
                    true,
                    $"{FormatBytes(combinedBytes)} yinelenen RAM sayfası birleştirildi.",
                    $"{FormatBytesEn(combinedBytes)} duplicate RAM pages combined.",
                    standbyFreed,
                    combinedBytes);
            }

            return new MemoryReliefResult(
                true,
                "Bellek zaten temiz; boşaltılacak önbellek bulunamadı.",
                "Memory is already clean; no cache to free.",
                0,
                0);
        }
        finally
        {
            if (previouslyEnabled == 0)
                RtlAdjustPrivilege(ProfileSingleProcessPrivilege, 0, 0, out _);
        }
    }

    internal static string CombinePages() => RelieveMemory();

    private static bool TryGetStandbyBytes(out ulong bytes)
    {
        bytes = 0;
        int bufferSize = Math.Max(Marshal.SizeOf<MemoryListInformation>(), 256);
        nint buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            int status = NtQuerySystemInformation(SystemMemoryListInformation, buffer, bufferSize, out int returnLength);
            if (status == StatusInfoLengthMismatch && returnLength > bufferSize)
            {
                Marshal.FreeHGlobal(buffer);
                buffer = Marshal.AllocHGlobal(returnLength);
                bufferSize = returnLength;
                status = NtQuerySystemInformation(SystemMemoryListInformation, buffer, bufferSize, out _);
            }

            if (status < 0)
                return false;

            MemoryListInformation info = Marshal.PtrToStructure<MemoryListInformation>(buffer);
            ulong pages = 0;
            if (info.PageCountByPriority is not null)
            {
                for (int i = 0; i < info.PageCountByPriority.Length; i++)
                    pages += info.PageCountByPriority[i];
            }

            bytes = pages * (uint)Environment.SystemPageSize;
            return true;
        }
        finally
        {
            if (buffer != 0)
                Marshal.FreeHGlobal(buffer);
        }
    }

    private static string FormatBytes(ulong bytes) => FormatBytes(bytes, Turkish);

    private static string FormatBytesEn(ulong bytes) => FormatBytes(bytes, CultureInfo.InvariantCulture);

    private static string FormatBytes(ulong bytes, CultureInfo culture) => bytes switch
    {
        < 1048576 => $"{(bytes / 1024d).ToString("0", culture)} KB",
        < 1073741824 => $"{(bytes / 1048576d).ToString("0.0", culture)} MB",
        _ => $"{(bytes / 1073741824d).ToString("0.00", culture)} GB"
    };

    private static string Failure(int status) => (uint)status switch
    {
        0xC0000061 or 0xC0000022 => "Windows bellek temizliği için gerekli yönetici izni verilmedi.",
        0xC0000003 or 0xC00000BB => "Windows bu sistemde bellek temizlemeyi desteklemiyor.",
        _ => $"Windows bellek temizliğini tamamlayamadı (0x{status:X8})."
    };

    private static string FailureEn(int status) => (uint)status switch
    {
        0xC0000061 or 0xC0000022 => "Administrator privileges required for Windows memory cleanup were not granted.",
        0xC0000003 or 0xC00000BB => "Windows does not support memory cleanup on this system.",
        _ => $"Windows could not complete memory cleanup (0x{status:X8})."
    };
}
