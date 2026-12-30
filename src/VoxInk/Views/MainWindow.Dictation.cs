using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace VoxInk;

public sealed partial class MainWindow
{
    private bool transcribing;
    private void UpdateDictationHint()
    {
        Vm.Hint = transcribing ? Strings.Transcribing : Strings.Listening;
        desktop.Tip(transcribing ? Strings.TrayTranscribing : Strings.TrayListening);
    }

    async void Record()
    {
        if (busy || exiting || !desktop.Registered || !desktop.Held) return;
        busy = true; manage.IsEnabled = start.IsEnabled = false;
        var target = Desktop.GetForegroundWindow();
        try
        {
            if (!speech.Running) { Reset(); throw new IOException(Strings.RecognitionStopped); }
            using var recorder = new Recorder();
            recorder.Start(); transcribing = false; UpdateDictationHint();
            long began = Environment.TickCount64;
            while (desktop.Held)
            {
                if (Desktop.GetAsyncKeyState(27) < 0) { Vm.Status = Strings.Canceled; return; }
                if (Environment.TickCount64 - began > 60000) throw new IOException(Strings.RecordingLimit);
                await Task.Delay(25, lifetime.Token);
            }
            transcribing = true; UpdateDictationHint();
            var text = await speech.Recognize(await recorder.Finish(), lifetime.Token);
            if (text.Length == 0) { Vm.Status = Strings.NoSpeech; return; }
            Vm.SetTranscript(text, settings.Options.ChineseTypography, settings.Options.ConvertNumbers);
            copy.IsEnabled = true; history.Visibility = Visibility.Visible; practice.Visibility = Visibility.Collapsed;
            rawView.ChangeView(null, 0, null, true);
            transcriptView.ChangeView(null, 0, null, true);
            for (int i = 0; i < 20 && new[] { 16, 17, 18 }.Any(k => Desktop.GetAsyncKeyState(k) < 0); i++) await Task.Delay(30, lifetime.Token);
            bool sent = target != handle && Desktop.Insert(target, Vm.Result);
            Vm.Status = sent ? Strings.Sent : Strings.CopyManually;
        }
        catch (Exception ex) { if (!exiting) Vm.Status = ex.Message; }
        finally
        {
            if (!exiting) { desktop.Tip("VoxInk"); manage.IsEnabled = start.IsEnabled = true; if (desktop.Registered) Hint(); }
            busy = false;
        }
    }
}
