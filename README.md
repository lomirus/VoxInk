# VoxInk

Local push-to-talk dictation for Windows 11 24H2 or later (x64), powered by Qwen3-ASR. Built with C# and WinUI 3. No Python required.

## Requirements

- A GPU with CUDA or Vulkan support and a compatible driver. VoxInk has no automatic CPU fallback.
- A mono or stereo microphone set as the Windows default. Each recording is limited to 60 seconds.

Run `dist\VoxInk.exe` with the rest of the `dist` folder intact.

Settings → Startup offers three independent options, all off by default. You can start VoxInk at Windows sign-in, start in the system tray, and automatically load the last successfully used model. Automatic loading uses local files only and skips pending model changes or paused downloads. Disable sign-in startup before moving or deleting the app folder, then enable it again from the new location if needed.

## Chinese typography

Settings → Post-processing enables automatic formatting by default. It applies the mechanical rules in the [Chinese Copywriting Guidelines](https://github.com/sparanoid/chinese-copywriting-guidelines) to new transcripts before display, copying and insertion. For example, `下载３GB，完成50 %了!` becomes `下载 3 GB，完成 50% 了！`.

VoxInk recognizes common units, punctuation and a small list of product names. It tries to preserve links, email addresses and code. It does not infer the meaning of abbreviations. Turn formatting off when literal transcription is important.

## Models and downloads

Models and GPU runtimes are downloaded separately. The default model is 1.7B Q8_0.

| Qwen3-ASR | Q8_0 | BF16 |
| --- | ---: | ---: |
| 0.6B | 1.02 GB | 1.89 GB |
| 1.7B | 2.52 GB | 4.71 GB |

Sizes include the audio projector. Allow another 781 MB for CUDA or 31 MB for Vulkan.

For local imports, keep the model and matching `mmproj` GGUF files together under their original names. VoxInk verifies their SHA-256 hashes against [the model manifest](src/VoxInk/Models/ModelVariant.cs) and uses the files in place.

Downloads use Hugging Face and GitHub, or ModelScope and the third-party GH-Proxy. VoxInk never switches sources automatically.

## Privacy

VoxInk processes audio locally in memory and saves no recordings. It keeps only the latest transcript for the current session.

## Build and test

Run in PowerShell with the .NET 10 SDK installed.

```powershell
dotnet build VoxInk.slnx -c Release
dotnet run --project tests/VoxInk.Tests -c Release
dotnet publish src/VoxInk -c Release -o dist
.\dist\VoxInk.exe --smoke
```

The tests use simulated downloads and synthetic audio. They do not exercise live microphone capture or GPU inference.
