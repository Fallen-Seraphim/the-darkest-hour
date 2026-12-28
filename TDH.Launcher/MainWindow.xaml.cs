using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace TDH.Launcher;

public partial class MainWindow : Window
{
    const string Auth = "https://auth.spacestation14.com/";
    readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromSeconds(60), MaxResponseContentBufferSize = 1024*1024 };
    readonly CancellationTokenSource lifetime = new();
    readonly string addressFile = Path.Combine(Distribution.Home, "address.txt");
    Process? client;

    [STAThread]
    public static void Main(string[] args)
    {
        if (args is ["--update-only"])
        {
            try
            {
                var result = Distribution.Install(true, new Progress<(string,double)>(), CancellationToken.None, true)
                    .GetAwaiter().GetResult();
                if (result != "")
                    File.WriteAllText(Path.Combine(Distribution.Home,"last-update.txt"),
                        $"{DateTime.UtcNow:O} {Distribution.Version} {Path.GetFileName(result)}");
            }
            catch (Exception ex)
            {
                Environment.ExitCode = 1;
                Directory.CreateDirectory(Distribution.Home);
                File.WriteAllText(Path.Combine(Distribution.Home,"update-error.txt"), ex.GetType().Name+" "+ex.Message);
            }
            return;
        }
        var app = new Application();
        var window = new MainWindow();
        if (args is ["--preview"])
            window.ContentRendered += (_,_) =>
            {
                var view = (FrameworkElement)window.Content;
                var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
                bitmap.Render(view);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bitmap));
                using var output = File.Create("launcher-preview.png");
                png.Save(output);
                window.Close();
            };
        else
            window.Loaded += window.CheckUpdates;
        app.Run(window);
    }

    public MainWindow()
    {
        InitializeComponent();
        var random = new Random(2318);
        for (var i = 0; i < 420; i++)
        {
            double size = random.NextDouble()*1.7+.3;
            var dot = new Ellipse { Width=size, Height=size, Fill=Brushes.White, Opacity=random.NextDouble()*.65 };
            Canvas.SetLeft(dot, random.NextDouble()*530);
            Canvas.SetTop(dot, random.NextDouble()*580);
            Stars.Children.Add(dot);
        }
        try { if (File.Exists(addressFile)) Address.Text = File.ReadAllText(addressFile); Refresh(); }
        catch (IOException) { Status.Text = "Не удалось прочитать локальные настройки."; }
        Address.TextChanged += (_,_) => Server.Text = "Сервер не проверен";
        Closed += (_,_) => { lifetime.Cancel(); http.Dispose(); };
    }

    void Refresh()
    {
        var active = Distribution.Active;
        VersionText.Text = $"Лаунчер {Distribution.Version.ToString(3)}   •   " + (active == null ? "Клиент ещё не установлен" :
            "Сборка  " + File.ReadAllText(Path.Combine(active,"version.txt")));
        Play.Content = active == null ? "УСТАНОВИТЬ И ИГРАТЬ" : "ИГРАТЬ";
    }

    void Mode(object sender, RoutedEventArgs e)
    {
        Login.Visibility = Account.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        Secret.Clear();
        Code.Clear();
    }

    Uri Endpoint()
    {
        var value = Address.Text.Trim();
        if (!value.Contains("://")) value = "ss14://" + value;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("ss14" or "ss14s")
            || uri.Host.Length == 0 || uri.UserInfo != "" || uri.AbsolutePath is not ("" or "/")
            || uri.Query != "" || uri.Fragment != "" || uri.Port == 0)
            throw new InvalidDataException("Укажите IP или домен, например 127.0.0.1:1212.");
        var secure = uri.Scheme == "ss14s";
        return new UriBuilder(secure ? "https" : "http", uri.Host, uri.Port < 0 ? (secure ? 443 : 1212) : uri.Port).Uri;
    }

    async Task<JsonElement> Get(Uri endpoint, string path)
    {
        using var resp = await http.GetAsync(new Uri(endpoint,path), lifetime.Token);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadFromJsonAsync<JsonElement>(lifetime.Token);
    }

    async Task Query()
    {
        Status.Text = "Проверка сервера…";
        var status = await Get(Endpoint(),"status");
        Server.Text = $"{status.GetProperty("name").GetString()}   •   Игроков: {status.GetProperty("players")}";
        Status.Text = "Сервер доступен";
    }

    async Task<string> Install(bool online) => await Distribution.Install(online,
        new Progress<(string text,double value)>(p =>
        {
            Progress.IsIndeterminate = p.value == 0;
            Status.Text = p.text;
            Progress.Value = p.value;
        }), lifetime.Token);

    async Task Connect()
    {
        if (client is { HasExited:false }) throw new InvalidDataException("Клиент уже запущен.");
        var endpoint = Endpoint();
        var name = User.Text.Trim();
        if (name.Length == 0) throw new InvalidDataException("Введите имя игрока.");
        await Query();
        Status.Text = "Получение параметров входа…";
        var info = await Get(endpoint,"info");
        var auth = info.GetProperty("auth");
        var mode = auth.GetProperty("mode").GetString();
        if (mode == "Required" && Account.IsChecked != true && !endpoint.IsLoopback)
            throw new InvalidDataException("Этот сервер требует входа через аккаунт SS14.");
        if (info.TryGetProperty("privacy_policy",out var policy) && policy.ValueKind == JsonValueKind.Object)
        {
            if (!Uri.TryCreate(policy.GetProperty("link").GetString(),UriKind.Absolute,out var link) || link.Scheme != "https")
                throw new InvalidDataException("Некорректная ссылка на политику сервера.");
            Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute=true });
            if (MessageBox.Show(this,$"Вы принимаете политику сервера?\n{link}", "Политика сервера",MessageBoxButton.YesNo,
                MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
        }
        var host = new UriBuilder("udp",endpoint.Host,endpoint.Port).Uri;
        if (info.TryGetProperty("connect_address",out var address) && !string.IsNullOrWhiteSpace(address.GetString()))
        {
            var target = new Uri(address.GetString()!, UriKind.Absolute);
            if (target.Scheme != "udp" || target.Port <= 0 || target.UserInfo != "" || target.Host == "")
                throw new InvalidDataException("Неизвестный адрес игрового сервера.");
            host = new UriBuilder("udp",target.Host,target.Port).Uri;
        }
        var root = Distribution.Active ?? await Install(false);
        var start = new ProcessStartInfo(Distribution.Executable(root)) { UseShellExecute=false, WorkingDirectory=root };
        foreach (var key in new[]{"TOKEN","USERID","PUBKEY","SERVER","ALLOW_HWID"}) start.Environment.Remove("ROBUST_AUTH_"+key);
        if (Account.IsChecked == true && mode != "Disabled")
        {
            if (Secret.Password.Length == 0) throw new InvalidDataException("Введите пароль SS14.");
            Status.Text = "Авторизация SS14…";
            using var result = await http.PostAsJsonAsync(Auth+"api/auth/authenticate",
                new { username=name, password=Secret.Password, tfaCode=Code.Text.Trim() is "" ? null : Code.Text.Trim() }, lifetime.Token);
            var data = await result.Content.ReadFromJsonAsync<JsonElement>(lifetime.Token);
            if (!result.IsSuccessStatusCode)
                throw new InvalidDataException(data.TryGetProperty("code",out var code) && code.ToString() is "3" or "4" or "TfaRequired" or "TfaInvalid"
                    ? "Введите пароль и актуальный код 2FA." : "SS14 отклонил вход. Проверьте данные аккаунта.");
            name = data.GetProperty("username").GetString()!;
            start.Environment["ROBUST_AUTH_USERID"] = data.GetProperty("userId").GetGuid().ToString();
            start.Environment["ROBUST_AUTH_TOKEN"] = data.GetProperty("token").GetString();
            start.Environment["ROBUST_AUTH_SERVER"] = Auth;
            start.Environment["ROBUST_AUTH_PUBKEY"] = auth.GetProperty("public_key").GetString();
        }
        foreach (var arg in new[]{"--connect","--connect-address",host.AbsoluteUri,"--username",name}) start.ArgumentList.Add(arg);
        File.WriteAllText(addressFile,Address.Text.Trim());
        start.CreateNoWindow = true;
        client = Process.Start(start) ?? throw new InvalidDataException("Не удалось запустить клиент.");
        client.StartInfo.Environment.Remove("ROBUST_AUTH_TOKEN");
        Status.Text = "Клиент TDH запущен";
        Progress.Value = 100;
        _ = Watch(client);
    }

    async Task Watch(Process process)
    {
        await process.WaitForExitAsync();
        if (client != process) return;
        Status.Text = process.ExitCode == 0 ? "Клиент закрыт" : $"Клиент завершился с кодом {process.ExitCode}. Проверьте версию сборки и .NET 10.";
        client = null;
        process.Dispose();
    }

    async Task Run(Func<Task> action)
    {
        Play.IsEnabled = Update.IsEnabled = Form.IsEnabled = false;
        Progress.IsIndeterminate = true;
        try { await action(); Refresh(); }
        catch (InvalidDataException ex) { Status.Text = ex.Message; }
        catch (OperationCanceledException) { Status.Text = "Истекло время ожидания."; }
        catch (HttpRequestException ex) { Status.Text = $"Нет ответа от сервера. Проверьте адрес и порт. {ex.StatusCode}"; }
        catch (Exception ex) { Status.Text = $"Не удалось выполнить операцию ({ex.GetType().Name}). Проверьте файлы и адрес."; }
        finally
        {
            Secret.Clear(); Code.Clear();
            Progress.IsIndeterminate = false;
            Play.IsEnabled = Update.IsEnabled = Form.IsEnabled = true;
        }
    }

    async void Probe(object sender, RoutedEventArgs e) => await Run(Query);
    async void StartGame(object sender, RoutedEventArgs e) => await Run(Connect);
    async void CheckUpdates(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        var old = Distribution.Active;
        var current = await Install(true);
        if (current == "") { Close(); return; }
        Status.Text = current == old ? "Установлена последняя версия." : "HD-клиент готов к игре.";
        Progress.Value = 100;
    });
}
