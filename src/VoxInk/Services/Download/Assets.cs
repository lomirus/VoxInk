using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace VoxInk;

sealed class Assets
{
    static readonly HttpClient Web = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromMinutes(2) };
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VoxInk");
    static readonly string Config = Path.Combine(Root, "model-path.txt");
    public string Folder { get; private set; } = File.Exists(Config) ? File.ReadAllText(Config) : Path.Combine(Root, "Models");
    public static readonly string ActiveFile = Path.Combine(Root, "configured");
    public static readonly string PendingFile = Path.Combine(Root, "pending-model.txt");
    public ModelVariant Selected { get; set; } = ModelVariant.Read(ActiveFile);
    public Asset[] Models => Selected.Files;
    static readonly Asset[] Cuda = [
        new("llama-b13368-bin-win-cuda-12.4-x64.zip","3295675782a69300436556f588fc56c3bd09200c6c9a259aca1114c0bcd56654",389543210,true),
        new("cudart-llama-bin-win-cuda-12.4-x64.zip","8c79a9b226de4b3cacfd1f83d24f962d0773be79f1e7b75c6af4ded7e32ae1d6",391443627,true)];
    static readonly Asset Vulkan = new("llama-b13368-bin-win-vulkan-x64.zip", "77549767d85ad0fa04d8c5823394baad7b24ee032e2f444b065c65d51e125a07", 30696248, true);
    public readonly LocalModels Imports = new(Root);
    public string ModelFolder(ModelVariant variant) => Imports.Get(variant) ?? Folder;
    public string Model(int i) => Path.Combine(ModelFolder(Selected), Models[i].Name);
    public void Choose(string dir)
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Config, dir);
        Folder = dir;
    }
    static string EngineDir(bool cuda) => Path.Combine(Root, cuda ? "b13368-cuda" : "b13368-vulkan");
    public static string? Server(bool cuda) => Directory.Exists(EngineDir(cuda)) ?
        Directory.EnumerateFiles(EngineDir(cuda), "llama-server.exe", SearchOption.AllDirectories).FirstOrDefault() : null;

    internal static IEnumerable<string> PartialPaths(string folder, string root, bool cuda, ModelVariant variant, bool imported = false)
    {
        if (!imported) foreach (var model in variant.Files) yield return Path.Combine(folder, model.Name + ".part");
        foreach (var file in cuda ? Cuda : [Vulkan]) yield return Path.Combine(root, file.Name + ".part");
    }
    public bool CanResume(bool cuda) => PartialPaths(Folder, Root, cuda, Selected, Imports.Get(Selected) != null).Any(File.Exists);
    internal static void Discard(string folder, string root, bool cuda, ModelVariant variant, bool imported = false)
    {
        foreach (var path in PartialPaths(folder, root, cuda, variant, imported))
            if (File.Exists(path)) File.Delete(path);
    }

    internal static long Remaining(Asset asset, string folder)
    {
        string file = Path.Combine(folder, asset.Name);
        if (File.Exists(file)) return 0;
        var part = new FileInfo(file + ".part");
        return part.Exists ? Math.Max(0, asset.Size - part.Length) : asset.Size;
    }
    public DownloadPlan Plan(bool cuda, bool mirror)
    {
        var imported = Imports.Get(Selected) != null;
        var bytes = Models.ToDictionary(a => a, a => imported ? 0L : Remaining(a, Folder));
        if (Server(cuda) == null)
            foreach (var a in cuda ? Cuda : [Vulkan]) bytes[a] = Remaining(a, Root);
        return new(mirror, bytes);
    }

    public async Task Prepare(bool cuda, DownloadPlan approved, IProgress<Meter> progress, CancellationToken ct)
    {
        Directory.CreateDirectory(Root);
        if (Imports.Get(Selected) is string local)
        {
            progress.Report(new(Strings.VerifyLocal));
            await LocalModels.Verify(Selected, local, ct);
        }
        else
        {
            Directory.CreateDirectory(Folder);
            foreach (var m in Models) await Ensure(m, Folder, progress, ct, approved);
        }
        if (Server(cuda) != null) return;
        var files = cuda ? Cuda : [Vulkan];
        var temp = EngineDir(cuda) + ".install-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(temp);
        try
        {
            foreach (var a in files)
            {
                await Ensure(a, Root, progress, ct, approved);
                progress.Report(new(Strings.Installing));
                ZipFile.ExtractToDirectory(Path.Combine(Root, a.Name), temp, true);
                ct.ThrowIfCancellationRequested();
            }
            var exe = Directory.GetFiles(temp, "llama-server.exe", SearchOption.AllDirectories).Single();
            var bin = Path.GetDirectoryName(exe)!;
            foreach (var dll in Directory.GetFiles(temp, "*.dll", SearchOption.AllDirectories))
                if (Path.GetDirectoryName(dll) != bin) File.Copy(dll, Path.Combine(bin, Path.GetFileName(dll)), true);
            Directory.Move(temp, EngineDir(cuda));
            foreach (var a in files) File.Delete(Path.Combine(Root, a.Name));
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
    static async Task<HttpResponseMessage> Fetch(HttpClient client, Asset a, bool mirror, long offset, IProgress<Meter> progress, CancellationToken ct)
    {
        Uri url = a.Source(mirror);
        for (int i = 0; i < 6; i++)
        {
            if (!a.Allows(url, mirror)) throw new IOException(Strings.RedirectBlocked);
            progress.Report(new(string.Format(Strings.Connecting, url.Host)));
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            // Manual redirects create a fresh request, including on the CDN hop.
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("VoxInk", "1.0"));
            if (offset > 0) request.Headers.Range = new RangeHeaderValue(offset, null);
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if ((int)response.StatusCode >= 400)
            {
                int code = (int)response.StatusCode;
                response.Dispose();
                throw new IOException(string.Format(Strings.HttpFailure, url.Host, code, a.Name));
            }
            if ((int)response.StatusCode is not (301 or 302 or 303 or 307 or 308)) return response;
            using (response)
            {
                if (response.Headers.Location is not Uri location) throw new IOException(Strings.InvalidUrl);
                url = new Uri(url, location);
            }
        }
        throw new IOException(Strings.TooManyRedirects);
    }
    internal static async Task Ensure(Asset a, string dir, IProgress<Meter> progress, CancellationToken ct, DownloadPlan approved, HttpClient? http = null)
    {
        ct.ThrowIfCancellationRequested();
        var path = Path.Combine(dir, a.Name);
        var part = path + ".part";
        if (!File.Exists(path))
        {
            long offset = File.Exists(part) ? new FileInfo(part).Length : 0;
            if (offset > 0 && a.Size > 0 && offset > a.Size) throw new IOException(string.Format(Strings.OversizedPart, part));
            if (offset < a.Size)
            {
                if (approved.Bytes.GetValueOrDefault(a) < a.Size - offset)
                    throw new IOException(Strings.ProgressChanged);
                using var response = await Fetch(http ?? Web, a, approved.Mirror, offset, progress, ct);
                if (offset > 0 && response.StatusCode != HttpStatusCode.PartialContent)
                    throw new IOException(Strings.ResumeRejected);
                if (!response.IsSuccessStatusCode)
                    throw new IOException(string.Format(Strings.SourceError, (int)response.StatusCode));
                if (response.StatusCode == HttpStatusCode.PartialContent)
                {
                    var range = response.Content.Headers.ContentRange;
                    if (range?.From != offset || range.Length != a.Size || range.To != a.Size - 1)
                        throw new IOException(Strings.RangeMismatch);
                }
                long total = a.Size;
                if (response.Content.Headers.ContentLength is long length && length != total - offset)
                    throw new IOException(Strings.ManifestMismatch);
                await using var input = await response.Content.ReadAsStreamAsync(ct);
                await using var output = new FileStream(part, offset == 0 ? FileMode.Create : FileMode.Append, FileAccess.Write, FileShare.None, 131072, true);
                var buf = new byte[131072];
                var start = Environment.TickCount64;
                long last = 0, done = offset;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                while (true)
                {
                    timeout.CancelAfter(60000);
                    int n = await input.ReadAsync(buf, timeout.Token);
                    if (n == 0) break;
                    if (done + n > total) throw new IOException(Strings.SizeExceeded);
                    await output.WriteAsync(buf.AsMemory(0, n), ct);
                    done += n;
                    var now = Environment.TickCount64;
                    if (now - last < 180) continue;
                    last = now;
                    progress.Report(new($"{a.Name}    {(done - offset) / 1000.0 / Math.Max(1, now - start):F1} MB/s", approved.Through(a, done)));
                }
                if (total != 0 && total != done) throw new IOException(Strings.Incomplete);
            }
        }
        ct.ThrowIfCancellationRequested();
        progress.Report(new(string.Format(Strings.VerifyFile, a.Name), approved.Through(a, a.Size)));
        var candidate = File.Exists(path) ? path : part;
        string hash;
        await using (var stream = File.OpenRead(candidate))
            hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
        ct.ThrowIfCancellationRequested();
        if (hash != a.Hash)
        {
            if (candidate == part) File.Delete(part);
            throw new IOException(candidate == part ? Strings.ChecksumFailed : Strings.ExistingMismatch);
        }
        if (candidate == part) File.Move(part, path);
    }
}
