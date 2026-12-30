namespace VoxInk;

sealed record ModelRepo(string Scale, string HuggingFace, string ModelScope)
{
    public Uri Resolve(string name, bool mirror)
    {
        var host = mirror ? "https://modelscope.cn/models" : "https://huggingface.co";
        var revision = mirror ? ModelScope : HuggingFace;
        return new Uri($"{host}/ggml-org/Qwen3-ASR-{Scale}-GGUF/resolve/{revision}/{name}");
    }
}

sealed record ModelVariant(ModelRepo Repo, string Precision, Asset[] Files)
{
    public string Id => Repo.Scale + "-" + Precision;
    public string Label => $"Qwen3-ASR {Repo.Scale} {Precision}";
    public long Size => Files.Sum(a => a.Size);
    static readonly ModelRepo Large = new("1.7B", "3b2c29585c2180452ccb14d3b6b58127f352400d", "c805fd550277559eeecac313c16f1724c6152122");
    static readonly ModelRepo Small = new("0.6B", "b98bf4381df3b400b929dcaff0dc83b6dafe221b", "e91f54aac13fec518ea926331b1fb660f19b5031");
    static ModelVariant Pair(ModelRepo repo, string precision, long modelBytes, string modelHash, long audioBytes, string audioHash)
    {
        string name = $"Qwen3-ASR-{repo.Scale}-{precision}.gguf";
        return new(repo, precision, [new(name,modelHash,modelBytes,Repo:repo),
            new("mmproj-"+name,audioHash,audioBytes,Repo:repo)]);
    }
    public static readonly ModelVariant[] All = [
        Pair(Large,"Q8_0",2165035232L,"cd5f5ce9d7c9c03ff47d54d7f2726e63a39e61e3001640c5d08b6e4d3aed1e6d",
            355709376L,"24eaf9a96fa94fe36ed0c1de68d44cccdb3f2229ee614e5b1b5bab951bc37883"),
        Pair(Large,"BF16",4069675232L,"c6036bc325eb012b59695500cbd439f0128b6f8cc2b845bb23a4f02f836b0196",
            641774016L,"bcce9cc8214aa8b853e379df109f9c809d65857e2f20e26603d600a89f0e0ec2"),
        Pair(Small,"Q8_0",804749536L,"05c9e10cecb37f6fc0cac0e786195dba82f12c15021f0b8a09473dbf3b6f090d",
            214392544L,"3b5e371a03e7d14bc1b5a66f38ff3c5eec3a99b3f96deb72b3814da9adafb16d"),
        Pair(Small,"BF16",1509343456L,"17bee7d9d2320b169f0ec5466567962df307640fbc5f122a41b4156cc7e290fe",
            378575584L,"64b9f36d7696ef6bab23c57350b96eaf076b0bfac10e1d431c160f5e0be66407")];
    public static ModelVariant Find(string? id) => All.FirstOrDefault(m => m.Id == id) ?? All[0];
    public static ModelVariant Read(string file)
    {
        try { return Find(File.ReadAllText(file).Trim()); }
        catch (IOException) { return All[0]; }
        catch (UnauthorizedAccessException) { return All[0]; }
    }
    public void Save(string file)
    {
        File.WriteAllText(file + ".tmp", Id);
        File.Move(file + ".tmp", file, true);
    }
}
