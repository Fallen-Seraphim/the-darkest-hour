using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Robust.Packaging.AssetProcessing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace Content.Packaging;

// Upstream clients assume 32 pixels per metre. Resize whole sheets before RSI packing,
// keeping frame counts, directions and timings intact. Native resources stay untouched.
internal sealed class LauncherAssetPass(string contentDir) : AssetPass
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _hd = new();

    private bool IsHd(string directory)
    {
        var path = Path.Combine(contentDir, "Resources", directory, "meta.json");
        if (!File.Exists(path))
            return false;
        var json = File.ReadAllText(path);
        return json.Contains("\"pixelsPerMeter\"") && JsonNode.Parse(json)?["pixelsPerMeter"]?.GetValue<int>() == 64;
    }

    protected override AssetFileAcceptResult AcceptFile(AssetFile file)
    {
        var path = file.Path;
        var directory = Path.GetDirectoryName(path);
        if (directory != null && directory.EndsWith(".rsi") && _hd.GetOrAdd(directory, IsHd))
        {
            using var source = file.Open();
            if (path.EndsWith("/meta.json"))
            {
                var meta = JsonNode.Parse(source)!.AsObject();
                meta.Remove("pixelsPerMeter");
                foreach (var axis in new[] { "x", "y" })
                    meta["size"]![axis] = meta["size"]![axis]!.GetValue<int>() / 2;
                file = new AssetFileMemory(path, JsonSerializer.SerializeToUtf8Bytes(meta));
            }
            else if (path.EndsWith(".png"))
            {
                using var image = Image.Load(source);
                image.Mutate(op => op.Resize(image.Width / 2, image.Height / 2, KnownResamplers.NearestNeighbor));
                using var result = new MemoryStream();
                image.SaveAsPng(result);
                file = new AssetFileMemory(path, result.ToArray());
            }
        }
        else if (path.EndsWith("/Combat/visuals.yml") || path.EndsWith("/Effects/chemistry_effects.yml"))
        {
            using var reader = new StreamReader(file.Open());
            var yaml = reader.ReadToEnd().Replace("castGroundShadow: false", "# Native shadow setting");
            file = new AssetFileMemory(path, Encoding.UTF8.GetBytes(yaml));
        }

        SendFile(file);
        return AssetFileAcceptResult.Consumed;
    }
}
