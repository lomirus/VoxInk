namespace VoxInk;

internal sealed class DownloadSession(Assets files)
{
    private readonly ResumeApproval approval = new(Assets.Root);
    static string SourceFile => Path.Combine(Assets.Root, "download-source.txt");
    public static int SavedSource()
    {
        try { return File.ReadAllText(SourceFile).Trim() switch { "modelscope" => 0, "huggingface" => 1, _ => -1 }; }
        catch (IOException) { return -1; }
        catch (UnauthorizedAccessException) { return -1; }
    }

    public bool HasApproval => approval.Exists(files.Selected);
    public bool Matches(bool cuda, DownloadPlan plan) =>
        approval.Matches(files.Selected, files.ModelFolder(files.Selected), cuda, plan);

    public void Approve(bool cuda, DownloadPlan plan)
    {
        Directory.CreateDirectory(Assets.Root);
        SaveProgress(cuda, plan);
        File.WriteAllText(SourceFile, plan.Mirror ? "modelscope" : "huggingface");
    }

    private void SaveProgress(bool cuda, DownloadPlan plan) =>
        approval.Save(files.Selected, files.ModelFolder(files.Selected), cuda, plan);

    public void RememberPause(bool cuda, bool mirror)
    {
        try { SaveProgress(cuda, files.Plan(cuda, mirror)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public void Discard(bool cuda)
    {
        approval.Clear(files.Selected);
        Assets.Discard(files.Folder, Assets.Root, cuda, files.Selected, files.Imports.Get(files.Selected) != null);
        if (File.Exists(Assets.PendingFile) && ModelVariant.Read(Assets.PendingFile) == files.Selected)
            File.Delete(Assets.PendingFile);
    }

    public async Task PrepareAsync(bool cuda, DownloadPlan plan, IProgress<Meter> progress, CancellationToken token)
    {
        Directory.CreateDirectory(Assets.Root);
        files.Selected.Save(Assets.PendingFile);
        await Task.Run(() => files.Prepare(cuda, plan, progress, token), token);
        token.ThrowIfCancellationRequested();
    }

    public void Commit(bool cuda)
    {
        var pref = Path.Combine(Assets.Root, "vulkan");
        if (cuda) File.Delete(pref);
        else File.WriteAllText(pref, "1");
        files.Selected.Save(Assets.ActiveFile);
        approval.Clear(files.Selected);
        File.Delete(Assets.PendingFile);
    }
}
