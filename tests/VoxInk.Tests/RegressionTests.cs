using System.Net;
using System.Security.Cryptography;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace VoxInk;

[TestClass]
public sealed class RegressionTests
{
    [TestMethod]
    public void StartupFlagsDefaultOffAndPersistIndependently()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var options = new StartupOptions(folder.FullName);
            Assert.IsFalse(options.InTray);
            Assert.IsFalse(options.LoadModel);
            options.InTray = true;
            var reopened = new StartupOptions(folder.FullName);
            Assert.IsTrue(reopened.InTray);
            Assert.IsFalse(reopened.LoadModel);
            reopened.LoadModel = true;
            reopened.InTray = false;
            Assert.IsTrue(options.LoadModel);
            Assert.IsFalse(options.InTray);
            options.LoadModel = false;
            Assert.IsFalse(reopened.LoadModel);
        }
        finally { folder.Delete(true); }
    }

    sealed class Reject(HttpStatusCode code) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            var response = new HttpResponseMessage(code);
            response.Headers.Location = new Uri("https://huggingface.co/file");
            return Task.FromResult(response);
        }
    }
    sealed class Fake : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Headers.UserAgent.ToString() != "VoxInk/1.0") throw new Exception("missing User-Agent");
            if (request.RequestUri!.Host == "modelscope.cn")
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new Uri("https://cdn-lfs-cn-1.modelscope.cn/test");
                return Task.FromResult(redirect);
            }
            if (request.RequestUri.Host != "cdn-lfs-cn-1.modelscope.cn") throw new Exception("unexpected host");
            if (request.Headers.Range?.Ranges.Single().From != 2) throw new Exception("range");
            var data = new ByteArrayContent([3, 4]);
            data.Headers.ContentRange = new(2, 3, 4);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.PartialContent) { Content = data });
        }
    }
    [TestMethod]
    public void ShortcutAndAudio()
    {
        var press = new CapsPress();
        if (!press.Press(100) || press.Press(125) || !press.Release(399) || press.Down ||
           !press.Press(400) || press.Release(700) || press.Down) throw new Exception("Caps tap/hold");
        if (Shortcut.Parse("2,119").Label != "Ctrl + F8" || Shortcut.Parse("0,65") != Shortcut.Default ||
           Shortcut.Parse("0,20").Label != "CapsLock") throw new Exception("shortcut");
        if (Speech.Parse("language Chinese<asr_text>声墨") != "声墨") throw new Exception("parse");
        var wav = Recorder.ConvertAudio(new SignalGenerator(48000, 2).Take(TimeSpan.FromSeconds(1)));
        using var reader = new WaveFileReader(new MemoryStream(wav));
        if (reader.WaveFormat.SampleRate != 16000 || reader.WaveFormat.Channels != 1 || reader.WaveFormat.BitsPerSample != 16 || Math.Abs(reader.TotalTime.TotalSeconds - 1) > .02) throw new Exception("audio");
    }

    [TestMethod]
    public async Task StorageAndDownload()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            int calls = 0;
            bool Notify() { calls++; return true; }
            var notice = new TrayNotice();
            notice.TryShow(dir.FullName, () => false);
            notice.TryShow(dir.FullName, Notify);
            notice.TryShow(dir.FullName, Notify);
            new TrayNotice().TryShow(dir.FullName, Notify);
            if (calls != 1) throw new Exception("one-time tray notice");
            var model = ModelVariant.All[0];
            var links = new LocalModels(dir.FullName);
            var fixture = Directory.CreateDirectory(Path.Combine(dir.FullName, "imports")).FullName;
            var fakePair = model with { Files = model.Files.Select(f => f with { Size = 1, Hash = Convert.ToHexStringLower(SHA256.HashData(new byte[] { 42 })) }).ToArray() };
            var defaultFile = Path.Combine(dir.FullName, "model-path.txt");
            File.WriteAllText(defaultFile, "unchanged");
            foreach (var f in fakePair.Files)
            {
                var path = Path.Combine(fixture, f.Name);
                File.WriteAllBytes(path, [42]);
                if (LocalModels.Identify(path) != model) throw new Exception("model detection");
            }
            await links.Link(fakePair, fixture, default);
            if (new LocalModels(dir.FullName).Get(model) != fixture || links.Get(ModelVariant.All[1]) != null)
                throw new Exception("independent import");
            File.WriteAllBytes(Path.Combine(fixture, fakePair.Files[1].Name), [41]);
            try { await links.Link(fakePair, fixture, default); throw new Exception("bad checksum"); }
            catch (IOException) { }
            links.Unlink(model);
            if (Directory.GetFiles(fixture).Length != 2 || File.ReadAllText(defaultFile) != "unchanged" || links.Get(model) != null)
                throw new Exception("unlink");
            var profile = Path.Combine(dir.FullName, "configured");
            File.WriteAllText(profile, "1");
            if (ModelVariant.Read(profile) != model) throw new Exception("legacy profile");
            long[] sizes = [2520744608, 4711449248, 1019142080, 1887919040];
            for (int i = 0; i < 4; i++)
            {
                var v = ModelVariant.All[i];
                v.Save(profile);
                if (v.Size != sizes[i] || ModelVariant.Read(profile) != v ||
                    v.Files[1].Name != "mmproj-" + v.Files[0].Name) throw new Exception("model pair");
                foreach (var f in v.Files)
                    foreach (var mirror in new[] { true, false })
                    {
                        Uri u = f.Source(mirror);
                        if (f.Hash.Length != 64 || !f.Allows(u, mirror) || !u.AbsolutePath.Contains(v.Repo.Scale + "-GGUF/resolve/") ||
                            !u.AbsolutePath.EndsWith(v.Id + ".gguf")) throw new Exception("artifact source");
                    }
            }
            var preserved = Path.Combine(dir.FullName, ModelVariant.All[3].Files[0].Name + ".part");
            File.WriteAllText(preserved, "resume");
            var parts = Assets.PartialPaths(dir.FullName, dir.FullName, true, model).ToArray();
            var other = Assets.PartialPaths(dir.FullName, dir.FullName, false, model).Last();
            var complete = Path.Combine(dir.FullName, model.Files[1].Name);
            foreach (var file in parts.Append(other).Append(complete)) File.WriteAllText(file, "sample");
            Assets.Discard(dir.FullName, dir.FullName, true, model);
            if (!File.Exists(preserved) || parts.Any(File.Exists) || !File.Exists(other) || !File.Exists(complete))
                throw new Exception("partial-file removal scope");
            var config = Path.Combine(dir.FullName, "shortcut.txt");
            var custom = new Shortcut(2, 119);
            custom.Save(config);
            if (Shortcut.Load(config) != custom) throw new Exception("save");
            Shortcut.Default.Save(config);
            if (Shortcut.Load(config) != Shortcut.Default) throw new Exception("reset");
            var a = new Asset("test", Convert.ToHexStringLower(SHA256.HashData(new byte[] { 1, 2, 3, 4 })), 4, Repo: model.Repo);
            var p = Path.Combine(dir.FullName, a.Name);
            File.WriteAllBytes(p + ".part", [1, 2]);
            var plan = new DownloadPlan(true, new() { [a] = Assets.Remaining(a, dir.FullName) });
            var b = new Asset("next", a.Hash, 6);
            var resumed = new DownloadPlan(false, new() { [a] = 2, [b] = 6 });
            var consent = new ResumeApproval(dir.FullName);
            var next = new DownloadPlan(false, new() { [a] = 0, [b] = 5 });
            if (consent.Matches(model, fixture, true, resumed)) throw new Exception("first download");
            consent.Save(model, fixture, true, resumed);
            if (!new ResumeApproval(dir.FullName).Matches(model, fixture, true, next) ||
               consent.Matches(model, fixture, true, next with { Mirror = true }) ||
               consent.Matches(model, fixture, false, next) || consent.Matches(model, dir.FullName, true, next) ||
               consent.Matches(ModelVariant.All[1], fixture, true, next) ||
               consent.Matches(model, fixture, true, new(false, new() { [a] = 3, [b] = 2 })))
                throw new Exception("resume consent");
            consent.Clear(model);
            if (consent.Matches(model, fixture, true, next)) throw new Exception("discard consent");
            if (resumed.Size != 10 || resumed.Available != 2 || resumed.Through(a, 2) != 2 ||
               resumed.Through(a, 4) != 4 || resumed.Through(b, 0) != 4 || resumed.Through(b, 6) != 10)
                throw new Exception("aggregate progress");
            if (plan.Total != 2 || !a.Allows(a.Source(true), true) || a.Allows(a.Source(false), true) ||
                !a.Allows(new Uri("https://cdn-lfs-cn-1.modelscope.cn/x"), true) ||
                a.Allows(new Uri("https://modelscope.cn.example.org/x"), true)) throw new Exception("source/estimate");
            var engine = new Asset("engine.zip", "", 123, true);
            if (engine.Source(true).Host != "gh-proxy.com" || engine.Allows(engine.Source(false), true)) throw new Exception("engine");
            foreach (var code in new[] { HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.Found, HttpStatusCode.RequestedRangeNotSatisfiable })
            {
                var handler = new Reject(code);
                using var failed = new HttpClient(handler);
                try { await Assets.Ensure(a, dir.FullName, new Progress<Meter>(), default, plan, failed); throw new Exception("unexpected transfer"); }
                catch (IOException ex) { if (code == HttpStatusCode.Forbidden && (!ex.Message.Contains("403") || !ex.Message.Contains("modelscope.cn") || !ex.Message.Contains(a.Name))) throw; }
                if (handler.Calls != 1 || new FileInfo(p + ".part").Length != 2) throw new Exception("fallback");
            }
            using var fake = new HttpClient(new Fake());
            await Assets.Ensure(a, dir.FullName, new Progress<Meter>(), default, plan, fake);
            if (!File.Exists(p)) throw new Exception("resume");
            File.WriteAllText(p, "other");
            try { await Assets.Ensure(a, dir.FullName, new Progress<Meter>(), default, plan, fake); throw new Exception("integrity"); }
            catch (IOException) when (File.ReadAllText(p) == "other") { }
        }
        finally { dir.Delete(true); }
    }
}
