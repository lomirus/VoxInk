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

    async void Record(CapsPress? press)
    {
        bool Held() => press?.Down ?? desktop.Held;
        if (busy || exiting || !desktop.Registered || !Held()) return;
        bool active = false;
        var target = Desktop.GetForegroundWindow();
        try
        {
            // Buffer the opening syllables, but never transcribe a tap or change its UI.
            using var recorder = new Recorder();
            recorder.Start();
            long began = Environment.TickCount64;
            if (press != null)
            {
                await press.WaitForDecision();
                if (!press.Dictating || busy || exiting || !desktop.Registered) return;
            }
            active = busy = true;
            manage.IsEnabled = start.IsEnabled = false;
            if (!speech.Running) { Reset(); throw new IOException(Strings.RecognitionStopped); }
            transcribing = false; UpdateDictationHint();
            while (Held())
            {
                if (Desktop.GetAsyncKeyState(27) < 0) { Vm.Status = Strings.Canceled; return; }
                if (Environment.TickCount64 - began > 60000) throw new IOException(Strings.RecordingLimit);
                await Task.Delay(25, lifetime.Token);
            }
            if (press is { Dictating: false }) return;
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
        catch (Exception ex)
        {
            if (press != null && !active) await press.WaitForDecision();
            if (!exiting && (active || press == null || press.Dictating)) Vm.Status = ex.Message;
        }
        finally
        {
            if (active)
            {
                busy = false;
                if (!exiting) { desktop.Tip("VoxInk"); manage.IsEnabled = start.IsEnabled = true; if (desktop.Registered) Hint(); }
            }
        }
    }
}
