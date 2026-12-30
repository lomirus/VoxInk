using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class SettingsView : UserControl
{
    internal SettingsViewModel Vm { get; } = new();
    internal Button BackButton => backButton;
    internal event Action? BackRequested;
    internal event Action? ExitRequested;

    internal event Action? LanguageChanged;

    public SettingsView()
    {
        InitializeComponent();
        language.SelectedIndex = (int)DisplayLanguage.Choice;
        language.SelectionChanged += ChangeLanguage;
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
