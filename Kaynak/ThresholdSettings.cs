using System.Text.Json;

namespace SicaklikGosterge;

internal sealed record ThresholdSettings(int Cpu, int Gpu)
{
    public const int Minimum = 1;
    public const int Maximum = 150;
    public static readonly ThresholdSettings Default = new(85, 80);

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SicaklikGosterge", "esikler.json");

    public static ThresholdSettings Load(string path)
    {
        try
        {
            ThresholdSettings? settings = JsonSerializer.Deserialize<ThresholdSettings>(File.ReadAllText(path));
            if (settings is not null && IsValid(settings.Cpu) && IsValid(settings.Gpu))
                return settings;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // The defaults also cover first launch and a damaged settings file.
        }

        return Default;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this));
        File.Move(temporary, path, overwrite: true);
    }

    private static bool IsValid(int value) => value is >= Minimum and <= Maximum;
}
