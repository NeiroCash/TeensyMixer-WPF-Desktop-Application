using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace TeensyMixer.Services;

public class AudioService
{
    private readonly MMDevice device;

    public AudioService()
    {
        var enumerator = new MMDeviceEnumerator();

        device = enumerator.GetDefaultAudioEndpoint(
            DataFlow.Render,
            Role.Multimedia);
    }

    public void SetApplicationVolume(string processName, float volume)
    {
        float normalizedVolume = Math.Clamp(volume / 100f, 0f, 1f);

        var sessions = device.AudioSessionManager.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            try
            {
                var session = sessions[i];

                if (session.GetProcessID == 0)
                    continue;

                var process = Process.GetProcessById((int)session.GetProcessID);

                Console.WriteLine(process.ProcessName);

                if (process.ProcessName.ToLower()
                    .Contains(processName.ToLower()))
                {
                    session.SimpleAudioVolume.Volume =
                        normalizedVolume;
                }
            }
            catch
            {
            }
        }
    }

    public void SetApplicationMute(string processName, bool mute)
    {
        var sessions = device.AudioSessionManager.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            try
            {
                var session = sessions[i];

                if (session.GetProcessID == 0)
                    continue;

                var process = Process.GetProcessById((int)session.GetProcessID);

                if (process.ProcessName.ToLower()
                    .Contains(processName.ToLower()))
                {
                    session.SimpleAudioVolume.Mute = mute;
                }
            }
            catch
            {
            }
        }
    }

    public float GetApplicationPeak(string processName)
    {
        var sessions = device.AudioSessionManager.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            try
            {
                var session = sessions[i];

                if (session.GetProcessID == 0)
                    continue;

                var process = Process.GetProcessById((int)session.GetProcessID);

                if (process.ProcessName.ToLower()
                    .Contains(processName.ToLower()))
                {
                    return session.AudioMeterInformation.MasterPeakValue;
                }
            }
            catch
            {
            }
        }

        return 0;
    }

    public List<string> GetAudioApplications()
    {
        var ignoredProcesses =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase)
        {
        "svchost",
        "dwm",
        "audiodg",
        "RuntimeBroker",
        "SearchHost",
        "TextInputHost",
        "ShellExperienceHost",
        "ApplicationFrameHost",
        "LockApp",
        "Widgets",
        "Registry",
        "WmiPrvSE"
        };

        return Process.GetProcesses()

            .Where(p =>
            {
                try
                {
                    return
                        !string.IsNullOrWhiteSpace(
                            p.MainWindowTitle)
                        &&
                        !ignoredProcesses.Contains(
                            p.ProcessName);
                }
                catch
                {
                    return false;
                }
            })

            .Select(p => p.ProcessName)

            .Distinct()

            .OrderBy(x => x)

            .ToList();
    }

    public List<string> GetRecordingDevices()
    {
        var result = new List<string>();

        var enumerator = new MMDeviceEnumerator();

        var devices =
            enumerator.EnumerateAudioEndPoints(
                DataFlow.Capture,
                DeviceState.Active);

        foreach (var device in devices)
        {
            result.Add(device.FriendlyName);
        }

        return result;
    }

    public void SetRecordingDeviceVolume(
    string deviceName,
    float volume)
    {
        var enumerator =
            new MMDeviceEnumerator();

        var devices =
            enumerator.EnumerateAudioEndPoints(
                DataFlow.Capture,
                DeviceState.Active);

        foreach (var device in devices)
        {
            if (device.FriendlyName.Contains(deviceName))
            {
                device.AudioEndpointVolume
                    .MasterVolumeLevelScalar =
                    volume / 100f;

                break;
            }
        }
    }
    public void SetMasterVolume(float volume)
    {
        device.AudioEndpointVolume.MasterVolumeLevelScalar =
            Math.Clamp(volume / 100f, 0f, 1f);
    }

    public void SetSystemSoundsVolume(float volume)
    {
        float normalizedVolume =
            Math.Clamp(volume / 100f, 0f, 1f);

        var sessions =
            device.AudioSessionManager.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            try
            {
                var session = sessions[i];

                if (session.GetProcessID != 0)
                    continue;

                session.SimpleAudioVolume.Volume =
                    normalizedVolume;
            }
            catch
            {
            }
        }
    }


}