using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class SettingsView : UserControl
{
    internal SettingsViewModel Vm { get; } = new();
    internal AppOptions Options { get; } = new(Assets.Root);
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
        spacing.IsChecked = Options.ChineseTypography;
        numbers.IsChecked = Options.ConvertNumbers;
        tray.IsChecked = Options.InTray;
        autoLoad.IsChecked = Options.LoadModel;
        try { login.IsChecked = Options.AtLogin; }
        catch (Exception ex)
        {
            login.IsEnabled = false;
            ShowOptionError(ex);
        }
    }

    void ShowOptionError(Exception ex)
    {
        optionError.Text = ex.Message;
        optionError.Visibility = Visibility.Visible;
    }

    void ChangeOption(object sender, RoutedEventArgs e)
    {
        if (Environment.GetCommandLineArgs().Contains("--smoke")) return;
        var box = (CheckBox)sender;
        bool enabled = box.IsChecked == true;
        try
        {
            if (box == login) Options.AtLogin = enabled;
            else if (box == tray) Options.InTray = enabled;
            else if (box == autoLoad) Options.LoadModel = enabled;
            else if (box == numbers) Options.ConvertNumbers = enabled;
            else Options.ChineseTypography = enabled;
            if (login.IsEnabled) optionError.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            box.IsChecked = !enabled;
            ShowOptionError(ex);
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

    private async void OpenAbout(object sender, RoutedEventArgs e)
    {
        var dialog = new AboutDialog { XamlRoot = XamlRoot, RequestedTheme = ActualTheme };
        await dialog.ShowAsync();
    }

    private void Back(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
    private void ExitApp(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
    private void ArrangeKeys(object sender, SizeChangedEventArgs e) =>
        ((StackPanel)sender).Orientation = e.NewSize.Width < 350 ? Orientation.Vertical : Orientation.Horizontal;
}
