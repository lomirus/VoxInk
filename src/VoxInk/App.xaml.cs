using Microsoft.UI.Xaml;

namespace VoxInk;

public sealed partial class App : Application
{
    Mutex? instance;
    MainWindow? window;
    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var smoke = Environment.GetCommandLineArgs().Contains("--smoke");
        instance = new Mutex(true, smoke ? @"Local\VoxInk.Preview" : @"Local\VoxInk.1", out var first);
        if (!first)
        {
            instance.Dispose();
            Exit();
            return;
        }

        DisplayLanguage.Initialize(smoke);
        window = new MainWindow();
        window.Closed += (_, _) => instance.Dispose();
        window.Start(smoke);
    }
}
