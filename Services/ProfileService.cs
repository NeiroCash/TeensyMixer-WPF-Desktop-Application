using System.IO;
using System.Text.Json;
using TeensyMixer.Models;

namespace TeensyMixer.Services;

public static class ProfileService
{
    private const string Folder = "Profiles";

    public static void Save(
        string name,
        List<string> processes)
    {
        Directory.CreateDirectory(Folder);

        var profile = new ProfileModel
        {
            Name = name,
            Processes = processes
        };

        var json =
            JsonSerializer.Serialize(
                profile,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

        File.WriteAllText(
            Path.Combine(Folder, $"{name}.json"),
            json);
    }

    public static ProfileModel? Load(
        string name)
    {
        string file =
            Path.Combine(Folder, $"{name}.json");

        if (!File.Exists(file))
            return null;

        return JsonSerializer.Deserialize<ProfileModel>(
            File.ReadAllText(file));
    }
}