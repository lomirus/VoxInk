using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace VoxInk;

public sealed partial class MainWindow
{
    void SelectVariant(ModelVariant variant)
    {
        updatingChoices = true;
        scaleChoice.SelectedIndex = variant.Repo.Scale == "1.7B" ? 0 : 1;
        precisionChoice.SelectedIndex = variant.Precision == "Q8_0" ? 0 : 1;
        files.Selected = variant;
        updatingChoices = false;
    }
    void VariantChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updatingChoices || scaleChoice.SelectedIndex < 0 || precisionChoice.SelectedIndex < 0) return;
        files.Selected = ModelVariant.All[scaleChoice.SelectedIndex * 2 + precisionChoice.SelectedIndex];
        Idle();
    }
    async void ManageModels(object sender, RoutedEventArgs e)
    {
        if (busy || selecting || preparing != null) return;
        if (speech.Running)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = Content.XamlRoot,
                Title = Strings.ManageTitle,
                Content = Strings.ManageDetail,
                PrimaryButtonText = Strings.PauseManage,
                CloseButtonText = Strings.Cancel,
                DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary || busy || exiting) return;
            Reset();
        }
        editing = true;
        ShowStage(); Idle();
        view.ChangeView(null, 0, null, true);
    }
    void BackFromModels(object sender, RoutedEventArgs e) => TryGoBack();

    void ReturnToDictation()
    {
        editing = false;
        SelectVariant(active);
        gpu.SelectedIndex = Devices.UseCuda() ? 0 : 1;
        ShowStage();
        Idle();
        view.ChangeView(null, 0, null, true);
    }

    void Unlink(object sender, RoutedEventArgs e)
    {
        try { files.Imports.Unlink(files.Selected); Idle(); Vm.Status = Strings.Unlinked; }
        catch (Exception ex) { Vm.Status = ex.Message; }
    }
    void SetSelecting(bool value)
    {
        selecting = value;
        scaleChoice.IsEnabled = precisionChoice.IsEnabled = source.IsEnabled = gpu.IsEnabled =
            import.IsEnabled = unlink.IsEnabled = manage.IsEnabled = choose.IsEnabled = start.IsEnabled = cancel.IsEnabled = !value;
        if (!value) { var plan = files.Plan(gpu.SelectedIndex == 0, source.SelectedIndex == 0); source.IsEnabled = plan.Total > 0; start.IsEnabled = plan.Total == 0 || source.SelectedIndex >= 0; }
    }
    async void ImportModel(object sender, RoutedEventArgs e)
    {
        if (selecting || preparing != null) return;
        SetSelecting(true);
        try
        {
            var picker = new FileOpenPicker { CommitButtonText = Strings.Import };
            picker.FileTypeFilter.Add(".gguf");
            InitializeWithWindow.Initialize(picker, handle);
            var file = await picker.PickSingleFileAsync();
            if (file == null || exiting) return;
            var variant = LocalModels.Identify(file.Path);
            string folder = Path.GetDirectoryName(file.Path)!;
            State("\uE72C", Strings.Verifying, string.Format(Strings.VerifyFile, variant.Label) + "…");
            Vm.Paused = false; bar.IsIndeterminate = true; bar.Visibility = Visibility.Visible;
            await Task.Run(() => files.Imports.Link(variant, folder, lifetime.Token));
            if (exiting) return;
            SelectVariant(variant);
            Idle();
            State("\uE73E", Strings.ImportSuccess, Strings.Linked);
        }
        catch (Exception ex)
        {
            if (!exiting) { Idle(); State("\uE7BA", Strings.ImportFailed, ex.Message); }
        }
        finally { if (!exiting) SetSelecting(false); }
    }
    async void Choose(object sender, RoutedEventArgs e)
    {
        SetSelecting(true);
        try
        {
            var picker = new FolderPicker { CommitButtonText = Strings.SetFolder }; picker.FileTypeFilter.Add("*");
            InitializeWithWindow.Initialize(picker, handle);
            var dir = await picker.PickSingleFolderAsync();
            if (dir != null) { files.Choose(dir.Path); Vm.Folder = files.Folder; Idle(); }
        }
        catch (Exception ex) { Vm.Status = ex.Message; }
        finally { if (!exiting) SetSelecting(false); }
    }
}
