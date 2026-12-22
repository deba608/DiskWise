using System.Windows.Media.Imaging;

namespace DiskWise.App.Views;

public partial class SettingsView : System.Windows.Controls.UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        var icon = new IconBitmapDecoder(new Uri("pack://application:,,,/DiskWise;component/DiskWise.ico"),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        AppIcon.Source = icon.Frames.MaxBy(frame => frame.PixelWidth);
    }
}
