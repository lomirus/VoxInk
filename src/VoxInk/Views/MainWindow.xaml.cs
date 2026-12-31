using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using WinRT.Interop;

namespace VoxInk;

public sealed partial class MainWindow : Window
{
    readonly MainViewModel Vm = new();
    Desktop desktop = null!;
    readonly Assets files = new();
    readonly DownloadSession session;
    readonly Speech speech = new();
    readonly CancellationTokenSource lifetime = new();
    CancellationTokenSource? preparing;
    nint handle;
    readonly TrayNotice notice = new();
    bool busy, exiting;
    bool selecting, updatingChoices, configured, editing, engineFailed, discardRequested;
    ModelVariant active = null!;

    public MainWindow()
    {
        session = new(files);
        InitializeComponent();
        settings.BackRequested += () => TryGoBack();
        root.AddHandler(UIElement.PointerPressedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler(OnPointerPressed), true);
        settings.ExitRequested += Quit;
        root.Language = DisplayLanguage.Tag;
        settings.LanguageChanged += RefreshLanguage;
    }

    internal void Start(bool smoke)
    {
        handle = WindowNative.GetWindowHandle(this);
        desktop = new Desktop(handle, () => Open(false), () => Open(true), () => DispatcherQueue.TryEnqueue(Quit), press => DispatcherQueue.TryEnqueue(() => Record(press)), TryGoBack);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "VoxInk.ico"));
        AppWindow.Closing += (_, e) =>
        {
            if (exiting || !desktop.Tray) return;
            e.Cancel = true;
            AppWindow.Hide();
            if (!smoke) notice.TryShow(Assets.Root, desktop.NotifyTray);
        };
        Closed += (_, _) =>
        {
            exiting = true; lifetime.Cancel(); preparing?.Cancel(); desktop.Dispose(); speech.Dispose();
        };
        Layout();
        // Adopt an existing paused task from versions without a per-file approval record.
        if (!smoke && source.SelectedIndex >= 0 && File.Exists(Assets.PendingFile) &&
            !session.HasApproval && files.CanResume(gpu.SelectedIndex == 0))
        {
            session.RememberPause(gpu.SelectedIndex == 0, source.SelectedIndex == 0);
        }
        if (smoke) ConfigurePreview();
        var scale = Desktop.GetDpiForWindow(handle) / 96d;
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        int w = Math.Min(area.Width, (int)(800 * scale)), h = Math.Min(area.Height, (int)(738 * scale));
        AppWindow.MoveAndResize(new(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h));
        if (smoke || !desktop.Tray || !settings.Options.InTray) Activate();
        if (smoke) RunPreview();
        else if (settings.Options.LoadModel && configured && !editing && !Vm.Paused)
            LoadOnStartup();
    }

    async void LoadOnStartup()
    {
        await PrepareModel(automatic: true);
        if (!exiting && !desktop.Registered && !AppWindow.IsVisible) Show();
    }
    private void RefreshLanguage()
    {
        root.Language = DisplayLanguage.Tag;
        Bindings.Update();
        IconButton(cancel, "\uE711", Strings.CancelDownload);
        Vm.SetStage(configured, editing, files.Selected.Label);
        if (busy) UpdateDictationHint();
        else Hint();
        if (preparing != null || selecting)
        {
            Vm.RefreshPlan();
            if (selecting) State("\uE72C", Strings.Verifying, Strings.VerifyLocal);
            else if (bar.IsIndeterminate)
            {
                IconButton(start, "\uE711", Strings.CancelLoading);
                State("\uE72C", Strings.Loading, Strings.LoadingModel);
            }
            else
            {
                IconButton(start, "\uE769", Strings.PauseDownload);
                State("", Strings.Downloading, Strings.Downloading);
            }
            SetProgressDescription();
        }
        else if (Vm.Paused)
        {
            Vm.RefreshPlan();
            SetProgressDescription();
            State("", Strings.Paused, Strings.Paused);
            IconButton(start, "\uE768", Strings.Resume);
        }
        else if (speech.Running || readyPreview)
        {
            IconButton(start, "\uE71A", Strings.Unload);
            State("\uE73E", Strings.Ready, Strings.ReadyHint);
        }
        else Idle();
    }

    void Open(bool settings) => DispatcherQueue.TryEnqueue(() => { Navigate(settings); Show(); });
    void Show() { AppWindow.Show(); Activate(); Desktop.SetForegroundWindow(handle); }
    void Quit() { exiting = true; Close(); }
    void Hint()
    {
        if (!configured || editing) { Vm.Hint = editing ? Strings.ManageHint : Strings.SetupHint; return; }
        var key = desktop.Binding.Label;
        Vm.Hint = desktop.Registered ? string.Format(Strings.HoldHint, key) : string.Format(Strings.LoadHint, key);
    }
    void OnPointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        var properties = e.GetCurrentPoint(root).Properties;
        if (properties.PointerUpdateKind == Microsoft.UI.Input.PointerUpdateKind.XButton1Pressed && TryGoBack())
            e.Handled = true;
    }

    bool TryGoBack()
    {
        if (exiting || root.XamlRoot == null || VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot).Count != 0)
            return false;
        if (settings.Visibility == Visibility.Visible)
            Navigate(false);
        else if (editing && modelBackButton.IsEnabled && !busy && !selecting && preparing == null)
            ReturnToDictation();
        else
            return false;
        return true;
    }

    void OpenSettings(object sender, RoutedEventArgs e) => Navigate(true);
    void Navigate(bool showSettings)
    {
        if (showSettings)
        {
            settings.Vm.Load(desktop.Binding, shortcut =>
            {
                if (busy) throw new InvalidOperationException(Strings.WaitForDictation);
                desktop.Change(shortcut);
                Hint();
            });
        }
        home.Visibility = showSettings ? Visibility.Collapsed : Visibility.Visible;
        settings.Visibility = showSettings ? Visibility.Visible : Visibility.Collapsed;
        view.ChangeView(null, 0, null, true);
    }
    void ShowStage()
    {
        Vm.SetStage(configured, editing, files.Selected.Label);
        bool setup = Vm.Setup;
        engineChoice.Visibility = configured || engineFailed ? Visibility.Visible : Visibility.Collapsed;
        history.Visibility = !setup && copy.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        practice.Visibility = !setup && !copy.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        settingsButton.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        modelBackButton.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        manage.Visibility = configured && !editing ? Visibility.Visible : Visibility.Collapsed;
        activeLabel.Visibility = setup ? Visibility.Collapsed : Visibility.Visible;
        manage.IsEnabled = preparing == null && !busy;
        Hint();
    }
    void Layout()
    {
        active = files.Selected;
        if (File.Exists(Assets.PendingFile)) files.Selected = ModelVariant.Read(Assets.PendingFile);
        SelectVariant(files.Selected);
        scaleChoice.SelectionChanged += VariantChanged;
        precisionChoice.SelectionChanged += VariantChanged;
        void ArrangeChoices(bool narrow)
        {
            choices.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            choices.ColumnSpacing = narrow ? 0 : 24;
            Grid.SetRow(precisionGroup, narrow ? 1 : 0);
            Grid.SetColumn(precisionGroup, narrow ? 0 : 1);
        }
        ArrangeChoices(false);
        choices.SizeChanged += (_, args) => ArrangeChoices(args.NewSize.Width < 410);
        gpu.SelectedIndex = Devices.UseCuda() ? 0 : 1;
        bool local = active.Files.All(a => File.Exists(Path.Combine(files.ModelFolder(active), a.Name))) && Assets.Server(gpu.SelectedIndex == 0) != null;
        configured = local && File.Exists(Path.Combine(Assets.Root, "configured"));
        editing = configured && files.Selected != active;
        source.SelectedIndex = DownloadSession.SavedSource();
        gpu.SelectionChanged += (_, _) => Idle();
        source.SelectionChanged += (_, _) => Idle();
        Vm.Folder = files.Folder;
        IconButton(cancel, "\uE711", Strings.CancelDownload);
        ShowStage();
        Idle();
        ExtendsContentIntoTitleBar = true;
        title.IconSource = new BitmapIconSource
        {
            UriSource = new Uri(Path.Combine(AppContext.BaseDirectory, "VoxInk.ico")),
            ShowAsMonochrome = false
        };
        SetTitleBar(title);
        var caption = AppWindow.TitleBar;
        caption.ButtonBackgroundColor = caption.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
        void SyncCaption()
        {
            caption.ButtonForegroundColor = title.Foreground is SolidColorBrush ink ? ink.Color : null;
        }
        root.Loaded += (_, _) => SyncCaption();
        root.ActualThemeChanged += (_, _) => root.DispatcherQueue.TryEnqueue(SyncCaption);
    }
    static void IconButton(Button button, string glyph, string label)
    {
        button.Style = (Style)Application.Current.Resources[glyph == "\uE896" ? "AccentButtonStyle" : "SubtleButtonStyle"];
        button.Width = 36; button.Height = 34; button.Padding = new(0);
        button.Content = new FontIcon { Glyph = glyph, FontSize = 16 };
        ToolTipService.SetToolTip(button, label);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, label);
    }
    void State(string glyph, string label, string detail = "")
    {
        stateIcon.Visibility = glyph.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        stateIcon.Glyph = glyph;
        ToolTipService.SetToolTip(stateIcon, label);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(stateIcon, label);
        Vm.Status = detail;
    }
    void CopyResult(object sender, RoutedEventArgs e)
    {
        var data = new DataPackage();
        data.SetText((Button)sender == copyRaw ? Vm.RawResult : Vm.Result);
        Clipboard.SetContent(data);
        Vm.Status = Strings.Copied;
    }
}
