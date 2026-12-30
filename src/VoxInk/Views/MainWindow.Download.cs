using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class MainWindow
{
    DownloadPlan UpdatePlan()
    {
        var plan = files.Plan(gpu.SelectedIndex == 0, source.SelectedIndex == 0);
        var local = files.Imports.Get(files.Selected);
        Vm.SetPlan(plan, files.Selected, local, source.SelectedIndex);
        unlink.Visibility = local == null ? Visibility.Collapsed : Visibility.Visible;
        downloadLocation.Visibility = local == null ? Visibility.Visible : Visibility.Collapsed;
        downloadDetail.Visibility = Visibility.Visible;
        ToolTipService.SetToolTip(bar, null);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(bar, Strings.DownloadProgress);
        source.IsEnabled = plan.Total > 0;
        start.IsEnabled = plan.Total == 0 || source.SelectedIndex >= 0;
        return plan;
    }
    void TransferProgress(DownloadPlan plan, long available, bool paused)
    {
        Vm.SetProgress(plan, available, paused);
        bar.IsIndeterminate = false;
        bar.Visibility = Visibility.Visible;
        downloadDetail.Visibility = Visibility.Collapsed;
        SetProgressDescription();
    }
    private void SetProgressDescription()
    {
        ToolTipService.SetToolTip(bar, Vm.DownloadDetail);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(bar, Vm.DownloadDetail);
    }
    void Idle(bool paused = false)
    {
        bool cuda = gpu.SelectedIndex == 0;
        var plan = UpdatePlan();
        Vm.Paused = false;
        bar.IsIndeterminate = false;
        paused |= files.CanResume(cuda) || (plan.Total > 0 && session.HasApproval && source.SelectedIndex >= 0 && session.Matches(cuda, plan));
        bool ready = files.Models.All(a => File.Exists(Path.Combine(files.ModelFolder(files.Selected), a.Name))) && Assets.Server(cuda) != null;
        bar.Visibility = Visibility.Collapsed;
        cancel.Visibility = paused ? Visibility.Visible : Visibility.Collapsed;
        if (paused)
        {
            TransferProgress(plan, plan.Available, true);
            State("", Strings.Paused, Strings.Paused);
            IconButton(start, "\uE768", Strings.Resume);
        }
        else
        {
            State("\uE946", ready ? Strings.Installed : Strings.ModelDownload, ready ? Strings.InstalledHint : source.SelectedIndex < 0 ? Strings.ChooseSourceHint : Strings.ConfirmHint);
            IconButton(start, ready ? "\uE768" : "\uE896", ready ? Strings.LoadModel : Strings.DownloadAndLoad);
        }
    }
    async void CancelDownload(object sender, RoutedEventArgs e)
    {
        if (preparing != null)
        {
            discardRequested = true;
            start.IsEnabled = cancel.IsEnabled = false;
            preparing.Cancel();
            return;
        }
        await ConfirmDiscard();
    }
    async Task ConfirmDiscard()
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = Strings.CancelTitle,
            Content = Strings.CancelDetail,
            PrimaryButtonText = Strings.CancelDownload,
            CloseButtonText = Strings.KeepProgress,
            DefaultButton = ContentDialogButton.Close
        };
        try
        {
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            session.Discard(gpu.SelectedIndex == 0);
            Idle();
            State("\uE73E", Strings.DownloadCanceled, Strings.DownloadCanceled);
        }
        catch (Exception ex) { Vm.Status = ex.Message; }
    }
    void Reset()
    {
        desktop.Enable(false); speech.Stop();
        source.IsEnabled = choose.IsEnabled = gpu.IsEnabled = true; Idle();
        ShowStage();
    }
    ContentDialog DownloadDialog(DownloadPlan plan) =>
        new DownloadConfirmation(files.Selected.Label, plan) { XamlRoot = Content.XamlRoot };
    async void Prepare(object sender, RoutedEventArgs e)
        => await PrepareModel(automatic: false);

    async Task PrepareModel(bool automatic)
    {
        if (selecting) return;
        if (preparing != null) { start.IsEnabled = false; preparing.Cancel(); return; }
        if (speech.Running) { Reset(); Vm.Status = Strings.Unloaded; return; }
        var cuda = gpu.SelectedIndex == 0;
        DownloadPlan plan;
        try
        {
            plan = files.Plan(cuda, source.SelectedIndex == 0);
            if (automatic && plan.Total > 0) return;
            if (files.Imports.Get(files.Selected) != null && !files.Models.All(a => File.Exists(Path.Combine(files.ModelFolder(files.Selected), a.Name))))
            {
                editing = configured; ShowStage(); Idle();
                Vm.Status = Strings.MissingImport; return;
            }
            if (plan.Total > 0 && (source.SelectedIndex < 0 || (configured && !editing))) { editing = configured; ShowStage(); Idle(); return; }
            if (plan.Total > 0 && !session.Matches(cuda, plan) &&
                await DownloadDialog(plan).ShowAsync() != ContentDialogResult.Primary) return;
            if (plan.Total > 0) session.Approve(cuda, plan);
        }
        catch (Exception ex) { Vm.Status = ex.Message; return; }
        if (exiting) return;
        Reset();
        using var op = preparing = new();
        bool loading = false; discardRequested = false; manage.IsEnabled = false;
        import.IsEnabled = unlink.IsEnabled = scaleChoice.IsEnabled = precisionChoice.IsEnabled = false;
        source.IsEnabled = choose.IsEnabled = gpu.IsEnabled = false; IconButton(start, "\uE769", Strings.PauseDownload); cancel.Visibility = Visibility.Visible; State("", Strings.Downloading, Strings.Downloading); bar.Visibility = Visibility.Visible;
        TransferProgress(plan, plan.Available, false);
        var report = new Progress<Meter>(m =>
        {
            if (preparing != op || loading || op.IsCancellationRequested) return;
            if (m.Available is long bytes) TransferProgress(plan, bytes, false);
            Vm.Status = m.Label;
        });
        try
        {
            if (automatic)
            {
                cancel.Visibility = Visibility.Collapsed;
                IconButton(start, "\uE711", Strings.CancelLoading);
                State("\uE72C", Strings.Verifying, Strings.VerifyLocal);
                bar.IsIndeterminate = true;
                await LocalModels.Verify(files.Selected, files.ModelFolder(files.Selected), op.Token);
                op.Token.ThrowIfCancellationRequested();
            }
            else await session.PrepareAsync(cuda, plan, report, op.Token);
            loading = true; cancel.Visibility = Visibility.Collapsed; IconButton(start, "\uE711", Strings.CancelLoading); State("\uE72C", Strings.Loading, Strings.LoadingModel); bar.IsIndeterminate = true;
            await speech.Start(files, cuda, op.Token);
            desktop.Enable(true);
            if (!desktop.Registered) throw new IOException(string.Format(Strings.ShortcutUnavailable, desktop.Binding.Label));
            if (!automatic) session.Commit(cuda);
            active = files.Selected;
            configured = true; editing = false; ShowStage();
            IconButton(start, "\uE71A", Strings.Unload); State("\uE73E", Strings.Ready, Strings.ReadyHint);
        }
        catch (Exception ex)
        {
            if (exiting) return;
            if (loading && !op.IsCancellationRequested) engineFailed = true;
            Reset();
            if (op.IsCancellationRequested && !loading && !automatic)
            {
                session.RememberPause(cuda, plan.Mirror);
                Idle(true);
            }
            else if (op.IsCancellationRequested) Vm.Status = Strings.LoadingCanceled;
            else State("\uE7BA", Strings.Failed, ex.Message);
        }
        finally { preparing = null; bar.IsIndeterminate = false; if (!bar.ShowPaused) bar.Visibility = Visibility.Collapsed; start.IsEnabled = cancel.IsEnabled = true; manage.IsEnabled = true; import.IsEnabled = unlink.IsEnabled = scaleChoice.IsEnabled = precisionChoice.IsEnabled = true; }
        if (discardRequested && !exiting) await ConfirmDiscard();
    }
}
