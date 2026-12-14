using System.Globalization;

namespace AisType;

// Persists mission progress so a run can be continued from the title screen
internal static class SaveGame
{
    public static string? OverridePath;

    private static string FilePath => OverridePath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AIS-Type", "save.txt");

    public static void Write(int levelIndex, PlayerLoadout loadout)
    {
        try
        {
            string? directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(FilePath, string.Join(';',
                2, levelIndex, loadout.Score, loadout.Power, loadout.Drones, loadout.Spread ? 1 : 0,
                loadout.Health.ToString(CultureInfo.InvariantCulture),
                loadout.MaxHealth.ToString(CultureInfo.InvariantCulture),
                loadout.Shield.ToString(CultureInfo.InvariantCulture),
                loadout.UnlockedWeapons, loadout.Missiles));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static (int Level, PlayerLoadout Loadout)? Read()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            string[] parts = File.ReadAllText(FilePath).Trim().Split(';');
            // Version 1 had no rocket count: its fourth weapon unlock was the rocket pair
            bool version1 = parts.Length == 10 && parts[0] == "1";
            if (!version1 && (parts.Length != 11 || parts[0] != "2")) return null;
            int level = int.Parse(parts[1], CultureInfo.InvariantCulture);
            if (level < 0 || level >= Levels.All.Length) return null;
            var loadout = new PlayerLoadout(
                int.Parse(parts[2], CultureInfo.InvariantCulture),
                Math.Clamp(int.Parse(parts[3], CultureInfo.InvariantCulture), 1, 3),
                Math.Clamp(int.Parse(parts[4], CultureInfo.InvariantCulture), 0, 3),
                parts[5] == "1",
                float.Parse(parts[6], CultureInfo.InvariantCulture),
                float.Parse(parts[7], CultureInfo.InvariantCulture),
                float.Parse(parts[8], CultureInfo.InvariantCulture),
                Math.Clamp(int.Parse(parts[9], CultureInfo.InvariantCulture), 1, 3),
                version1
                    ? (parts[9] == "4" ? Simulation.MaxMissiles : 0)
                    : Math.Clamp(int.Parse(parts[10], CultureInfo.InvariantCulture), 0, Simulation.MaxMissiles));
            if (loadout.MaxHealth is < 1 or > 500 || loadout.Health < 1 || loadout.Health > loadout.MaxHealth)
                return null;
            return (level, loadout);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or OverflowException)
        {
            return null;
        }
    }

    public static void Clear()
    {
        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
