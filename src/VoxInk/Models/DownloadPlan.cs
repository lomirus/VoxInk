namespace VoxInk;

record Asset(string Name, string Hash, long Size, bool Component = false, ModelRepo? Repo = null)
{
    public Uri Source(bool mirror)
    {
        const string github = "https://github.com/ggml-org/llama.cpp/releases/download/b13368/";
        if (Component) return new Uri((mirror ? "https://gh-proxy.com/" : "") + github + Name);
        return (Repo ?? throw new InvalidOperationException(Strings.MissingRepo)).Resolve(Name, mirror);
    }
    public bool Allows(Uri uri, bool mirror)
    {
        if (uri.Scheme != "https" || !uri.IsDefaultPort || uri.UserInfo != "") return false;
        string host = uri.IdnHost;
        bool Under(string domain) => host == domain || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
        if (mirror) return Component ? host == "gh-proxy.com" : Under("modelscope.cn");
        return Component ? host == "github.com" || host == "release-assets.githubusercontent.com" :
            Under("huggingface.co") || Under("hf.co");
    }
}

record DownloadPlan(bool Mirror, Dictionary<Asset, long> Bytes)
{
    public long ModelBytes => Bytes.Where(p => !p.Key.Component).Sum(p => p.Value);
    public long EngineBytes => Bytes.Where(p => p.Key.Component).Sum(p => p.Value);
    public long Total => ModelBytes + EngineBytes;
    public long Size => Bytes.Keys.Sum(a => a.Size);
    public long Available => Size - Total;
    public long Through(Asset current, long position)
    {
        long bytes = Available;
        foreach (var (asset, remaining) in Bytes)
        {
            if (asset == current) return bytes + Math.Clamp(position - (asset.Size - remaining), 0L, remaining);
            bytes += remaining;
        }
        return bytes;
    }
    public static string Amount(long n) => n == 0 ? Strings.NoDownload : n >= 1_000_000_000 ? $"{n / 1e9:F2} GB" : n >= 1_000_000 ? $"{n / 1e6:0.#} MB" : $"{Math.Ceiling(n / 1000d)} KB";
    public string ModelHost => Mirror ? Strings.ModelScopeHost : Strings.HuggingFaceHost;
    public string EngineHost => Mirror ? Strings.ProxyHost : Strings.GitHubHost;
}
record Meter(string Label, long? Available = null);
