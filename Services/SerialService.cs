using System.Diagnostics;
using System.IO.Ports;
using TeensyMixer.Models;
using TeensyMixer.Protocol;

namespace TeensyMixer.Services;

public class SerialService
{
    private SerialPort? _port;

    public bool IsConnected =>
        _port != null &&
        _port.IsOpen;

    public event Action<int[]>? FadersReceived;

    public event Action<int>? ButtonPressed;

    public void Connect(string portName)
    {
        if (IsConnected)
            return;

        _port = new SerialPort(portName, 115200);

        _port.NewLine = "\n";

        _port.Open();

        Task.Run(ReadLoop);
    }

    public void Disconnect()
    {
        try
        {
            if (_port != null)
            {
                _port.Close();
                _port.Dispose();
                _port = null;
            }
        }
        catch
        {
        }
    }

    private void ReadLoop()
    {
        while (_port != null &&
               _port.IsOpen)
        {
            try
            {
                string? line =
                    _port.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                ProcessLine(line);
            }
            catch
            {
                Disconnect();
                break;
            }
        }
    }

    private void ProcessLine(string line)
    {
        int index =
            line.IndexOf('=');

        if (index < 0)
            return;

        string command =
            line[..index];

        string value =
            line[(index + 1)..];

        switch (command)
        {
            case ProtocolCommands.Levels:
                ProcessLevels(value);
                break;

            case ProtocolCommands.Button:
                ProcessButton(value);
                break;
        }
    }

    private void ProcessButton(string value)
    {
        if (!int.TryParse(value, out int channel))
            return;

        ButtonPressed?.Invoke(channel);
    }

    private void ProcessLevels(string value)
    {
        Debug.WriteLine($"LEVELS: {value}");

        var values =
            value.Split('|')
                 .Select(x =>
                 {
                     int.TryParse(
                         x,
                         out int v);

                     return v;
                 })
                 .ToArray();

        if (values.Length > 0)
        {
            FadersReceived?.Invoke(values);
        }
    }

    public void Send(string text)
    {
        try
        {
            if (_port != null &&
                _port.IsOpen)
            {
                _port.WriteLine(text);
            }
        }
        catch
        {
        }
    }

    public void SendProfile(string profile)
    {
        Send($"PROFILE={profile}");
    }

    public void SendNames(IEnumerable<string> names)
    {
        Send($"NAMES={string.Join("|", names)}");
    }

    public void SendState(IEnumerable<ChannelModel> channels)
    {
        string state = string.Join("|",
            channels.Select(c =>
                $"{(c.Muted ? 1 : 0)}{(c.Solo ? 1 : 0)}"));

        Send($"STATE={state}");
    }

    public void SendBrightness(int brightness)
    {
        Send($"BRIGHTNESS={brightness}");
    }

    public void SendMessage(string message)
    {
        Send($"MESSAGE={message}");
    }

}