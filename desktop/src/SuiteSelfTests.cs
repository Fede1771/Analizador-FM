using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace FmGraphicsStudio;

public partial class MainWindow
{
    internal static async Task<int> RunSuiteTests(string output)
    {
        Directory.CreateDirectory(output);
        Environment.SetEnvironmentVariable("TOUCHLINE_SUITE_TEST", "1");
        var window = new MainWindow();
        window.EnableSuite(configFirst: true);
        window.Show();
        var results = new List<object>();
        async Task Check(string name, Func<Task> test)
        {
            try { await test(); results.Add(new { name, passed = true }); }
            catch (Exception ex) { results.Add(new { name, passed = false, error = ex.ToString() }); }
        }
        void Require(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        async Task Until(Func<bool> condition, int seconds = 30)
        {
            var deadline = DateTime.UtcNow.AddSeconds(seconds);
            while (!condition()) { if (DateTime.UtcNow > deadline) throw new TimeoutException("Suite state did not settle"); await Task.Delay(50); }
        }
        void Capture(string name)
        {
            window.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(window);
            var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(output, name)); png.Save(stream);
        }
        await Check("A Config-only window closes without starting the analyzer", async () => {
            var configOnly = new MainWindow();
            configOnly.EnableSuite(configFirst: true);
            configOnly.Show();
            Require(configOnly._analyzerService.ProcessId is null, "Config-only opened the analyzer");
            configOnly.Close();
            await Until(() => configOnly._closed);
            Require(configOnly._analyzerService.ProcessId is null, "Config-only left a backend running");
        });
        await Check("Config FM starts independently without starting the analyzer", async () => {
            Require(window.Title == "FMHub", "Unexpected main window title");
            Require(!window.AnalyzerActive && window._analyzerService.ProcessId is null, "Analyzer was required for Config FM");
            var pack = Path.Combine(output, "synthetic-pack"); Directory.CreateDirectory(pack);
            for (var i = 1; i <= 6; i++)
            {
                var bitmap = BitmapSource.Create(200, 200, 96, 96, PixelFormats.Bgra32, null, Enumerable.Repeat(new byte[] { 80, 160, 210, 255 }, 40000).SelectMany(pixel => pixel).ToArray(), 800);
                var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream = File.Create(Path.Combine(pack, (9000 + i) + ".png")); png.Save(stream);
            }
            await window.LoadFolder(pack);
            await Until(() => !window._busy && !window._updating);
            Require(window._rows.Count == 6 && window.GenerateButton.IsEnabled, "Config did not load all images");
            Capture("suite-config-desktop.png");
        });
        await Check("Both modules retain their state when switching in the same window", async () => {
            window.SearchBox.Text = "9001"; await Until(() => window._matches.Count == 1);
            var row = window._rows[0]; row.ResourceId = "99001";
            window.SelectModule(true); await window.EnsureAnalyzerAsync();
            await Until(() => window._analyzer?.CoreWebView2 is not null && window._analyzerMessage!.Visibility == Visibility.Collapsed, 90);
            var js = await window._analyzer!.ExecuteScriptAsync("window.__suitePreserved = 'kept'; document.title");
            Require(js.Contains("FM Hub"), "Analyzer document missing");
            var pid = window._analyzerService.ProcessId;
            window.SelectModule(false);
            Require(window.SearchBox.Text == "9001" && row.ResourceId == "99001", "Config lost edits or search");
            window.SelectModule(true); await window.EnsureAnalyzerAsync();
            Require(await window._analyzer.ExecuteScriptAsync("window.__suitePreserved") == "\"kept\"" && pid == window._analyzerService.ProcessId, "Analyzer reloaded on switching");
            Require(Application.Current.Windows.OfType<MainWindow>().Count() == 1, "More than one main window");
            window.SelectModule(false);
        });
        await Check("Config FM exports every included image even with a search active", async () => {
            await Until(() => window.GenerateButton.IsEnabled && !window._updating);
            window.GenerateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Until(() => File.Exists(Path.Combine(window._root!, "config.xml")) && !window._saving);
            var xml = XDocument.Load(Path.Combine(window._root!, "config.xml"));
            Require(xml.Descendants("list").Elements("record").Count() == 6, "Search changed export scope");
            Require(xml.ToString().Contains("99001/portrait"), "Edited ID missing in export");
        });
        await Check("Both sections fit the compact native window", async () => {
            window.Width = 760; window.Height = 680; await Task.Delay(350);
            Require(window.GenerateButton.IsVisible && window._configTab!.IsVisible && window.MainViewport.ActualHeight > 0, "Compact layout hid controls");
            Capture("suite-config-compact.png");
            window.Width = 1360; window.Height = 920;
        });
        await Check("Analyzer failure leaves Config FM available and supports retry", async () => {
            await window._analyzerService.StopAsync();
            window.ShowAnalyzerError("Prueba de recuperación: motor detenido.");
            window.SelectModule(false);
            Require(window._rows.Count == 6 && window.GenerateButton.IsEnabled, "Config unusable after analyzer stopped");
            window.SelectModule(true); await window.EnsureAnalyzerAsync();
            await Until(() => window._analyzerMessage!.Visibility == Visibility.Collapsed, 90);
            Require(window._analyzerService.ProcessId is not null, "Retry failed");
        });
        await Check("Analyzer Exit closes the suite and stops its owned process", async () => {
            var pid = window._analyzerService.ProcessId;
            await window._analyzer!.ExecuteScriptAsync("document.querySelector('[data-action=shutdown]').click()");
            await Until(() => window._closed);
            Require(window._analyzerService.ProcessId is null, "Backend still owned");
            if (pid.HasValue)
            {
                try { using var process = System.Diagnostics.Process.GetProcessById(pid.Value); Require(process.HasExited, "Backend survived stop"); }
                catch (ArgumentException) { }
            }
        });
        window._suiteCanClose = true; window._analyzer?.Dispose(); if (!window._closed) window.Close();
        var failures = results.Count(r => JsonSerializer.Serialize(r).Contains("\"passed\":false"));
        await File.WriteAllTextAsync(Path.Combine(output, "suite-test-results.json"), JsonSerializer.Serialize(new { passed = failures == 0, tests = results }, new JsonSerializerOptions { WriteIndented = true }));
        return failures == 0 ? 0 : 1;
    }
}
