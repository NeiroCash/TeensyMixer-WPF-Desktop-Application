using System.Windows;
using System.Windows.Input;
using TeensyMixer.ViewModels;

namespace TeensyMixer;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        DataContext = new MainViewModel();
        UpdateProfileButtons();
    }

    private MainViewModel VM => (MainViewModel)DataContext;

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            this.DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        this.WindowState = this.WindowState == WindowState.Maximized ?
                           WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        this.Close();
    }

    private void UpdateProfileButtons()
    {
        GamingButton.Style = (Style)FindResource("TopBarButtonStyle");
        StreamingButton.Style = (Style)FindResource("TopBarButtonStyle");
        MusicButton.Style = (Style)FindResource("TopBarButtonStyle");

        switch (VM.CurrentProfile)
        {
            case "Gaming":
                GamingButton.Style = (Style)FindResource("ActiveProfileButtonStyle");
                break;
            case "Streaming":
                StreamingButton.Style = (Style)FindResource("ActiveProfileButtonStyle");
                break;
            case "Music":
                MusicButton.Style = (Style)FindResource("ActiveProfileButtonStyle");
                break;
        }
    }

    private void Gaming_Click(object sender, RoutedEventArgs e)
    {
        VM.LoadProfile("Gaming");
        VM.CurrentProfile = "Gaming";
        VM.SendProfileToTeensy("Gaming");
        UpdateProfileButtons();
    }

    private void Streaming_Click(object sender, RoutedEventArgs e)
    {
        VM.LoadProfile("Streaming");
        VM.CurrentProfile = "Streaming";
        VM.SendProfileToTeensy("Streaming");
        UpdateProfileButtons();
    }

    private void Music_Click(object sender, RoutedEventArgs e)
    {
        VM.LoadProfile("Music");
        VM.CurrentProfile = "Music";
        VM.SendProfileToTeensy("Music");
        UpdateProfileButtons();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        VM.SaveProfile(VM.CurrentProfile);
        UpdateProfileButtons();
    }

    private void Slider_PreviewMouseWheel(
    object sender,
    MouseWheelEventArgs e)
    {
        if (sender is not System.Windows.Controls.Slider slider)
            return;

        if (e.Delta > 0)
            slider.Value += 1;
        else
            slider.Value -= 1;

        e.Handled = true;
    }

}