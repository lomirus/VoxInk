using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class DownloadConfirmation : ContentDialog
{
    internal DownloadConfirmation(string label, DownloadPlan plan)
    {
        InitializeComponent();
        Title = string.Format(Strings.Estimate, DownloadPlan.Amount(plan.Total));
        modelName.Text = label;
        modelAmount.Text = DownloadPlan.Amount(plan.ModelBytes);
        modelHost.Text = plan.ModelHost;
        engineName.Text = Strings.Runtime;
        engineAmount.Text = DownloadPlan.Amount(plan.EngineBytes);
        engineHost.Text = plan.EngineHost;
        if (plan.ModelBytes == 0) model.Visibility = Visibility.Collapsed;
        if (plan.EngineBytes == 0) engine.Visibility = Visibility.Collapsed;
    }
}
