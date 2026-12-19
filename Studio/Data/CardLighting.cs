using System.IO;
using System.Text.Json;

namespace ExpansionStore.App.Data;

public sealed record CardLighting(
    string Preset = "Studio",
    int Brightness = 100,
    int Fill = 60,
    int Rim = 40,
    int Horizontal = 25,
    int Vertical = 35,
    string Colour = "Neutral"
)
{
    private static string FileName => Path.Combine(AppSettings.Folder, "lighting.json");

    public static CardLighting Current { get; set; } = Load();

    public static CardLighting ForPreset(string name)
    {
        switch (name)
        {
            case "Original":
                return new CardLighting("Original");
            case "Soft":
                return new CardLighting("Soft", 90, 85, 20, 15, 20);
            case "Bright":
                return new CardLighting("Bright", 145, 80, 45, 15, 25);
            case "Dramatic":
                return new CardLighting("Dramatic", 125, 15, 95, 60, 40);
            default:
                return new CardLighting();
        }
    }

    public static CardLighting Load()
    {
        try
        {
            if (File.Exists(FileName))
            {
                CardLighting? saved = JsonSerializer.Deserialize<CardLighting>(File.ReadAllText(FileName));
                if (saved != null && saved.Preset != "Custom")
                {
                    return ForPreset(saved.Preset);
                }
                if (saved != null)
                {
                    return saved with
                    {
                        Brightness = Math.Clamp(saved.Brightness, 0, 250),
                        Fill = Math.Clamp(saved.Fill, 0, 150),
                        Rim = Math.Clamp(saved.Rim, 0, 150),
                        Horizontal = Math.Clamp(saved.Horizontal, -90, 90),
                        Vertical = Math.Clamp(saved.Vertical, -60, 90),
                        Colour = saved.Colour is "Warm" or "Cool" ? saved.Colour : "Neutral",
                    };
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new CardLighting();
        }
        return new CardLighting();
    }

    public void Save()
    {
        Directory.CreateDirectory(AppSettings.Folder);
        File.WriteAllText(FileName, JsonSerializer.Serialize(this));
    }
}
