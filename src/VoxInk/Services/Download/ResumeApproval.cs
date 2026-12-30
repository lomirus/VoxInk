namespace VoxInk;

// Approval belongs to one model, source, destination and runtime. Never expand the approved transfer.
sealed class ResumeApproval(string root)
{
    string FileFor(ModelVariant variant) => Path.Combine(root, "resume-" + variant.Id + ".txt");
    static string[] Identity(string folder, bool cuda, DownloadPlan plan) =>
        [Path.GetFullPath(folder), cuda ? "cuda" : "vulkan", plan.Mirror ? "modelscope" : "huggingface"];
    public bool Exists(ModelVariant variant) => File.Exists(FileFor(variant));
    public void Clear(ModelVariant variant) => File.Delete(FileFor(variant));
    public void Save(ModelVariant variant, string folder, bool cuda, DownloadPlan plan)
    {
        string file = FileFor(variant);
        File.WriteAllLines(file + ".tmp", Identity(folder, cuda, plan).Concat(
            plan.Bytes.Select(p => $"{p.Key.Name}|{p.Key.Hash}|{p.Value}")));
        File.Move(file + ".tmp", file, true);
    }
    public bool Matches(ModelVariant variant, string folder, bool cuda, DownloadPlan plan)
    {
        if (!Exists(variant)) return false;
        var saved = File.ReadAllLines(FileFor(variant));
        if (!saved.Take(3).SequenceEqual(Identity(folder, cuda, plan))) return false;
        foreach (var (asset, remaining) in plan.Bytes)
        {
            if (remaining == 0) continue;
            var prefix = asset.Name + "|" + asset.Hash + "|";
            var entry = saved.Skip(3).FirstOrDefault(s => s.StartsWith(prefix, StringComparison.Ordinal));
            if (entry == null || !long.TryParse(entry[prefix.Length..], out var limit) || remaining > limit) return false;
        }
        return true;
    }
}
