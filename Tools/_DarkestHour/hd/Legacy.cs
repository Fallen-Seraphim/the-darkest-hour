using System.Text.Json;
using System.Text.Json.Nodes;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class Legacy
{
    const string Root = "Resources/Textures";
    const string BodySource = Root + "/Mobs/Species/Human/parts.rsi";
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static void Body() => ConvertRsi(BodySource, Root + "/_DarkestHour/Mobs/Human/parts.rsi");

    // Optional editable copies, outside the asset search path. UI still uses native sizes.
    public static void Export()
    {
        int sets=0, sheets=0;
        var files=Directory.EnumerateFiles(Root,"meta.json",SearchOption.AllDirectories)
            .Where(p => Path.GetDirectoryName(p)!.EndsWith(".rsi"));
        Parallel.ForEach(files,new ParallelOptions { MaxDegreeOfParallelism = 3 }, file =>
        {
            var dir = Path.GetDirectoryName(file)!;
            var rel = Path.GetRelativePath(Root,dir);
            var count = ConvertRsi(dir,Path.Combine("bin/TDH64/Textures",rel));
            if (count==0) return;
            Interlocked.Increment(ref sets);
            Interlocked.Add(ref sheets,count);
        });
        int loose = 0;
        foreach (var png in Directory.EnumerateFiles(Root,"*.png",SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(Root,png).Replace('\\','/');
            if (rel.Contains(".rsi/") || rel.EndsWith(".64.png") || rel.EndsWith(".material.png")) continue;
            var info = Image.Identify(png);
            if (info.Height!=32 || info.Width%32!=0 ||
                (info.Width!=32 && !rel.StartsWith("Tiles/") && !rel.Contains("/Tiles/"))) continue;
            var dest=Path.Combine("bin/TDH64/Textures",rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            Expand(png,dest);
            loose++;
        }
        Console.WriteLine($"Legacy export: {sets} sets, {sheets} sheets, {loose} loose sprites");
    }

    static int ConvertRsi(string dir,string dest)
    {
        var meta=JsonNode.Parse(File.ReadAllText(Path.Combine(dir,"meta.json")), null,
            new JsonDocumentOptions { AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip })!;
        if ((int?)meta["size"]?["x"]!=32 || (int?)meta["size"]?["y"]!=32 ||
            ((int?)meta["pixelsPerMeter"]??32)!=32) return 0;
        Directory.CreateDirectory(dest);
        int count=0;
        foreach (var state in meta["states"]!.AsArray())
        {
            var file = (string)state!["name"]! + ".png";
            if(file!=Path.GetFileName(file)) throw new InvalidDataException(file);
            Expand(Path.Combine(dir,file),Path.Combine(dest,file));
            count++;
        }
        meta["size"]!["x"]=64;
        meta["size"]!["y"]=64;
        meta["pixelsPerMeter"]=64;
        File.WriteAllText(Path.Combine(dest,"meta.json"),meta.ToJsonString(Options)+"\n");
        return count;
    }

    public static void Expand(string source,string target)
    {
        using var src = Image.Load<Rgba32>(source);
        using var dst = new Image<Rgba32>(2*src.Width,2*src.Height);
        for (int y=0;y<src.Height;y++)
        for (int x=0;x<src.Width;x++)
        {
            var pixel = src[x,y];
            dst[2*x,2*y]=pixel;
            dst[2*x+1,2*y]=pixel;
            dst[2*x,2*y+1]=pixel;
            dst[2*x+1,2*y+1]=pixel;
        }
        dst.SaveAsPng(target);
    }
}
