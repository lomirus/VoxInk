using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class AboutDialog : ContentDialog
{
    public AboutDialog()
    {
        InitializeComponent();
        logo.UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "VoxInk.ico"));
        version.Text = string.Format(Strings.AppVersion, typeof(AboutDialog).Assembly.GetName().Version!.ToString(3));
    }
}
