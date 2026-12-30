using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class SettingsView : UserControl
{
    internal SettingsViewModel Vm { get; } = new();
    internal StartupOptions Startup { get; } = new(Assets.Root);
    internal Button BackButton => backButton;
    internal event Action? BackRequested;
    internal event Action? ExitRequested;

    internal event Action? LanguageChanged;

    public SettingsView()
    {
        InitializeComponent();
        language.SelectedIndex = (int)DisplayLanguage.Choice;
        language.SelectionChanged += ChangeLanguage;
        if (Environment.GetCommandLineArgs().Contains("--smoke")) return;
        tray.IsChecked = Startup.InTray;
        autoLoad.IsChecked = Startup.LoadModel;
        try { login.IsChecked = Startup.AtLogin; }
        catch (Exception ex)
        {
            login.IsEnabled = false;
            ShowStartupError(ex);
        }
    }

    void ShowStartupError(Exception ex)
    {
        startupError.Text = ex.Message;
        startupError.Visibility = Visibility.Visible;
    }

    void ChangeStartup(object sender, RoutedEventArgs e)
    {
        if (Environment.GetCommandLineArgs().Contains("--smoke")) return;
        var box = (CheckBox)sender;
        bool enabled = box.IsChecked == true;
        try
        {
            if (box == login) Startup.AtLogin = enabled;
            else if (box == tray) Startup.InTray = enabled;
            else Startup.LoadModel = enabled;
            if (login.IsEnabled) startupError.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            box.IsChecked = !enabled;
            ShowStartupError(ex);
        }
    }

    internal void SelectLanguage(LanguageChoice choice) => language.SelectedIndex = (int)choice;

    private void ChangeLanguage(object sender, SelectionChangedEventArgs e)
    {
        if (language.SelectedIndex < 0 || language.SelectedIndex == (int)DisplayLanguage.Choice) return;
        var choice = (LanguageChoice)language.SelectedIndex;
        try
        {
            if (!Environment.GetCommandLineArgs().Contains("--smoke")) DisplayLanguage.Save(choice);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            language.SelectedIndex = (int)DisplayLanguage.Choice;
            Vm.Feedback = Strings.SaveLanguageError;
            return;
        }
        DisplayLanguage.Apply(choice);
        Vm.RefreshLanguage();
        Bindings.Update();
        LanguageChanged?.Invoke();
    }

    private void Back(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
    private void ExitApp(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
    private void ArrangeKeys(object sender, SizeChangedEventArgs e) =>
        ((StackPanel)sender).Orientation = e.NewSize.Width < 350 ? Orientation.Vertical : Orientation.Horizontal;
}
