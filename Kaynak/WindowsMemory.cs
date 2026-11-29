using System.Runtime.InteropServices;

namespace SicaklikGosterge;

internal static class WindowsMemory
{
    private const uint ProfileSingleProcessPrivilege = 13;
    private const int SystemCombinePhysicalMemoryInformation = 130;

    [StructLayout(LayoutKind.Sequential)]
    private struct CombineInformation
    {
        public nint Handle;
        public nuint PagesCombined;
        public uint Flags;
    }

    [DllImport("ntdll.dll")]
    private static extern int RtlAdjustPrivilege(uint privilege, byte enable, byte currentThread, out byte previouslyEnabled);

    [DllImport("ntdll.dll")]
    private static extern int NtSetSystemInformation(int informationClass, ref CombineInformation information, uint size);

    internal static string CombinePages()
    {
        int status = RtlAdjustPrivilege(ProfileSingleProcessPrivilege, 1, 0, out byte previouslyEnabled);
        if (status < 0) return Failure(status);
        try
        {
            var info = new CombineInformation();
            status = NtSetSystemInformation(SystemCombinePhysicalMemoryInformation, ref info,
                (uint)Marshal.SizeOf<CombineInformation>());
            if (status < 0) return Failure(status);
            ulong bytes = (ulong)info.PagesCombined * (uint)Environment.SystemPageSize;
            if (bytes == 0) return "Windows bu taramada birleştirilecek RAM sayfası bulamadı.";
            string amount = bytes < 1048576 ? $"{bytes / 1024:N0} KB" : $"{bytes / 1048576d:N1} MB";
            return $"Windows, RAM’de {amount} yinelenen veriyi birleştirdi.";
        }
        finally
        {
            if (previouslyEnabled == 0)
                RtlAdjustPrivilege(ProfileSingleProcessPrivilege, 0, 0, out _);
        }
    }

    private static string Failure(int status) => (uint)status switch
    {
        0xC0000061 or 0xC0000022 => "Windows RAM birleştirmesi için gerekli yönetici izni verilmedi.",
        0xC0000003 or 0xC00000BB => "Windows bu sistemde RAM birleştirmeyi desteklemiyor.",
        _ => $"Windows RAM birleştirmesini tamamlayamadı (0x{status:X8})."
    };
}
