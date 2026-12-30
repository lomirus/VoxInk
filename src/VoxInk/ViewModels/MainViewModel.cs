using CommunityToolkit.Mvvm.ComponentModel;

namespace VoxInk;

internal sealed partial class MainViewModel : ObservableObject
{
    [ObservableProperty] public partial string Heading { get; set; } = "";
    [ObservableProperty] public partial string Hint { get; set; } = "";
    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial string RawResult { get; private set; } = "";
    [ObservableProperty] public partial string Result { get; private set; } = "";

    public void SetTranscript(string raw, bool typography, bool convertNumbers)
    {
        var formatted = DictationText.Format(raw, typography, convertNumbers);
        RawResult = raw;
        Result = formatted;
    }

    [ObservableProperty] public partial string ModelSize { get; set; } = "";
    [ObservableProperty] public partial string ModelDetail { get; set; } = "";
    [ObservableProperty] public partial string PrecisionDetail { get; set; } = "";
    [ObservableProperty] public partial string Estimate { get; set; } = "";
    [ObservableProperty] public partial string DownloadDetail { get; set; } = "";
    [ObservableProperty] public partial string Percentage { get; set; } = "";
    [ObservableProperty] public partial string Origin { get; set; } = "";
    [ObservableProperty] public partial string LocalInfo { get; set; } = "";
    [ObservableProperty] public partial string Folder { get; set; } = "";
    [ObservableProperty] public partial string ActiveLabel { get; set; } = "";
    [ObservableProperty] public partial string ImportLabel { get; set; } = "";
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial bool Paused { get; set; }
    [ObservableProperty] public partial bool Setup { get; set; }

    public void SetStage(bool configured, bool editing, string model)
    {
        Setup = !configured || editing;
        Heading = Setup ? (editing ? Strings.Manage : Strings.Setup) : Strings.Dictation;
        ActiveLabel = model;
    }

    private (DownloadPlan Plan, ModelVariant Variant, string? Local, int Source)? currentPlan;
    private (DownloadPlan Plan, long Available, bool Paused)? currentProgress;

    public void RefreshPlan()
    {
        var progress = currentProgress;
        if (currentPlan is { } model) SetPlan(model.Plan, model.Variant, model.Local, model.Source);
        if (progress is { } transfer) SetProgress(transfer.Plan, transfer.Available, transfer.Paused);
    }

    public void SetPlan(DownloadPlan plan, ModelVariant variant, string? local, int source)
    {
        currentPlan = (plan, variant, local, source);
        currentProgress = null;
        LocalInfo = local ?? Strings.LocalHint;
        ImportLabel = local == null ? Strings.ImportLocal : Strings.Reimport;
        ModelSize = DownloadPlan.Amount(variant.Size);
        ModelDetail = variant.Repo.Scale == "1.7B" ? Strings.LargeHint : Strings.SmallHint;
        PrecisionDetail = variant.Precision == "Q8_0" ? Strings.QuantizedHint : Strings.Bf16Hint;
        Percentage = "";
        Estimate = plan.Total == 0 ? Strings.NoDownload : string.Format(Strings.Estimate, DownloadPlan.Amount(plan.Total));
        DownloadDetail = plan.Total == 0 ? Strings.VerifyAndLoad :
            string.Format(Strings.Breakdown, DownloadPlan.Amount(plan.ModelBytes), DownloadPlan.Amount(plan.EngineBytes));
        if (local != null)
        {
            DownloadDetail = plan.EngineBytes == 0 ? Strings.LinkedOffline : Strings.RuntimeNeeded;
            Origin = plan.EngineBytes == 0 ? Strings.Offline : source < 0 ? Strings.RuntimeOnly : plan.EngineHost;
        }
        else Origin = source switch
        {
            0 => Strings.ProxySource,
            1 => Strings.GitHubSource,
            _ => Strings.SourceHint
        };
    }

    public void SetProgress(DownloadPlan plan, long available, bool paused)
    {
        currentProgress = (plan, available, paused);
        var percent = plan.Size == 0 ? 0 : Math.Clamp(100d * available / plan.Size, 0, 100);
        Paused = paused;
        Progress = percent;
        string present = available == 0 ? "0 MB" : DownloadPlan.Amount(available);
        string pct = percent is > 0 and < 0.1 ? "<0.1%" : percent is > 99.9 and < 100 ? ">99.9%" : $"{percent:F1}%";
        Estimate = $"{present} / {DownloadPlan.Amount(plan.Size)}";
        Percentage = pct;
        DownloadDetail = available < plan.Size ? string.Format(Strings.Remaining, DownloadPlan.Amount(plan.Size - available)) : Strings.TransferComplete;
    }
}
