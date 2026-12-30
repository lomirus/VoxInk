# Build and Publish

After every feature change or bug fix, run `dotnet publish src/VoxInk -c Release -o dist` from the repository root to rebuild the application and update `dist`.

Ensure that running `start dist\VoxInk.exe` from the repository root launches the latest build.
