using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using TeensyMixer.Models;
using TeensyMixer.Services;
using System.Management;
using System.Text.RegularExpressions;

namespace TeensyMixer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public ObservableCollection<ChannelModel> Channels { get; set; }

    public ObservableCollection<ProcessItem> Processes { get; set; }

    public bool SoloMuted { get; set; }

    private readonly AudioService _audioService;

    private readonly SerialService _serialService;

    private readonly DispatcherTimer _peakTimer;

    private readonly DispatcherTimer _connectionTimer;

    [ObservableProperty]
    private string connectionText = "SEARCHING...";

    [ObservableProperty]
    private string connectionColor = "#FFD700";

    private void ConnectionTimer_Tick(
    object? sender,
    EventArgs e)
    {
        if (_serialService.IsConnected)
            return;

        ConnectTeensy();
    }
    public MainViewModel()
    {
        _audioService = new AudioService();

        _serialService = new SerialService();

        _serialService.FadersReceived += OnFadersReceived;
        _serialService.ButtonPressed += OnButtonPressed;

        Channels = new ObservableCollection<ChannelModel>();

        for (int i = 0; i < 6; i++)
        {
            var channel = new ChannelModel(_audioService);

            channel.ConfigChanged += SaveLastConfig;
            channel.PropertyChanged += Channel_PropertyChanged;
            Channels.Add(channel);
        }

        Processes = new ObservableCollection<ProcessItem>();

        LoadProcesses();

        LoadLastConfig();

        ConnectTeensy();

        _peakTimer = new DispatcherTimer();

        _peakTimer.Interval =
            TimeSpan.FromMilliseconds(30);

        _peakTimer.Tick += PeakTimer_Tick;

        _peakTimer.Start();

        _connectionTimer =
             new DispatcherTimer();

        _connectionTimer.Interval =
            TimeSpan.FromSeconds(2);

        _connectionTimer.Tick +=
            ConnectionTimer_Tick;

        _connectionTimer.Start();
    }

    private bool _updatingSolo;

    private void Channel_PropertyChanged(
    object? sender,
    System.ComponentModel.PropertyChangedEventArgs e)
    {
        Debug.WriteLine($"PropertyChanged: {e.PropertyName}");
        if (_updatingSolo)
            return;

        if (e.PropertyName == nameof(ChannelModel.Solo))
        {
            var soloChannel = sender as ChannelModel;

            if (soloChannel == null)
                return;

            _updatingSolo = true;

            try
            {
                if (soloChannel.Solo)
                {
                    foreach (var channel in Channels)
                    {
                        channel.Muted =
                            channel != soloChannel;
                    }
                }
                else
                {
                    foreach (var channel in Channels)
                    {
                        channel.Muted = false;
                    }
                }
                if (e.PropertyName == nameof(ChannelModel.Muted))
                {
                    SendStateToTeensy();
                }
            }
            finally
            {
                _updatingSolo = false;
            }

            SendStateToTeensy();
        }
        if (e.PropertyName == nameof(ChannelModel.ProcessName))
        {
            string names = string.Join("|",
                Channels
                    .Take(6)
                    .Select(c => c.ProcessName));

            _serialService.Send($"NAMES={names}");
        }
    }

    private string? FindTeensyPort()
    {
        try
        {
            using var searcher =
                new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PnPEntity");

            foreach (ManagementObject device in searcher.Get())
            {
                string? name =
                    device["Name"]?.ToString();

                string? deviceId =
                    device["DeviceID"]?.ToString();

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                if (string.IsNullOrWhiteSpace(deviceId))
                    continue;

                // Teensy USB VID
                if (
                     !deviceId.Contains("VID_16C0") &&
                     !name.Contains("Teensy",
                     StringComparison.OrdinalIgnoreCase)
                   )
                {
                    continue;
                }

                Match match =
                    Regex.Match(name, @"\(COM\d+\)");

                if (!match.Success)
                    continue;

                return match.Value
                    .Replace("(", "")
                    .Replace(")", "");
            }
        }
        catch
        {
        }

        return null;
    }

    [ObservableProperty]
    private string currentProfile = "Gaming";

    private void PeakTimer_Tick(object? sender, EventArgs e)
    {
        foreach (var channel in Channels)
        {
            if (string.IsNullOrWhiteSpace(channel.ProcessName))
                continue;

            if (channel.ProcessName == "Empty")
                continue;

            float peak =
    _audioService.GetApplicationPeak(
        channel.ProcessName);

            // Делаем VU более чувствительным
            peak = (float)Math.Sqrt(peak);

            channel.PeakSegments =
                Math.Clamp(
                    (int)Math.Round(peak * 12), 0, 12);
        }
    }

    private void ConnectTeensy()
    {
        try
        {
            string? port = FindTeensyPort();

            if (string.IsNullOrEmpty(port))
            {
                ConnectionText = "🔴 TEENSY NOT FOUND";
                ConnectionColor = "#FF4444";
                return;
            }

            _serialService.Connect(port);

            ConnectionText =
                $"🟢 Teensy 4.1 ({port})";

            ConnectionColor =
                "#00FF88";

            // Отправляем профиль и названия каналов
            // после подключения Teensy
            Task.Delay(500).ContinueWith(_ =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    SendProfileToTeensy(
                        CurrentProfile);
                });
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString());

            ConnectionText = "🔴 DISCONNECTED";
            ConnectionColor = "#FF4444";
        }
    }

    private void OnButtonPressed(int channel)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (channel < 0 || channel >= Channels.Count)
                return;

            Channels[channel].Muted =
                !Channels[channel].Muted;

            SendStateToTeensy();
        });
    }
    private void OnFadersReceived(int[] values)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            int count =
                Math.Min(
                    values.Length,
                    Channels.Count);

            for (int i = 0; i < count; i++)
            {
                double volume =
                    values[i] / 255.0 * 100.0;

                volume = Math.Round(volume);

                if (Math.Abs(
                    Channels[i].Volume - volume) < 1)
                {
                    continue;
                }

                Channels[i].Volume = volume;
            }
        });
    }

    private void LoadProcesses()
    {
        Processes.Clear();

        // Специальные пункты

        Processes.Add(new ProcessItem
        {
            Name = "Empty"
        });

        Processes.Add(new ProcessItem
        {
            Name = "🖥 Master Volume"
        });

        Processes.Add(new ProcessItem
        {
            Name = "🔔 System Sounds"
        });

        // Устройства записи (Line In, микрофоны и т.д.)

        foreach (var device in _audioService.GetRecordingDevices())
        {
            Processes.Add(new ProcessItem
            {
                Name = $"🎸 {device}"
            });
        }

        // Фильтр мусорных процессов Windows

        var ignoredProcesses = new[]
        {
        "audiodg",
        "svchost",
        "dwm",
        "explorer",
        "System",
        "SearchHost",
        "RuntimeBroker",
        "ShellExperienceHost",
        "TextInputHost",
        "StartMenuExperienceHost",
        "Widgets",
        "ApplicationFrameHost",
        "LockApp",
        "Registry",
        "WmiPrvSE"
    };

        var audioApps =
            _audioService
                .GetAudioApplications()
                .Where(p =>
                    !ignoredProcesses.Contains(
                        p,
                        StringComparer.OrdinalIgnoreCase))
                .OrderBy(p => p)
                .ToList();

        foreach (var process in audioApps)
        {
            Processes.Add(
                new ProcessItem
                {
                    Name = process,
                    Icon = IconService.GetProcessIcon(process)
                });
        }

        // Ручной ввод процесса

        Processes.Add(new ProcessItem
        {
            Name = "⚙ Open..."
        });
    }

    public void SaveProfile(string name)
    {
        ProfileService.Save(
            name,
            Channels
                .Select(x => x.ProcessName)
                .ToList());
    }

    public void LoadProfile(string name)
    {
        var profile =
            ProfileService.Load(name);

        if (profile == null)
            return;

        for (int i = 0;
             i < Math.Min(
                 Channels.Count,
                 profile.Processes.Count);
             i++)
        {
            Channels[i].ProcessName =
                profile.Processes[i];
        }

        SendProfileToTeensy(name);
    }

    private void SaveLastConfig()
    {
        ProfileService.Save(
            "LastConfig",
            Channels
                .Select(x => x.ProcessName)
                .ToList());
    }

    private void LoadLastConfig()
    {
        var profile =
            ProfileService.Load("LastConfig");

        if (profile == null)
            return;

        for (int i = 0;
             i < Math.Min(
                 Channels.Count,
                 profile.Processes.Count);
             i++)
        {
            Channels[i].ProcessName =
                profile.Processes[i];
        }
    }

    public void SendProfileToTeensy(string profileName)
    {
        // Профиль
        _serialService.Send(
            $"PROFILE={profileName}");

        // Названия каналов
        string names = string.Join("|",
            Channels
                .Take(6)
                .Select(c => c.ProcessName));

        _serialService.Send(
            $"NAMES={names}");

        // Состояния кнопок
        string state = string.Join("|",
            Channels
                .Take(6)
                .Select(c =>
                    $"{(c.Muted ? 1 : 0)}{(c.Solo ? 1 : 0)}"));

        _serialService.Send(
            $"STATE={state}");
    }

    private void SendStateToTeensy()
    {
        string state = string.Join("|",
            Channels
                .Take(6)
                .Select(c =>
                    $"{(c.Muted ? 1 : 0)}{(c.Solo ? 1 : 0)}"));

        _serialService.Send($"STATE={state}");
    }

}