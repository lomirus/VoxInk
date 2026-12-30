using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class MainWindow
{
    bool variantPreview, readyPreview, options, pausedPreview;
    void ConfigurePreview()
    {
        variantPreview = Environment.GetCommandLineArgs().Contains("--small");
        if (variantPreview)
        {
            configured = false; editing = false;
            scaleChoice.SelectedIndex = 1; precisionChoice.SelectedIndex = 1;
            source.SelectedIndex = 1; ShowStage(); Idle();
        }
        options = Environment.GetCommandLineArgs().Contains("--settings");
        readyPreview = Environment.GetCommandLineArgs().Contains("--ready");
        if (readyPreview) { configured = true; editing = false; ShowStage(); manage.IsEnabled = true; start.IsEnabled = true; State("\uE73E", Strings.Ready, Strings.ReadyHint); IconButton(start, "\uE71A", Strings.Unload); Vm.Hint = string.Format(Strings.HoldHint, desktop.Binding.Label); }
        if (readyPreview && Environment.GetCommandLineArgs().Contains("--result"))
        {
            Vm.SetTranscript(Strings.Sample, true, true);
            copy.IsEnabled = true; history.Visibility = Visibility.Visible; practice.Visibility = Visibility.Collapsed;
        }
        if (options) Navigate(true);
        pausedPreview = Environment.GetCommandLineArgs().Contains("--paused");
        if (pausedPreview)
        {
            configured = false; editing = false; ShowStage();
            Idle(true);
            Bindings.Update();
            var snapshot = files.Plan(gpu.SelectedIndex == 0, source.SelectedIndex == 0);
            if (bar.Visibility != Visibility.Visible || !bar.ShowPaused || Math.Abs(bar.Value - 100d * snapshot.Available / snapshot.Size) > 0.001) Environment.ExitCode = 2;
            if (stateIcon.Visibility != Visibility.Collapsed || percentage.Text.Length == 0 || status.Text != Strings.Paused ||
                downloadDetail.Visibility != Visibility.Collapsed || ToolTipService.GetToolTip(cancel)?.ToString() != Strings.CancelDownload ||
                ToolTipService.GetToolTip(start)?.ToString() != Strings.Resume) Environment.ExitCode = 2;
            if (snapshot.Available == 0 || snapshot.Total == 0) TransferProgress(snapshot, 93700000, true);
        }
        ((FrameworkElement)Content).RequestedTheme = Environment.GetCommandLineArgs().Contains("--dark") ? ElementTheme.Dark : ElementTheme.Light;
    }
    void RunPreview()
    {
        if (Environment.GetCommandLineArgs().Contains("--about-test"))
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                try
                {
                    await Task.Delay(300);
                    Navigate(true);
                    var dialog = new AboutDialog { XamlRoot = Content.XamlRoot, RequestedTheme = root.ActualTheme };
                    var operation = dialog.ShowAsync();
                    await Task.Delay(650);
                    await CapturePreview((UIElement)dialog.Content, 0, $"about-{DisplayLanguage.Tag}.png");
                    dialog.Hide();
                    await operation;
                }
                catch (Exception ex)
                {
                    File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "about-error.txt"), ex.ToString());
                    Environment.ExitCode = 2;
                }
                Quit();
            });
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--history-test"))
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                await Task.Delay(300);
                var log = new List<string>();
                foreach (int lines in new[] { 1, 2, 5, 6, 20, 1 })
                {
                    Vm.SetTranscript(string.Join("\n", Enumerable.Repeat(Strings.Sample, lines)), true, true);
                    await Task.Delay(100);
                    var height = history.ActualHeight;
                    int changes = 0;
                    void OnSize(object sender, SizeChangedEventArgs e)
                    {
                        if (e.NewSize.Height != e.PreviousSize.Height) changes++;
                    }
                    history.SizeChanged += OnSize;
                    foreach (var state in new[] { "MouseIndicator", "MouseIndicatorFull", "NoIndicator", "MouseIndicator", "NoIndicator" })
                    {
                        bool over = state != "NoIndicator";
                        if (!VisualStateManager.GoToState(rawView, state, true) ||
                            !VisualStateManager.GoToState(copyRaw, over ? "PointerOver" : "Normal", true) ||
                            !VisualStateManager.GoToState(transcriptView, state, true) ||
                            !VisualStateManager.GoToState(copy, over ? "PointerOver" : "Normal", true))
                            Environment.ExitCode = 2;
                        await Task.Delay(90);
                    }
                    history.SizeChanged -= OnSize;
                    bool overflow = transcriptView.ScrollableHeight > 0;
                    log.Add($"{lines} lines: height={height}, changes={changes}, scrollable={overflow}, scrollbar={transcriptView.ComputedVerticalScrollBarVisibility}");
                    if (changes != 0 || (lines == 20 && (!overflow || rawView.ScrollableHeight <= 0)) ||
                        (!overflow && transcriptView.ComputedVerticalScrollBarVisibility != Visibility.Collapsed))
                        Environment.ExitCode = 2;
                }
                File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "history-test.txt"), log);
                Quit();
            });
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--language-test"))
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                await Task.Delay(300);
                var progress = bar.Value;
                var transcript = Vm.Result;
                Navigate(true);
                settings.Vm.KeyIndex = 1;
                settings.Vm.ModifierIndex = 2;
                foreach (var choice in new[] { LanguageChoice.SimplifiedChinese, LanguageChoice.English })
                {
                    settings.SelectLanguage(choice);
                    await Task.Delay(250);
                    bool en = choice == LanguageChoice.English;
                    if (Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(settings.BackButton) != (en ? "Back" : "返回") ||
                        Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(settingsButton) != (en ? "Settings" : "设置") ||
                        settings.Vm.ModifierIndex != 2 || settings.Vm.KeyIndex != 1 || Vm.Result != transcript ||
                        (pausedPreview && (bar.Value != progress || !bar.ShowPaused || status.Text != (en ? "Paused" : "已暂停"))) ||
                        (readyPreview && Vm.Heading != (en ? "Dictation" : "语音听写"))) Environment.ExitCode = 2;
                    await CapturePreview(Content, 380, en ? "settings-en.png" : "settings-zh.png");
                }
                Navigate(false);
                Quit();
            });
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--side-test"))
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                await Task.Delay(300);
                var log = new List<string>();
                async Task Check(string step, bool inSettings, bool inModels, bool forward = false)
                {
                    TrayProbe.MouseSide(handle, forward);
                    await Task.Delay(200);
                    var shown = settings.Visibility == Visibility.Visible;
                    log.Add($"{step}: settings={shown}, models={editing}");
                    if (shown != inSettings || editing != inModels) Environment.ExitCode = 2;
                }
                Navigate(true);
                await Check("forward", true, false, true);
                await Check("settings", false, false);
                ManageModels(manage, new RoutedEventArgs());
                await Task.Delay(200);
                Navigate(true);
                await Check("nested settings", false, true);
                manage.IsEnabled = false;
                await Check("disabled", false, true);
                manage.IsEnabled = true;
                await Check("models", false, false);
                await Check("home", false, false);
                File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "side-test.txt"), log);
                Quit();
            });
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--nav-test"))
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                Windows.Foundation.Rect Bounds(Button b) => b.TransformToVisual(Content)
                    .TransformBounds(new(0, 0, b.ActualWidth, b.ActualHeight));
                await Task.Delay(350);
                var before = Bounds(settingsButton);
                Navigate(true);
                await Task.Delay(350);
                var back = Bounds(settings.BackButton);
                Navigate(false);
                await Task.Delay(350);
                var after = Bounds(settingsButton);
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "navigation.txt"), $"{before} / {back} / {after}");
                if (!before.Equals(back) || !before.Equals(after) || before.Width <= 0) Environment.ExitCode = 2;
                if (readyPreview)
                {
                    ManageModels(manage, new RoutedEventArgs());
                    await Task.Delay(300);
                    var modelBack = Bounds(modelBackButton);
                    File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "navigation.txt"), $" / {modelBack}");
                    if (!modelBack.Equals(back) || modelBackButton.Visibility != Visibility.Visible ||
                        !modelBackButton.IsEnabled || settingsButton.Visibility != Visibility.Collapsed ||
                        manage.Visibility != Visibility.Collapsed) Environment.ExitCode = 2;
                    await CapturePreview(Content, 380, "manage.png");
                    BackFromModels(modelBackButton, new RoutedEventArgs());
                    await Task.Delay(300);
                    if (editing || files.Selected != active || manage.Visibility != Visibility.Visible ||
                        settingsButton.Visibility != Visibility.Visible || modelBackButton.Visibility != Visibility.Collapsed)
                        Environment.ExitCode = 2;
                }
                Quit();
            });
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--source-test"))
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                await Task.Delay(300);
                configured = false; editing = false; ShowStage();
                for (int index = 0; index < 4; index++)
                {
                    scaleChoice.SelectedIndex = index / 2;
                    precisionChoice.SelectedIndex = index % 2;
                    var v = ModelVariant.All[index];
                    if (files.Selected != v || modelSize.Text != DownloadPlan.Amount(v.Size) ||
                       !files.Model(1).EndsWith(v.Files[1].Name)) Environment.ExitCode = 2;
                }
                source.SelectedIndex = -1;
                if (!configured && (history.Visibility == Visibility.Visible || engineChoice.Visibility == Visibility.Visible ||
                    (files.Plan(gpu.SelectedIndex == 0, false).Total > 0 && start.IsEnabled))) Environment.ExitCode = 2;
                foreach (bool mirror in new[] { true, false })
                {
                    source.SelectedIndex = mirror ? 0 : 1;
                    var sample = files.Models.ToDictionary(m => m, m => m.Size);
                    sample.Add(new Asset("sample.zip", "", 780986837, true), 780986837);
                    var dialog = DownloadDialog(new DownloadPlan(mirror, sample));
                    if (dialog.DefaultButton != ContentDialogButton.Close || !origin.Text.Contains(mirror ? "modelscope.cn" : "huggingface.co"))
                        Environment.ExitCode = 2;
                    var operation = dialog.ShowAsync();
                    await Task.Delay(450);
                    await CapturePreview((UIElement)dialog.Content, 0, mirror ? "mirror-detail.png" : "source-detail.png");
                    dialog.Hide();
                    if (await operation == ContentDialogResult.Primary) Environment.ExitCode = 2;
                }
                Quit();
            });
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--tray-test")) { TrayProbe.TrayExit(this, handle); return; }
        DispatcherQueue.TryEnqueue(async () =>
        {
            await Task.Delay(1150);
            await CapturePreview(Content, 380, variantPreview ? "small.png" : readyPreview ? (copy.IsEnabled ? "result.png" : "ready.png") : pausedPreview ? "paused.png" : options ? "settings.png" : Environment.GetCommandLineArgs().Contains("--dark") ? "preview-dark.png" : "preview.png");
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smoke.txt"), $"Layout={panel.ActualWidth} Tray={desktop.Tray}"); Quit();
        });
    }
    static async Task CapturePreview(UIElement target, int width, string name)
    {
        var bitmap = new Microsoft.UI.Xaml.Media.Imaging.RenderTargetBitmap();
        await bitmap.RenderAsync(target, width, 0);
        using (var file = File.Create(Path.Combine(AppContext.BaseDirectory, name)))
        using (var stream = file.AsRandomAccessStream())
        {
            var enc = await Windows.Graphics.Imaging.BitmapEncoder.CreateAsync(Windows.Graphics.Imaging.BitmapEncoder.PngEncoderId, stream);
            var pixels = await bitmap.GetPixelsAsync();
            using var r = Windows.Storage.Streams.DataReader.FromBuffer(pixels);
            var bytes = new byte[pixels.Length]; r.ReadBytes(bytes);
            enc.SetPixelData(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied, (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, bytes);
            await enc.FlushAsync();
        }
    }
}
