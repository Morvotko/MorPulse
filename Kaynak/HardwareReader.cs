using System.Diagnostics;
using System.Runtime.InteropServices;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;

namespace SicaklikGosterge;

internal sealed record HardwareSnapshot(IReadOnlyList<Sample> Samples, bool DriverMissing, bool ReadFailed);

internal sealed class HardwareReader : IDisposable
{
    private Computer? computer;
    private readonly record struct DeviceReading(IHardware Hardware, bool Available, ISensor[] Sensors);

    public HardwareSnapshot Read(bool primaryOnly)
    {
        var samples = new List<Sample>();
        var devices = new List<DeviceReading>();
        var hardwareList = OpenComputer().Hardware;
        string? cpuName = hardwareList.FirstOrDefault(hardware => hardware.HardwareType == HardwareType.Cpu)?.Name;
        foreach (IHardware hardware in hardwareList)
            ReadDevice(hardware, devices, cpuName, primaryOnly);

        var cpu = devices.FirstOrDefault(device => device.Hardware.HardwareType == HardwareType.Cpu);
        var nvidia = devices.Where(device => device.Hardware.HardwareType == HardwareType.GpuNvidia)
            .OrderByDescending(device => device.Hardware.Name.Contains("RTX 4070", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();
        bool driverMissing = !PawnIo.IsInstalled;
        AddProcessor(samples, cpu, driverMissing);
        AddGraphics(samples, "gpu", nvidia, "RTX 4070 Laptop GPU");

        if (primaryOnly)
            return new HardwareSnapshot(samples, driverMissing, devices.Any(device => !device.Available));

        foreach (DeviceReading device in devices)
        {
            IHardware hardware = device.Hardware;
            if (hardware.HardwareType is HardwareType.GpuAmd or HardwareType.GpuIntel)
                AddGraphics(samples, hardware.Identifier.ToString(), device, hardware.Name);
        }

        AddMemory(samples);

        foreach ((IHardware hardware, bool available, ISensor[] sensors) in devices)
        {
            string componentKey = ReferenceEquals(hardware, cpu.Hardware) ? "cpu"
                : ReferenceEquals(hardware, nvidia.Hardware) ? "gpu" : hardware.Identifier.ToString();
            foreach (ISensor sensor in sensors)
            {
                if (sensor.SensorType == SensorType.Fan)
                    Add(samples, $"fan:{sensor.Identifier}", componentKey, hardware.Name,
                        sensor.Name, "RPM", available, sensor);
                else if (hardware.HardwareType == HardwareType.Storage && sensor.SensorType == SensorType.Temperature)
                    Add(samples, $"disk:{sensor.Identifier}", componentKey, hardware.Name,
                        $"Sıcaklık · {sensor.Name}", "°C", available, sensor);
            }
        }

        return new HardwareSnapshot(samples, driverMissing, devices.Any(device => !device.Available));
    }

    private Computer OpenComputer()
    {
        if (computer is not null)
            return computer;

        var opened = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsStorageEnabled = true,
            IsMotherboardEnabled = true
        };

        try
        {
            opened.Open();
        }
        catch
        {
            Close(opened);
            throw;
        }

        computer = opened;
        return opened;
    }

    private static bool IsRadeon780M(string name, string? cpuName) =>
        name.Contains("780M", StringComparison.OrdinalIgnoreCase) ||
        (cpuName?.Contains("7840HS", StringComparison.OrdinalIgnoreCase) == true &&
            name.Equals("AMD Radeon(TM) Graphics", StringComparison.OrdinalIgnoreCase));

    private static void ReadDevice(IHardware hardware, List<DeviceReading> devices, string? cpuName, bool primaryOnly)
    {
        HardwareType kind = hardware.HardwareType;
        if ((!primaryOnly || kind is HardwareType.Cpu or HardwareType.GpuNvidia) &&
            (kind != HardwareType.GpuAmd || !IsRadeon780M(hardware.Name, cpuName)))
        {
            bool available = true;
            ISensor[] sensors = [];
            try
            {
                if (RequiresFreshSample(hardware))
                {
                    // GPU drivers may leave the previous reading in Value when an update fails.
                    foreach (ISensor sensor in hardware.Sensors)
                        sensor.ResetMin();
                }

                hardware.Update();
                sensors = hardware.Sensors;
                foreach (ISensor sensor in sensors)
                {
                    if (sensor.ValuesTimeWindow != TimeSpan.Zero)
                        sensor.ValuesTimeWindow = TimeSpan.Zero;
                }
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
                available = false;
            }

            devices.Add(new DeviceReading(hardware, available, sensors));
        }

        foreach (IHardware child in hardware.SubHardware)
            ReadDevice(child, devices, cpuName, primaryOnly);
    }

    private static void AddProcessor(List<Sample> samples, DeviceReading device, bool driverMissing)
    {
        string name = device.Hardware?.Name ?? "AMD Ryzen 7 7840HS";
        if (name.Contains("7840HS", StringComparison.OrdinalIgnoreCase))
            name = "AMD Ryzen 7 7840HS";

        const string componentKey = "cpu";
        ISensor[] sensors = device.Sensors ?? [];
        bool available = device.Available;
        Add(samples, Metrics.CpuTemperature, componentKey, name, "Sıcaklık", "°C", available && !driverMissing,
            Find(sensors, SensorType.Temperature, "Core (Tctl/Tdie)", "Core (Tdie)", "CPU Package",
                "Core (Tctl)", "CPU (Tctl/Tdie)"));
        Add(samples, Metrics.CpuPower, componentKey, name, "Paket gücü", "W", available && !driverMissing,
            Find(sensors, SensorType.Power, "Package", "CPU Package", "CPU Package Power"));
        Add(samples, "cpu-load", componentKey, name, "Kullanım", "%", available,
            Find(sensors, SensorType.Load, "CPU Total", "Total CPU"));
    }

    private static void AddGraphics(List<Sample> samples, string key, DeviceReading device, string fallbackName)
    {
        string name = device.Hardware?.Name ?? fallbackName;
        if (key == "gpu" && name.Contains("RTX 4070 Laptop GPU", StringComparison.OrdinalIgnoreCase))
            name = "RTX 4070 Laptop GPU";
        else if (key != "gpu")
            name = fallbackName;

        ISensor[] sensors = device.Sensors ?? [];
        bool available = device.Available;
        Add(samples, $"{key}-temperature", key, name, "Sıcaklık", "°C", available,
            Find(sensors, SensorType.Temperature, "GPU Core", "GPU Temperature"));
        Add(samples, $"{key}-power", key, name, "Paket gücü", "W", available,
            Find(sensors, SensorType.Power, "GPU Package", "GPU Total Board Power", "GPU Power", "GPU PPT"));
        Add(samples, $"{key}-load", key, name, "Kullanım", "%", available,
            Find(sensors, SensorType.Load, "GPU Core", "GPU Total", "GPU Usage", "D3D 3D"));
    }

    private static void AddMemory(List<Sample> samples)
    {
        // The Windows memory counters avoid probing RAM modules over the SMBus.
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        bool available = GlobalMemoryStatusEx(ref status);
        float? load = available ? status.MemoryLoad : null;
        float? used = available && status.AvailablePhysical <= status.TotalPhysical
            ? (status.TotalPhysical - status.AvailablePhysical) / 1073741824f : null;
        float? total = available && status.TotalPhysical > 0 ? status.TotalPhysical / 1073741824f : null;
        samples.Add(new Sample(Metrics.RamLoad, "ram", "RAM", "Kullanım", "%", load));
        samples.Add(new Sample(Metrics.RamUsed, "ram", "RAM", "Kullanılan bellek", "GiB", used, Capacity: total));
    }

    private static ISensor? Find(ISensor[] sensors, SensorType type, params string[] names)
    {
        foreach (string name in names)
        {
            ISensor? match = Array.Find(sensors, sensor => sensor.SensorType == type &&
                string.Equals(sensor.Name, name, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                return match;
        }

        return null;
    }

    private static bool RequiresFreshSample(IHardware hardware) =>
        hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd;

    private static void Add(List<Sample> samples, string key, string componentKey, string component, string label, string unit,
        bool available, ISensor? sensor)
    {
        float? reading = available && sensor is not null &&
            (!RequiresFreshSample(sensor.Hardware) || sensor.Min.HasValue) ? sensor.Value : null;
        samples.Add(new Sample(key, componentKey, component, label, unit, reading, sensor?.Identifier.ToString()));
    }

    public void Dispose()
    {
        if (computer is not null)
        {
            Close(computer);
            computer = null;
        }
    }

    private static void Close(Computer computer)
    {
        try
        {
            computer.Close();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
