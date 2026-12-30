using System.Security.Cryptography;

namespace VoxInk;

// Imported folders are read-only. Only the per-variant reference belongs to VoxInk.
sealed class LocalModels(string root)
{
    string Reference(ModelVariant variant) => Path.Combine(root, "import-" + variant.Id + ".txt");
    readonly Dictionary<string, string?> paths = new();
    public string? Get(ModelVariant variant)
    {
        if (paths.TryGetValue(variant.Id, out var cached)) return cached;
        string path = Reference(variant);
        return paths[variant.Id] = File.Exists(path) ? File.ReadAllText(path) : null;
    }
    public static ModelVariant Identify(string path)
    {
        string name = Path.GetFileName(path);
        return ModelVariant.All.FirstOrDefault(v => v.Files.Any(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            ?? throw new IOException(Strings.InvalidModel);
    }
    public static async Task Verify(ModelVariant variant, string directory, CancellationToken ct)
    {
        foreach (var file in variant.Files)
        {
            var info = new FileInfo(Path.Combine(directory, file.Name));
            if (!info.Exists) throw new IOException(string.Format(Strings.MissingFile, file.Name));
            if (info.Length != file.Size) throw new IOException(string.Format(Strings.InvalidModelSize, file.Name));
        }
        foreach (var file in variant.Files)
        {
            await using var stream = File.OpenRead(Path.Combine(directory, file.Name));
            var actual = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
            if (actual != file.Hash) throw new IOException(string.Format(Strings.ImportChecksumFailed, file.Name));
        }
    }
    public async Task Link(ModelVariant variant, string directory, CancellationToken ct)
    {
        await Verify(variant, directory, ct);
        ct.ThrowIfCancellationRequested();
        Directory.CreateDirectory(root);
        var path = Reference(variant);
        File.WriteAllText(path + ".tmp", directory);
        File.Move(path + ".tmp", path, true);
        paths[variant.Id] = directory;
    }
    public void Unlink(ModelVariant variant)
    {
        File.Delete(Reference(variant));
        paths[variant.Id] = null;
    }
}
