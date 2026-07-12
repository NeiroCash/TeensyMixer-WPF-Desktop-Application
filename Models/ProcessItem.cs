using System.Windows.Media;

namespace TeensyMixer.Models;

public class ProcessItem
{
    public string Name { get; set; } = "";

    public ImageSource? Icon { get; set; }

    public override string ToString()
    {
        return Name;
    }
}