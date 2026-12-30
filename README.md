# VoxInk

Local push-to-talk dictation for Windows 11 24H2 or later (x64), powered by Qwen3-ASR. Built with C# and WinUI 3. No Python required.

<p align="center">
  <img src="docs/screenshots/dictation.png" width="680" alt="VoxInk showing the original and formatted text from the last dictation">
</p>

## Requirements

- A GPU with CUDA or Vulkan support and a compatible driver. VoxInk has no automatic CPU fallback.
- A mono or stereo microphone set as the Windows default. Each recording is limited to 60 seconds.

Choose one download from GitHub Releases:

- **Setup** (`VoxInk-vX.Y.Z-Setup-x64.exe`) installs for the current user. If .NET 10 (x64) or Windows App Runtime 2 (x64, 2.4 or later) is missing, Setup uses WinGet to download and install it. This may require internet access and administrator approval.
- **Portable** (`VoxInk-vX.Y.Z-Portable-x64.zip`) includes both runtimes. Extract the whole archive and run `VoxInk.exe`. Use this version if WinGet is unavailable.

## Settings

- **Startup** — The last model loads automatically by default. Start at sign-in and minimize to the tray are off by default.
- **Post-processing** — Chinese typography and formatting for numbers, times, model names and math expressions are both on by default.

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
