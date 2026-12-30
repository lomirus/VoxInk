using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;

namespace VoxInk;

sealed class Speech : IDisposable
{
    Process? process;
    readonly HttpClient client = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false });
    string url = "";
    public bool Running => process is { HasExited: false };
    public async Task Start(Assets assets, bool cuda, CancellationToken ct)
    {
        Stop();
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        url = $"http://127.0.0.1:{port}";
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        client.DefaultRequestHeaders.Authorization = new("Bearer", key);
        var info = new ProcessStartInfo(Assets.Server(cuda)!) { UseShellExecute = false, CreateNoWindow = true };
        info.WorkingDirectory = Path.GetDirectoryName(info.FileName)!;
        foreach (var arg in new[]{"-m",assets.Model(0),"--mmproj",assets.Model(1),"--host","127.0.0.1","--port",port.ToString(),
            "--api-key",key,"--no-webui","--device",cuda?"CUDA0":"Vulkan0","-ngl","all","-c","4096","-np","1"})
            info.ArgumentList.Add(arg);
        process = Process.Start(info) ?? throw new IOException(Strings.RecognitionFailed);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            while (Running)
            {
                await Task.Delay(350, limit.Token);
                try
                {
                    using var r = await client.GetAsync(url + "/health", limit.Token);
                    if (r.IsSuccessStatusCode) return;
                }
                catch (HttpRequestException) { }
            }
            throw new IOException(string.Format(Strings.EngineExited, process?.ExitCode));
        }
        catch { Stop(); throw; }
    }

    public async Task<string> Recognize(byte[] wav, CancellationToken ct)
    {
        if (!Running) throw new IOException(Strings.ServiceStopped);
        var audio = new { type = "input_audio", input_audio = new { format = "wav", data = Convert.ToBase64String(wav) } };
        var body = new
        {
            messages = new object[] { new { role = "system", content = "" }, new { role = "user", content = new[] { audio } } },
            temperature = 0,
            max_tokens = 1024,
            stream = false
        };
        using var response = await client.PostAsJsonAsync(url + "/v1/chat/completions", body, ct);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct));
        var choice = json.RootElement.GetProperty("choices")[0];
        if (choice.GetProperty("finish_reason").GetString() == "length") throw new IOException(Strings.ResultTooLong);
        return Parse(choice.GetProperty("message").GetProperty("content").GetString() ?? "");
    }
    internal static string Parse(string text)
    {
        var i = text.IndexOf("<asr_text>", StringComparison.Ordinal);
        return (i < 0 ? text : text[(i + 10)..]).Trim();
    }
    public void Stop()
    {
        if (Running) try { process!.Kill(true); } catch (InvalidOperationException) { }
        process?.Dispose(); process = null;
    }
    public void Dispose() { Stop(); client.Dispose(); }
}
