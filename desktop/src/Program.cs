using System.Windows;
using System.IO;

namespace FmGraphicsStudio;

public static class Program
{
    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--self-test") return SelfTests.Run(args[1]);
        if (args.Length == 2 && args[0] == "--performance-test") return PerformanceTests.Run(args[1]);
        if (args.Length == 3 && args[0] == "--audit-folder") return PackAudit.Run(args[1], args[2]);
        if (args.Length == 1 && args[0] == "--register-shell") return ShellIntegration.Register() ? 0 : 1;
        if (args.Length == 1 && args[0] == "--unregister-shell") return ShellIntegration.Unregister() ? 0 : 1;
        using var instance = new Mutex(false, "Local\\TouchlineSuite-" + Environment.UserName);
        var diagnostic = args.Any(a => a.StartsWith("--", StringComparison.Ordinal) && a != "--folder");
        if (!diagnostic && !instance.WaitOne(0))
        {
            MessageBox.Show("FM Hub ya está abierto. Buscá su ventana en la barra de tareas.", "FM Hub", MessageBoxButton.OK, MessageBoxImage.Information);
            return 0;
        }
        if (OperatingSystem.IsWindows()) SetCurrentProcessExplicitAppUserModelID("FMHub.Desktop");
        var app = new Application();
        if (args.Length == 2 && (args[0] == "--cache-benchmark" || args[0] == "--cache-self-test"))
        {
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Startup += async (_, _) => {
                try { app.Shutdown(await (args[0] == "--cache-self-test" ? ImageCacheTests.Run(Path.GetFullPath(args[1])) : ImageCacheBenchmarks.Run(Path.GetFullPath(args[1])))); }
                catch (Exception ex) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "cache-benchmark-error.log"), ex.ToString()); app.Shutdown(1); }
            };
            return app.Run();
        }
        if (args.Length == 2 && args[0] == "--suite-self-test")
        {
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Startup += async (_, _) => {
                try { app.Shutdown(await MainWindow.RunSuiteTests(Path.GetFullPath(args[1]))); }
                catch (Exception ex) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1], "suite-error.log"), ex.ToString()); app.Shutdown(1); }
            };
            return app.Run();
        }
        if (args.Length == 3 && args[0] == "--ui-load-test")
        {
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Startup += async (_, _) => {
                try { app.Shutdown(await UiSelfTests.CheckLoad(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]))); }
                catch (Exception ex) { Directory.CreateDirectory(args[2]); File.WriteAllText(Path.Combine(args[2], "load-test-error.log"), ex.ToString()); app.Shutdown(1); }
            };
            return app.Run();
        }
        if (args.Length == 2 && args[0] == "--ui-self-test")
        {
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Startup += async (_,_) => {
                try { app.Shutdown(await UiSelfTests.Run(Path.GetFullPath(args[1]))); }
                catch (Exception ex) { Directory.CreateDirectory(args[1]); File.WriteAllText(Path.Combine(args[1],"ui-test-error.log"), ex.ToString()); app.Shutdown(1); }
            };
            return app.Run();
        }
        app.DispatcherUnhandledException += (_,e) => { MessageBox.Show(e.Exception.Message,"FM Hub",MessageBoxButton.OK,MessageBoxImage.Error); e.Handled=true; };
        MainWindow window;
        try { window=new MainWindow(); }
        catch(Exception ex) {
            var report=args.Length==2 && args[0]=="--startup-test"?args[1]:Path.Combine(AppContext.BaseDirectory,"startup-error.log");
            File.WriteAllText(report,ex.ToString());
            if(args.Length!=2 || args[0]!="--startup-test") MessageBox.Show(ex.Message,"No se pudo iniciar FM Hub",MessageBoxButton.OK,MessageBoxImage.Error);
            return 1;
        }
        if(args.Length==2 && args[0]=="--startup-test") { File.WriteAllText(args[1],"MainWindow initialized successfully"); return 0; }
        window.EnableSuite(args.Length == 2 && args[0] == "--folder");
        if (args.Length == 2 && args[0] == "--folder") window.Loaded += async (_,_) => await window.LoadFolder(args[1]);
        return app.Run(window);
    }
}
