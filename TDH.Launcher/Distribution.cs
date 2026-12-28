using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TDH.Launcher;

internal static class Distribution
{
    const string Archive = "TDH-HD-win-x64.zip";
    const string Launcher = "TDH.Launcher.exe";
    internal static readonly Version Version = Assembly.GetExecutingAssembly().GetName().Version!;
    const string Feed = "https://api.github.com/repos/Fallen-Seraphim/the-darkest-hour/releases/latest";
    internal static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TDH", "Launcher");
    static readonly string Pointer = Path.Combine(Home, "active.txt");
    static readonly HttpClient Github = new() { Timeout = TimeSpan.FromMinutes(30) };
    internal static string? Active
    {
        get
        {
            if (!File.Exists(Pointer)) return null;
            var id = File.ReadAllText(Pointer);
            if (id.Length != 64 || !id.All(Uri.IsHexDigit)) return null;
            var root = Path.Combine(Home, id);
            return File.Exists(Executable(root)) && File.Exists(Path.Combine(root,"version.txt")) ? root : null;
        }
    }

    internal static string Executable(string root) => Path.Combine(root,"bin","Content.Client","Content.Client.exe");

    internal static async Task<string> Install(bool online, IProgress<(string,double)> report, CancellationToken token,
        bool updateOnly = false)
    {
        Directory.CreateDirectory(Home);
        var archive = Path.Combine(AppContext.BaseDirectory, Archive);
        string? digest = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "BundleHash")?.Value;
        if (!online && File.Exists(archive) && digest != null)
            return await Extract(archive, digest, report, token);

        report.Report(("Проверка релиза TDH на GitHub…", 0));
        using var request = new HttpRequestMessage(HttpMethod.Get, Feed);
        request.Headers.UserAgent.ParseAdd("TDH-Launcher/1.0");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using var response = await Github.SendAsync(request, timeout.Token);
        if (!response.IsSuccessStatusCode)
            throw new InvalidDataException($"Релиз недоступен (HTTP {(int)response.StatusCode}). Для локальной установки положите архив рядом с лаунчером.");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
        var assets = json.RootElement.GetProperty("assets");
        if (online && await UpgradeLauncher(assets, report, token, updateOnly))
            return "";
        var (url, expected, length) = Asset(assets, Archive);
        if (Active is { } current && Path.GetFileName(current) == expected) return current;
        if (File.Exists(archive) && digest == expected)
            return await Extract(archive, expected, report, token);
        var temp = await Download(url, length, "HD-клиента", report, token);
        try { return await Extract(temp, expected, report, token); }
        finally { File.Delete(temp); }
    }

    static (Uri, string, long) Asset(JsonElement assets, string name)
    {
        var asset = assets.EnumerateArray().FirstOrDefault(a => a.GetProperty("name").GetString() == name);
        if (asset.ValueKind == JsonValueKind.Undefined || !asset.TryGetProperty("digest", out var hash)
            || hash.GetString() is not { } sha || !sha.StartsWith("sha256:"))
            throw new InvalidDataException($"В релизе отсутствует {name} с контрольной суммой.");
        var digest = sha[7..].ToUpperInvariant();
        if (digest.Length != 64 || !digest.All(Uri.IsHexDigit)) throw new InvalidDataException("Ошибка SHA-256.");
        var url = new Uri(asset.GetProperty("browser_download_url").GetString()!);
        if (url.Scheme != "https" || url.Host != "github.com" ||
            !url.AbsolutePath.StartsWith("/Fallen-Seraphim/the-darkest-hour/releases/download/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Неизвестный источник сборки.");
        return (url, digest, asset.GetProperty("size").GetInt64());
    }

    static async Task<bool> UpgradeLauncher(JsonElement assets, IProgress<(string,double)> report,
        CancellationToken token, bool updateOnly)
    {
        var (url, hash, length) = Asset(assets, Launcher);
        var exe = Environment.ProcessPath!;
        static string Hash(string path)
        {
            using var stream = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(stream));
        }
        if (Hash(exe) == hash) return false;
        var folder = Path.Combine(Home, "versions", hash);
        var target = Path.Combine(folder, Launcher);
        if (!File.Exists(target) || Hash(target) != hash)
        {
            var temp = await Download(url, length, "лаунчера", report, token);
            try
            {
                if (Hash(temp) != hash) throw new InvalidDataException("Ошибка проверки лаунчера.");
                Directory.CreateDirectory(folder);
                File.Move(temp, target, true);
            }
            finally { File.Delete(temp); }
        }
        var v = FileVersionInfo.GetVersionInfo(target);
        if (new Version(v.FileMajorPart,v.FileMinorPart,v.FileBuildPart,v.FilePrivatePart) <= Version) return false;
        var next = new ProcessStartInfo(target) { WorkingDirectory=folder, UseShellExecute=false };
        if (updateOnly) next.ArgumentList.Add("--update-only");
        using var process = Process.Start(next) ?? throw new InvalidDataException("Не удалось запустить обновление.");
        if (updateOnly)
        {
            await process.WaitForExitAsync(token);
            if (process.ExitCode != 0) throw new InvalidDataException("Ошибка запуска новой версии.");
        }
        return true;
    }

    static async Task<string> Download(Uri url, long length, string title, IProgress<(string,double)> report, CancellationToken token)
    {
        var temp = Path.Combine(Home, Guid.NewGuid()+".partial");
        try
        {
            using var download = await Github.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            download.EnsureSuccessStatusCode();
            await using var input = await download.Content.ReadAsStreamAsync(token);
            await using (var output = File.Create(temp))
            {
                var buffer = new byte[131072];
                int count;
                while ((count = await input.ReadAsync(buffer, token)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0,count), token);
                    report.Report(($"Загрузка {title}   •   {output.Position / 1048576:N0} / {length / 1048576:N0} МиБ", 65.0 * output.Position / length));
                }
                if (output.Position != length) throw new InvalidDataException("Неполная загрузка.");
            }
            return temp;
        }
        catch { File.Delete(temp); throw; }
    }

    static Task<string> Extract(string archive, string digest, IProgress<(string,double)> report, CancellationToken token) =>
        Task.Run(() =>
        {
            report.Report(("Проверка целостности сборки…", 67));
            using var stream = File.OpenRead(archive);
            var hash = Convert.ToHexString(SHA256.HashData(stream));
            if (!hash.Equals(digest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Архив повреждён или от другой версии лаунчера.");
            var target = Path.Combine(Home, hash);
            var stage = Path.Combine(Home, Guid.NewGuid().ToString());
            Directory.CreateDirectory(stage);
            try
            {
                stream.Position = 0;
                using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
                var i = 0;
                foreach (var entry in zip.Entries)
                {
                    token.ThrowIfCancellationRequested();
                    var path = Path.GetFullPath(Path.Combine(stage, entry.FullName));
                    if (!path.StartsWith(stage + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Некорректный путь в архиве.");
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    entry.ExtractToFile(path);
                    if (++i % 100 == 0) report.Report(($"Установка HD-клиента   •   {i:N0} / {zip.Entries.Count:N0}", 70 + 30.0*i/zip.Entries.Count));
                }
                foreach (var file in new[] { Executable(stage), Path.Combine(stage,"Resources","manifest.yml"),
                    Path.Combine(stage,"version.txt"), Path.Combine(stage,"bin","Content.Client","Robust.Client.dll") })
                    if (!File.Exists(file)) throw new InvalidDataException("Неполная сборка TDH.");
                if (!Directory.Exists(target)) Directory.Move(stage,target);
                File.WriteAllText(stage+".txt", hash);
                File.Move(stage+".txt", Pointer, true);
                return target;
            }
            finally { if (Directory.Exists(stage)) Directory.Delete(stage,true); }
        }, token);
}
