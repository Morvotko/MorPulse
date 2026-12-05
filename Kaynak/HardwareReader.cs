using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;

namespace MorPulse;

internal sealed record HardwareSnapshot(IReadOnlyList<Sample> Samples, bool DriverMissing, bool ReadFailed);

internal sealed class HardwareReader : IDisposable
{
    private static readonly Regex GenericRadeonGraphicsPattern = new(
        @"^\s*(?:AMD\s+)?Radeon(?:\(TM\)|™)?\s+Graphics\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex IntegratedAmdModelPattern = new(
        @"\b(?:[6789]\d0M|Vega\s+(?:3|6|7|8|9|10|11)|Vega(?:\(TM\)|™)?\s+Graphics|R[2-6]\s+Graphics)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex DiscreteIntelArcPattern = new(
        @"\bArc(?:\(TM\)|™)?\s+(?:Pro\s+)?[AB]\d{2,3}M?\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private Computer? computer;
    private readonly record struct DeviceReading(IHardware Hardware, bool Available, ISensor[] Sensors);

    public HardwareSnapshot Read(bool primaryOnly)
    {
        var samples = new List<Sample>();
        var devices = new List<DeviceReading>();
        var hardwareList = OpenComputer().Hardware;
        IHardware? primaryGpu = hardwareList
            .Where(hardware => IsGpu(hardware.HardwareType))
            .OrderByDescending(IsDiscreteGpu)
            .FirstOrDefault();

        foreach (IHardware hardware in hardwareList)
            ReadDevice(hardware, devices, primaryGpu, primaryOnly);

        DeviceReading? cpu = FindDevice(devices, device => device.Hardware.HardwareType == HardwareType.Cpu);
        DeviceReading? gpu = primaryGpu is not null
            ? FindDevice(devices, device => ReferenceEquals(device.Hardware, primaryGpu))
            : null;
        bool driverMissing = !PawnIo.IsInstalled;
        AddProcessor(samples, cpu, driverMissing);
        if (gpu is DeviceReading primaryGraphics)
            AddGraphics(samples, "gpu", primaryGraphics);

        if (primaryOnly)
            return new HardwareSnapshot(samples, driverMissing, devices.Any(device => !device.Available));

        foreach (DeviceReading device in devices)
        {
            IHardware hardware = device.Hardware;
            if (IsGpu(hardware.HardwareType) && !ReferenceEquals(hardware, primaryGpu))
                AddGraphics(samples, hardware.Identifier.ToString(), device);
        }

        AddMemory(samples);
        AddBattery(samples, devices);

        foreach ((IHardware hardware, bool available, ISensor[] sensors) in devices)
        {
            string componentKey = ReferenceEquals(hardware, cpu?.Hardware) ? "cpu"
                : ReferenceEquals(hardware, primaryGpu) ? "gpu" : hardware.Identifier.ToString();
            string componentName = DisplayName(hardware, componentKey == "cpu" ? "İşlemci"
                : IsGpu(hardware.HardwareType) ? "GPU" : hardware.Identifier.ToString());
            foreach (ISensor sensor in sensors)
            {
                if (sensor.SensorType == SensorType.Fan)
                    Add(samples, $"fan:{sensor.Identifier}", componentKey, componentName,
                        sensor.Name, "RPM", available, sensor);
                else if (hardware.HardwareType == HardwareType.Storage && sensor.SensorType == SensorType.Temperature)
                    Add(samples, $"disk:{sensor.Identifier}", componentKey, componentName,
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
            IsMotherboardEnabled = true,
            IsBatteryEnabled = true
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

    private static bool IsGpu(HardwareType type) =>
        type is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel;

    private static bool IsDiscreteGpu(IHardware hardware) => hardware.HardwareType switch
    {
        HardwareType.GpuNvidia => true,
        HardwareType.GpuAmd => !IsIntegratedAmdGpu(hardware.Name),
        HardwareType.GpuIntel => IsDiscreteIntelGpu(hardware.Name),
        _ => false
    };

    private static bool IsIntegratedAmdGpu(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        if (name.Contains("Integrated", StringComparison.OrdinalIgnoreCase) ||
            GenericRadeonGraphicsPattern.IsMatch(name))
            return true;

        return IntegratedAmdModelPattern.IsMatch(name);
    }

    private static bool IsDiscreteIntelGpu(string? name) =>
        !string.IsNullOrWhiteSpace(name) &&
        (name.Contains("Xe MAX", StringComparison.OrdinalIgnoreCase) ||
         name.Contains("Dedicated", StringComparison.OrdinalIgnoreCase) ||
         DiscreteIntelArcPattern.IsMatch(name));

    private static DeviceReading? FindDevice(List<DeviceReading> devices, Predicate<DeviceReading> match)
    {
        foreach (DeviceReading device in devices)
        {
            if (match(device))
                return device;
        }

        return null;
    }

    private static string DisplayName(IHardware? hardware, string fallback) =>
        !string.IsNullOrWhiteSpace(hardware?.Name) ? hardware.Name.Trim() : fallback;

    private static void ReadDevice(IHardware hardware, List<DeviceReading> devices, IHardware? primaryGpu, bool primaryOnly)
    {
        HardwareType kind = hardware.HardwareType;
        if (!primaryOnly || kind == HardwareType.Cpu || ReferenceEquals(hardware, primaryGpu))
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

        if (!primaryOnly)
        {
            foreach (IHardware child in hardware.SubHardware)
                ReadDevice(child, devices, primaryGpu, primaryOnly);
        }
    }

    private static void AddProcessor(List<Sample> samples, DeviceReading? device, bool driverMissing)
    {
        string name = DisplayName(device?.Hardware, "İşlemci");
        const string componentKey = "cpu";
        ISensor[] sensors = device?.Sensors ?? [];
        bool available = device?.Available ?? false;
        Add(samples, Metrics.CpuTemperature, componentKey, name, "Sıcaklık", "°C", available && !driverMissing,
            Find(sensors, SensorType.Temperature,
                "Core (Tctl/Tdie)", "Core (Tdie)", "CPU Package", "Core (Tctl)", "CPU (Tctl/Tdie)",
                "Core Average", "Core Max", "CCD1 (Tdie)", "CCD2 (Tdie)"));
        Add(samples, Metrics.CpuPower, componentKey, name, "Paket gücü", "W", available && !driverMissing,
            Find(sensors, SensorType.Power, "Package", "CPU Package", "CPU Package Power"));
        Add(samples, Metrics.CpuLoad, componentKey, name, "Kullanım", "%", available,
            Find(sensors, SensorType.Load, "CPU Total", "Total CPU"));
        float? avgClock = available ? AverageCpuClock(sensors) : null;
        samples.Add(new Sample(Metrics.CpuClock, componentKey, name, "Saat hızı", "MHz", avgClock));
    }

    private static void AddGraphics(List<Sample> samples, string key, DeviceReading device)
    {
        string name = DisplayName(device.Hardware, "GPU");
        ISensor[] sensors = device.Sensors;
        bool available = device.Available;
        Add(samples, $"{key}-temperature", key, name, "Sıcaklık", "°C", available,
            Find(sensors, SensorType.Temperature, "GPU Core", "GPU Temperature", "GPU Package", "GPU Hot Spot"));
        Add(samples, $"{key}-hotspot", key, name, "Hot Spot", "°C", available,
            Find(sensors, SensorType.Temperature, "GPU Hot Spot"));
        Add(samples, $"{key}-power", key, name, "Paket gücü", "W", available,
            Find(sensors, SensorType.Power, "GPU Package", "GPU Total Board Power", "GPU Power", "GPU PPT"));
        Add(samples, $"{key}-load", key, name, "Kullanım", "%", available,
            Find(sensors, SensorType.Load, "GPU Core", "GPU Total", "GPU Usage", "D3D 3D"));
        Add(samples, $"{key}-clock", key, name, "Saat hızı", "MHz", available,
            Find(sensors, SensorType.Clock, "GPU Core"));
        Add(samples, $"{key}-memory-clock", key, name, "Bellek saati", "MHz", available,
            Find(sensors, SensorType.Clock, "GPU Memory"));

        ISensor? vramUsedSensor = Find(sensors, SensorType.SmallData, "GPU Memory Used");
        ISensor? vramTotalSensor = Find(sensors, SensorType.SmallData, "GPU Memory Total");
        float? vramUsed = ReadSensorValue(available, vramUsedSensor) is float usedMiB ? usedMiB / 1024f : null;
        float? vramTotal = ReadSensorValue(available, vramTotalSensor) is float totalMiB && totalMiB > 0f
            ? totalMiB / 1024f : null;
        samples.Add(new Sample($"{key}-vram-used", key, name, "VRAM", "GiB", vramUsed,
            vramUsedSensor?.Identifier.ToString(), Capacity: vramTotal));
        samples.Add(new Sample($"{key}-vram-total", key, name, "Toplam VRAM", "GiB", vramTotal,
            vramTotalSensor?.Identifier.ToString()));

        Add(samples, $"{key}-fan", key, name, "Fan", "%", available,
            Find(sensors, SensorType.Control, "GPU Fan", "GPU Fan 1"));
    }

    private static void AddMemory(List<Sample> samples)
    {
        RamBreakdown breakdown = WindowsMemory.GetBreakdown();
        if (breakdown.TotalGiB > 0)
        {
            float totalGiB = (float)breakdown.TotalGiB;
            samples.Add(new Sample(Metrics.RamLoad, "ram", "RAM", "Kullanım", "%", (float)breakdown.LoadPercent));
            samples.Add(new Sample(Metrics.RamUsed, "ram", "RAM", "Kullanılan bellek", "GiB",
                (float)breakdown.UsedGiB, Capacity: totalGiB));
            samples.Add(new Sample(Metrics.RamStandby, "ram", "RAM", "Önbellek (Standby)", "GiB",
                (float)breakdown.StandbyGiB));
            samples.Add(new Sample(Metrics.RamFree, "ram", "RAM", "Boş bellek", "GiB",
                (float)breakdown.FreeGiB));
            return;
        }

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

    private static void AddBattery(List<Sample> samples, List<DeviceReading> devices)
    {
        DeviceReading? battery = FindDevice(devices, device => device.Hardware.HardwareType == HardwareType.Battery);
        if (battery is not DeviceReading batteryDevice)
            return;

        string name = DisplayName(batteryDevice.Hardware, "Pil");
        const string componentKey = "battery";
        ISensor[] sensors = batteryDevice.Sensors;
        bool available = batteryDevice.Available;

        Add(samples, Metrics.BatteryCharge, componentKey, name, "Şarj seviyesi", "%", available,
            Find(sensors, SensorType.Level, "Charge Level"));

        ISensor? chargeRate = Find(sensors, SensorType.Power, "Charge Rate");
        ISensor? dischargeRate = Find(sensors, SensorType.Power, "Discharge Rate");
        float? chargePower = ReadSensorValue(available, chargeRate);
        float? dischargePower = ReadSensorValue(available, dischargeRate);
        float? netPower = (chargePower, dischargePower) switch
        {
            (float c, _) when c > 0f => c,
            (_, float d) when d > 0f => -d,
            (float c, _) => c,
            (_, float d) => -d,
            _ => null
        };
        samples.Add(new Sample(Metrics.BatteryPower, componentKey, name, "Pil gücü", "W", netPower,
            (chargeRate ?? dischargeRate)?.Identifier.ToString()));

        Add(samples, Metrics.BatteryWear, componentKey, name, "Pil aşınması", "%", available,
            Find(sensors, SensorType.Level, "Degradation Level"));
    }

    private static float? AverageCpuClock(ISensor[] sensors)
    {
        double sum = 0;
        int count = 0;
        foreach (ISensor sensor in sensors)
        {
            if (sensor.SensorType == SensorType.Clock &&
                !string.Equals(sensor.Name, "Bus Speed", StringComparison.OrdinalIgnoreCase) &&
                sensor.Value is float value && float.IsFinite(value) && value > 0f)
            {
                sum += value;
                count++;
            }
        }

        return count > 0 ? (float)(sum / count) : null;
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
        IsGpu(hardware.HardwareType);

    private static float? ReadSensorValue(bool available, ISensor? sensor) =>
        available && sensor is not null &&
        (!RequiresFreshSample(sensor.Hardware) || sensor.Min.HasValue) ? sensor.Value : null;

    private static void Add(List<Sample> samples, string key, string componentKey, string component, string label, string unit,
        bool available, ISensor? sensor)
    {
        samples.Add(new Sample(key, componentKey, component, label, unit, ReadSensorValue(available, sensor),
            sensor?.Identifier.ToString()));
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
