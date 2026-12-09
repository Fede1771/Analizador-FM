using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.IO.Enumeration;

namespace FmGraphicsStudio;

public class RangeObservableCollection<T> : ObservableCollection<T>
{
    private bool _suppressNotification;

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (!_suppressNotification) base.OnCollectionChanged(e);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (!_suppressNotification) base.OnPropertyChanged(e);
    }

    public void AddRange(IEnumerable<T> items)
    {
        _suppressNotification = true;
        try
        {
            foreach (var item in items) Add(item);
        }
        finally
        {
            _suppressNotification = false;
            OnPropertyChanged(new(nameof(Count)));
            OnPropertyChanged(new("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }

    public void ReplaceAll(IEnumerable<T> items)
    {
        _suppressNotification = true;
        try
        {
            Clear();
            foreach (var item in items) Add(item);
        }
        finally
        {
            _suppressNotification = false;
            OnPropertyChanged(new(nameof(Count)));
            OnPropertyChanged(new("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }
    }
}

public record Preset(string Key, string Name, string Group, string Entity, string Suffix)
{
    public string Target(string id) => $"graphics/pictures/{Entity}/{id}/{Suffix}";
    public override string ToString() => Name;
}

public static class Presets
{
    public static readonly IReadOnlyList<Preset> All = Build();
    private static List<Preset> Build()
    {
        var p = new List<Preset> {
            new("face", "Retratos · Normal", "Retratos", "person", "portrait")
        };
        foreach (var (key, title, entity) in new[] { ("club", "Clubes", "club"), ("competition", "Competiciones", "comp"), ("nation", "Naciones", "nation") })
            foreach (var (size, label, suffix) in new[] {
                ("normal", "Normal", "logo"), ("small", "Pequeño", "icon"), ("huge", "Grande", "logo/huge"),
                ("left", "Franja izquierda", "logo/background/left"), ("right", "Franja derecha", "logo/background/right") })
                p.Add(new($"{key}-{size}", $"{title} · {label}", "Escudos", entity, suffix));
        foreach (var (key, title) in new[] { ("home", "Local"), ("away", "Visitante"), ("third", "Tercera") })
            p.Add(new($"kit-{key}", $"Camisetas · {title}", "Camisetas", "team", $"kits/{key}"));
        foreach (var (key, title, entity) in new[] { ("team", "Equipos", "team"), ("stadium", "Estadios", "stadium"), ("person", "Personas", "person"), ("competition", "Competiciones", "comp") })
            p.Add(new($"background-{key}", $"Fondos · {title}", "Fondos", entity, "background"));
        return p;
    }
    public static Preset ByKey(string key) => All.First(p => p.Key == key);

    public static (Preset Preset, string ResourceId)? TryMatchTarget(string target)
    {
        const string prefix = "graphics/pictures/";
        if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var rest = target.AsSpan(prefix.Length);
        var entityEnd = rest.IndexOf('/');
        if (entityEnd < 0) return null;
        var afterEntity = rest[(entityEnd + 1)..];
        var idEnd = afterEntity.IndexOf('/');
        if (idEnd < 0) return null;
        var entity = rest[..entityEnd];
        var suffix = afterEntity[(idEnd + 1)..];
        foreach (var preset in All)
            if (entity.Equals(preset.Entity, StringComparison.OrdinalIgnoreCase) && suffix.Equals(preset.Suffix, StringComparison.OrdinalIgnoreCase))
                return (preset, afterEntity[..idEnd].ToString());
        return null;
    }

}

public class GraphicRow : INotifyPropertyChanged
{
    private string _id = "";
    private bool _included = true;
    private Preset _preset = Presets.All[0];
    private string _problem = "";
    public required string FullPath { get; init; }
    public required string RelativePath { get; init; }
    public string? OriginalTarget { get; set; }
    private string? _fileName;
    private string? _source;
    private string? _target;
    public string FileName => _fileName ??= Path.GetFileName(FullPath);
    public string Source => _source ??= Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
    // The worker that saves XML must never share mutable, UI-bound rows.
    public GraphicRow Snapshot() => new() { FullPath = FullPath, RelativePath = RelativePath,
        ResourceId = ResourceId, Included = Included, Preset = Preset, OriginalTarget = OriginalTarget,
        _fileName = this._fileName, _source = this._source, _target = this._target };
    public string ResourceId { get => _id; set { if (_id == value) return; _id = value.Trim(); _target = null; Changed(); Changed(nameof(Target)); Changed(nameof(ShortTarget)); } }
    public bool Included { get => _included; set { if (_included == value) return; _included = value; Changed(); Changed(nameof(Status)); } }
    public Preset Preset { get => _preset; set { if (_preset == value) return; _preset = value; _target = null; Changed(); Changed(nameof(Target)); Changed(nameof(ShortTarget)); Changed(nameof(PresetLabel)); } }
    public string PresetLabel => Preset.Name;
    public string Target => _target ??= Preset.Target(ResourceId);
    public string ShortTarget => Target.Replace("graphics/pictures/", "");
    public string Problem { get => _problem; set { if (_problem == value) return; _problem = value; Changed(); Changed(nameof(Status)); Changed(nameof(IsValid)); } }
    public bool IsValid => Problem.Length == 0;
    public string Status => !Included ? "Excluido" : IsValid ? "Listo" : Problem;
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public record ScanResult(List<GraphicRow> Rows, List<string> Warnings, ValidationIndex? Validation = null);

public readonly record struct PackProgress(string Phase, int Processed, int? Total = null)
{
    public int Batch => Math.Max(1, (Processed + MappingEngine.BatchSize - 1) / MappingEngine.BatchSize);
}

public static class MappingEngine
{
    public const int BatchSize = 100_000;
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };
    public static bool IsValidId(string id)
    {
        if (id.Length == 0) return false;
        var positive = false;
        foreach (var c in id) { if (c < '0' || c > '9') return false; positive |= c != '0'; }
        return positive;
    }
    public static string SuggestId(string stem)
    {
        var start = -1;
        var end = -1;
        for (var i = 0; i < stem.Length; i++)
        {
            if (stem[i] is >= '0' and <= '9')
            { if (end >= 0) return ""; if (start < 0) start = i; }
            else if (start >= 0 && end < 0) end = i;
        }
        return start < 0 ? "" : stem[start..(end < 0 ? stem.Length : end)];
    }
    public static ScanResult Scan(string root, bool recursive, Preset preset, CancellationToken token = default,
        IProgress<int>? progress = null, Action<GraphicRow>? prepareRow = null,
        IProgress<PackProgress>? batchProgress = null, Action<IReadOnlyList<GraphicRow>>? batchCompleted = null)
        => ScanCore(root, recursive, preset, token, progress, prepareRow, batchProgress, batchCompleted);

    internal static ScanResult ScanCore(string root, bool recursive, Preset preset, CancellationToken token = default,
        IProgress<int>? progress = null, Action<GraphicRow>? prepareRow = null,
        IProgress<PackProgress>? batchProgress = null, Action<IReadOnlyList<GraphicRow>>? batchCompleted = null,
        Func<string, IEnumerable<(string Path, FileAttributes Attributes)>>? entriesProvider = null)
    {
        root = Path.GetFullPath(root);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("La carpeta no existe.");
        var rows = new List<GraphicRow>();
        var batch = new List<GraphicRow>(BatchSize);
        var warnings = new List<string>();
        var validation = new ValidationIndex();
        var pending = new Stack<string>();
        var visitedCanonical = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void FinishBatch()
        {
            if (batch.Count == 0) return;
            validation.AddRange(batch, token);
            batchCompleted?.Invoke(batch);
            batchProgress?.Report(new("Cargando y validando", rows.Count));
            progress?.Report(rows.Count);
            batch.Clear();
        }
        pending.Push(root);
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var folder = pending.Pop();
            string canonicalFolder;
            try { canonicalFolder = GetCanonicalDirectoryPath(folder); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            { warnings.Add($"Enlace inaccesible omitido: {folder}"); continue; }
            if (IsIconFacesDirectory(folder) || IsIconFacesDirectory(canonicalFolder))
            { warnings.Add($"Se omitió iconfaces (no se usa en FM26): {folder}"); continue; }
            if (!visitedCanonical.Add(canonicalFolder)) continue;
            try
            {
                // Attributes arrive with the directory entry: no per-image stat/open call.
                var entries = entriesProvider?.Invoke(folder) ?? new FileSystemEnumerable<(string Path, FileAttributes Attributes)>(folder,
                    (ref FileSystemEntry entry) => (entry.ToFullPath(), entry.Attributes),
                    new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = false });
                foreach (var entry in entries)
                {
                    token.ThrowIfCancellationRequested();
                    if ((entry.Attributes & FileAttributes.Directory) != 0)
                    { if (recursive) pending.Push(entry.Path); continue; }
                    if (!Extensions.Contains(Path.GetExtension(entry.Path))) continue;
                    if ((entry.Attributes & FileAttributes.Offline) != 0)
                    { warnings.Add($"Archivo en la nube no descargado omitido: {entry.Path}"); continue; }
                    var row = new GraphicRow { FullPath = entry.Path, RelativePath = Path.GetRelativePath(root, entry.Path),
                        ResourceId = SuggestId(Path.GetFileNameWithoutExtension(entry.Path)), Preset = preset };
                    prepareRow?.Invoke(row);
                    rows.Add(row);
                    batch.Add(row);
                    if (batch.Count == BatchSize) FinishBatch();
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            { warnings.Add($"No se pudo leer: {folder}"); }
        }
        FinishBatch();
        token.ThrowIfCancellationRequested();
        rows.Sort((a,b) => StringComparer.OrdinalIgnoreCase.Compare(a.RelativePath,b.RelativePath));
        token.ThrowIfCancellationRequested();
        return new(rows, warnings, validation);
    }

    private static bool IsIconFacesDirectory(string path) => Path.GetFullPath(path)
        .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        .Any(part => part.Equals("iconfaces", StringComparison.OrdinalIgnoreCase));

    public static bool IsFaceIconTarget(string? target)
    {
        const string prefix = "graphics/pictures/person/";
        if (target is null || !target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        var rest = target.AsSpan(prefix.Length);
        return rest.EndsWith("/icon", StringComparison.OrdinalIgnoreCase) && rest.IndexOf('/') == rest.Length - 5;
    }

    private static string GetCanonicalDirectoryPath(string path)
    {
        // Resolve every ancestor too: junction/child/back can otherwise bypass
        // the visited set even when the last component is an ordinary directory.
        var full = Path.GetFullPath(path);
        var current = Path.GetPathRoot(full)!;
        foreach (var segment in full[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            var di = new DirectoryInfo(current);
            if (di.LinkTarget is not null)
            {
                var target = di.ResolveLinkTarget(returnFinalTarget: true);
                if (target is not null) current = Path.GetFullPath(target.FullName);
            }
        }
        return Path.TrimEndingDirectorySeparator(current);
    }
    public static void Validate(IReadOnlyList<GraphicRow> rows, CancellationToken token = default)
    {
        var targets = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var sources = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            row.Problem = IsValidId(row.ResourceId) ? "" : "Falta un ID válido";
            if (IsFaceIconTarget(row.Target)) row.Problem = "Los iconos de caras ya no están disponibles";
            if (!row.Included) continue;
            sources[row.Source] = sources.GetValueOrDefault(row.Source) + 1;
            if (row.IsValid) targets[row.Target] = targets.GetValueOrDefault(row.Target) + 1;
        }
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            if (!row.Included) continue;
            if (row.IsValid && targets.GetValueOrDefault(row.Target) > 1) row.Problem = "Destino duplicado";
            if (sources[row.Source] > 1) row.Problem = "Nombre base duplicado";
        }
    }
    public static XDocument ReadConfig(string path)
    {
        return ReadConfig(File.ReadAllBytes(path));
    }
    public static XDocument ReadConfig(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var doc = XDocument.Load(reader);
        if (doc.Root?.Name != "record") throw new InvalidDataException("El XML no tiene la raíz <record> de un config de Football Manager.");
        if (doc.Root.Elements("list").Count(e => (string?)e.Attribute("id") == "maps") > 1)
            throw new InvalidDataException("El XML contiene más de una lista maps. Revisalo antes de combinar.");
        return doc;
    }
    public static Dictionary<string, (string ResourceId, Preset Preset)> ParseExistingMappings(XDocument doc)
    {
        var dict = new Dictionary<string, (string, Preset)>(StringComparer.OrdinalIgnoreCase);
        var maps = doc.Root?.Elements("list").FirstOrDefault(e => (string?)e.Attribute("id") == "maps");
        if (maps is null) return dict;
        foreach (var record in maps.Elements("record"))
        {
            var from = (string?)record.Attribute("from");
            var to = (string?)record.Attribute("to");
            if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to)) continue;
            var matched = Presets.TryMatchTarget(to);
            if (matched.HasValue)
            {
            dict[from.Replace('\\', '/')] = (matched.Value.ResourceId, matched.Value.Preset);
            }
        }
        return dict;
    }
    public static XDocument Build(IReadOnlyList<GraphicRow> rows, XDocument? existing = null)
    {
        Validate(rows);
        var selected = rows.Where(r => r.Included).ToList();
        if (selected.Count == 0) throw new InvalidOperationException("Elegí al menos una imagen.");
        if (selected.Any(r => !r.IsValid)) throw new InvalidOperationException("Corregí los IDs y duplicados de las imágenes seleccionadas antes de generar.");
        var doc = existing is null ? new XDocument(new XElement("record",
            new XComment(" Generated by FM Hub "),
            new XElement("boolean",new XAttribute("id","preload"),new XAttribute("value","false")),
            new XElement("boolean",new XAttribute("id","amap"),new XAttribute("value","false")),
            new XElement("list",new XAttribute("id","maps")))) : new XDocument(existing);
        var root = doc.Root!;
        // ReadConfig retains formatting as text nodes. Removing/replacing records
        // would otherwise leave empty lines and force XmlWriter into mixed-content
        // mode, joining all new mappings on the final line. Normalize only the two
        // structural containers; leave comments and custom element content intact.
        RemoveFormatting(root);
        var maps = root.Elements("list").SingleOrDefault(e => (string?)e.Attribute("id") == "maps");
        if (maps is null) { maps = new XElement("list",new XAttribute("id","maps")); root.Add(maps); }
        RemoveFormatting(maps);
        // Remove obsolete face icons from merged configs too. Save keeps an exact backup.

        var targets = selected.Select(r => r.Target).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var imported = rows.Where(r => r.OriginalTarget is not null)
            .Select(r => (r.Source.ToUpperInvariant(), r.OriginalTarget!.ToUpperInvariant())).ToHashSet();
        // Rebuild once. Individual Remove calls over retained siblings are quadratic.
        maps.ReplaceNodes(maps.Nodes().Where(n => n is not XElement e || e.Name != "record" ||
            !(IsFaceIconTarget((string?)e.Attribute("to")) || targets.Contains((string?)e.Attribute("to") ?? "") ||
            imported.Contains((((string?)e.Attribute("from") ?? "").Replace('\\', '/').ToUpperInvariant(),
                               ((string?)e.Attribute("to") ?? "").ToUpperInvariant())))).ToArray());
        foreach (var row in selected) maps.Add(new XElement("record",new XAttribute("from",row.Source),new XAttribute("to",row.Target)));
        doc.Declaration = null;
        return doc;
    }
    public static string XmlText(XDocument document)
    {
        var builder = new StringBuilder();
        using (var writer = XmlWriter.Create(builder,new XmlWriterSettings { OmitXmlDeclaration=true, Indent=true, NewLineChars="\r\n" })) document.Save(writer);
        return builder.ToString();
    }
    private static void RemoveFormatting(XElement element) => element.ReplaceNodes(element.Nodes()
        .Where(n => n is not XText t || n is XCData || !string.IsNullOrWhiteSpace(t.Value)).ToArray());

    public static string? Save(string root, IReadOnlyList<GraphicRow> rows, bool merge, byte[]? expectedExisting) =>
        StreamingConfig.Save(root, rows.Select(MappingRecord.FromRow).ToArray(), merge, ConfigStamp.FromBytes(expectedExisting));

}

public static class CacheCleaner
{
    public static (int Deleted, int Skipped) Clean(string root)
    {
        var deleted = 0;
        var skipped = 0;
        void Visit(string folder)
        {
            if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) { skipped++; return; }
            foreach (var entry in Directory.EnumerateFileSystemEntries(folder))
            {
                try
                {
                    var attributes = File.GetAttributes(entry);
                    if ((attributes & FileAttributes.ReparsePoint) != 0) { skipped++; continue; }
                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        Visit(entry);
                        if (!Directory.EnumerateFileSystemEntries(entry).Any()) Directory.Delete(entry);
                    }
                    else { File.Delete(entry); deleted++; }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { skipped++; }
            }
        }
        Visit(root);
        return (deleted, skipped);
    }
}

public static class ShellIntegration
{
    private const string KeyPath = @"Software\Classes\Directory\shell\FMGraphicsStudio";
    private const string BgKeyPath = @"Software\Classes\Directory\Background\shell\FMGraphicsStudio";

    public static bool IsRegistered()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(KeyPath);
            return key is not null;
        }
        catch { return false; }
    }

    public static bool Register()
    {
        try
        {
            var exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "FMHub.exe");
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                key.SetValue("", "Configurar gráficos con FM Hub");
                key.SetValue("Icon", $"\"{exe}\"");
                using var cmd = key.CreateSubKey("command");
                cmd.SetValue("", $"\"{exe}\" --folder \"%1\"");
            }
            using (var bgKey = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(BgKeyPath))
            {
                bgKey.SetValue("", "Configurar gráficos con FM Hub");
                bgKey.SetValue("Icon", $"\"{exe}\"");
                using var cmd = bgKey.CreateSubKey("command");
                cmd.SetValue("", $"\"{exe}\" --folder \"%V\"");
            }
            return true;
        }
        catch { return false; }
    }

    public static bool Unregister()
    {
        try
        {
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(KeyPath, false);
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(BgKeyPath, false);
            return true;
        }
        catch { return false; }
    }
}
