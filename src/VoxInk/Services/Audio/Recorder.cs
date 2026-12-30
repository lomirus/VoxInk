using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace VoxInk;

sealed class Recorder : IDisposable
{
    readonly WasapiCapture capture = new();
    readonly MemoryStream raw = new();
    readonly TaskCompletionSource stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public void Start()
    {
        capture.DataAvailable += (_, e) => raw.Write(e.Buffer, 0, e.BytesRecorded);
        capture.RecordingStopped += (_, e) =>
        {
            if (e.Exception != null) stopped.TrySetException(e.Exception);
            else stopped.TrySetResult();
        };
        capture.StartRecording();
    }
    public async Task<byte[]> Finish()
    {
        capture.StopRecording();
        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(4));
        if (raw.Length < capture.WaveFormat.AverageBytesPerSecond / 5) throw new IOException(Strings.TooShort);
        raw.Position = 0;
        using var source = new RawSourceWaveStream(raw, capture.WaveFormat);
        return await Task.Run(() => ConvertAudio(source.ToSampleProvider()));
    }
    internal static byte[] ConvertAudio(ISampleProvider samples)
    {
        if (samples.WaveFormat.Channels == 2) samples = samples.ToMono();
        if (samples.WaveFormat.Channels != 1) throw new IOException(Strings.MicrophoneRequired);
        var mono = new WdlResamplingSampleProvider(samples, 16000);
        using var output = new MemoryStream();
        WaveFileWriter.WriteWavFileToStream(output, new SampleToWaveProvider16(mono));
        return output.ToArray();
    }
    public void Dispose() { capture.Dispose(); raw.Dispose(); }
}
