using CommunityToolkit.Mvvm.ComponentModel;
using System.Diagnostics;
using TeensyMixer.Services;

namespace TeensyMixer.Models;

public partial class ChannelModel : ObservableObject
{
    private readonly AudioService _audioService;
    public Action? ConfigChanged;
    public ChannelModel(AudioService audioService)
    {
        _audioService = audioService;
    }

    [ObservableProperty]
    private string processName = "Empty";

    partial void OnProcessNameChanged(string value)
    {
     ConfigChanged?.Invoke();
    }

    partial void OnVolumeChanged(double value)
    {
        if (string.IsNullOrWhiteSpace(ProcessName))
            return;

        if (ProcessName == "Empty")
            return;

        if (ProcessName == "⚙ Open...")
            return;

        if (ProcessName == "🖥 Master Volume")
        {
            _audioService.SetMasterVolume(
                (float)value);

            return;
        }

        if (ProcessName == "🔔 System Sounds")
        {
            _audioService.SetSystemSoundsVolume(
                (float)value);

            return;
        }

        if (ProcessName.StartsWith("🎸 "))
        {
            string device =
                ProcessName.Replace("🎸 ", "");

            _audioService.SetRecordingDeviceVolume(
                device,
                (float)value);

            return;
        }

        _audioService.SetApplicationVolume(
            ProcessName,
            (float)value);
    }

    [ObservableProperty]
    private double volume = 50;

    partial void OnMutedChanged(bool value)
    {
        if (ProcessName != "Empty")
        {
            _audioService.SetApplicationMute(ProcessName, value);
        }
    }

    private ProcessItem? _selectedProcess;

    [ObservableProperty]
    private bool muted;

    [ObservableProperty]
    private bool solo;

    [ObservableProperty]
    private double peakLevel;

    [ObservableProperty]
    private int peakSegments;
}