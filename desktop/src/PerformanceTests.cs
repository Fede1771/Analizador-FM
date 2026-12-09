using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace FmGraphicsStudio;

// Entirely synthetic. The supplied output directory contains every fixture,
// temporary file, config and backup used by this test; no real pack is opened.
public static class PerformanceTests
{
    public static int Run(string output)
    {
        output = Path.GetFullPath(output);
        Directory.CreateDirectory(output);
        var folder = Path.Combine(output, "synthetic-pack-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "config.xml");
        const int count = 600_000;
        var stages = new List<object>();
        T Measure<T>(string name, Func<T> action)
        {
            var allocated = GC.GetTotalAllocatedBytes(false);
            var timer = Stopwatch.StartNew();
            var result = action();
            stages.Add(new { name, seconds = timer.Elapsed.TotalSeconds, allocatedMiB = (GC.GetTotalAllocatedBytes(false) - allocated) / 1048576.0 });
            return result;
        }
        static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
        try
        {
            Measure("create_existing_formatted_XML", () =>
            {
                using var writer = XmlWriter.Create(path, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true,
                    Encoding = new UTF8Encoding(false), NewLineChars = "\r\n" });
                writer.WriteComment("preserve prolog");
                writer.WriteStartElement("record"); writer.WriteAttributeString("custom", "preserved");
                writer.WriteComment("preserve root comment");
                writer.WriteStartElement("boolean"); writer.WriteAttributeString("id", "preload");
                writer.WriteAttributeString("value", "true"); writer.WriteEndElement();
                writer.WriteStartElement("custom"); writer.WriteCData("  preserve significant spaces  "); writer.WriteEndElement();
                writer.WriteStartElement("list"); writer.WriteAttributeString("id", "maps"); writer.WriteAttributeString("custom", "maps");
                writer.WriteComment("preserve maps comment");
                for (var i = 1; i <= count; i++)
                {
                    writer.WriteStartElement("record"); writer.WriteAttributeString("from", $"face_{i}");
                    writer.WriteAttributeString("to", $"graphics/pictures/person/{i}/portrait"); writer.WriteEndElement();
                }
                writer.WriteStartElement("record"); writer.WriteAttributeString("from", "unrelated");
                writer.WriteAttributeString("to", "graphics/pictures/club/999/logo"); writer.WriteEndElement();
                writer.WriteEndElement(); writer.WriteEndElement();
                return true;
            });
            var existing = Measure("stream_import_existing_XML", () => StreamingConfig.ReadExisting(path));
            Require(existing.Error is null && existing.Mappings.Count == count + 1, "Existing fixture import failed");
            IEnumerable<(string Path, FileAttributes Attributes)> Entries()
            {
                for (var i = 1; i <= count; i++) yield return (Path.Combine(folder, $"face_{i}.png"), FileAttributes.Normal);
            }
            var batchSizes = new List<int>();
            var progress = new List<PackProgress>();
            var scan = Measure("scan_and_validate_six_batches", () => MappingEngine.ScanCore(folder, false, Presets.All[0],
                prepareRow: row => {
                    var previous = existing.Mappings[row.Source];
                    row.ResourceId = previous.ResourceId; row.Preset = previous.Preset; row.OriginalTarget = row.Target;
                    if (row.Source == "face_100001") row.ResourceId = "1";
                }, batchProgress: new ImmediateProgress<PackProgress>(progress.Add), batchCompleted: batch => batchSizes.Add(batch.Count),
                entriesProvider: _ => Entries()));
            Require(scan.Rows.Count == count && batchSizes.SequenceEqual(Enumerable.Repeat(MappingEngine.BatchSize, 6)), "Wrong scan batch boundaries");
            Require(progress.Select(p => p.Processed).SequenceEqual(Enumerable.Range(1, 6).Select(i => i * MappingEngine.BatchSize)), "Wrong scan progress");
            var first = scan.Rows.Single(r => r.Source == "face_1");
            var acrossBoundary = scan.Rows.Single(r => r.Source == "face_100001");
            Require(first.Problem == "Destino duplicado" && acrossBoundary.Problem == "Destino duplicado" && scan.Validation!.InvalidCount == 2,
                "Duplicate across batches was missed");
            acrossBoundary.ResourceId = "100001";
            scan.Validation!.Update(acrossBoundary);
            Require(first.IsValid && acrossBoundary.IsValid && scan.Validation.InvalidCount == 0 && scan.Validation.LastUpdatedRows == 2,
                "Incremental correction across batches failed");
            var records = scan.Rows.Select(MappingRecord.FromRow).ToArray();
            var regeneration = new List<object>();
            for (var iteration = 1; iteration <= 2; iteration++)
            {
                var before = ConfigStamp.Capture(path);
                var completed = new List<int>();
                var batchProgress = new ImmediateProgress<PackProgress>(p => {
                    if (p.Phase != "Escribiendo") return;
                    completed.Add(p.Processed);
                    if (p.Processed is 100000 or count) Require(ConfigStamp.Capture(path) == before, "Partial XML was published before completion");
                });
                var allocated = GC.GetTotalAllocatedBytes(false);
                var timer = Stopwatch.StartNew();
                var backup = StreamingConfig.Save(folder, records, true, before, progress: batchProgress);
                var seconds = timer.Elapsed.TotalSeconds;
                var allocatedMiB = (GC.GetTotalAllocatedBytes(false) - allocated) / 1048576.0;
                Require(backup is not null && ConfigStamp.Capture(backup) == before, "Backup does not match the exact previous file");
                Require(completed.SequenceEqual(Enumerable.Range(1, 6).Select(i => i * MappingEngine.BatchSize)), "Wrong write batch boundaries");
                Require(allocatedMiB < 512, "Save exceeded its allocation budget; a full tree/string may have been reintroduced");
                Measure("verify_regeneration_" + iteration, () => Verify(path, count));
                regeneration.Add(new { iteration, seconds, allocatedMiB, records = count + 1, batches = completed.Count, exactBackup = true });
            }
            var report = new { passed = true, syntheticOnly = true, imagesSimulated = count, batchSize = MappingEngine.BatchSize,
                crossBatchDuplicateDetected = true, repeatedExistingXmlRegeneration = true,
                xmlBytes = new FileInfo(path).Length, peakWorkingSetMiB = Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0,
                stages, regeneration };
            File.WriteAllText(Path.Combine(output, "performance-results.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(output, "performance-results.json"), JsonSerializer.Serialize(new {
                passed = false, syntheticOnly = true, error = ex.ToString(), stages
            }, new JsonSerializerOptions { WriteIndented = true }));
            return 1;
        }
    }

    private static bool Verify(string path, int images)
    {
        using (var stream = File.OpenRead(path))
        {
            var prefix = new byte[3]; stream.ReadExactly(prefix);
            if (prefix.SequenceEqual(new byte[] { 239, 187, 191 })) throw new Exception("Output unexpectedly has a UTF-8 BOM");
        }
        var sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var records = 0;
        var metadata = 0;
        using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Comment && reader.Value.StartsWith("preserve ")) metadata++;
                if (reader.NodeType == XmlNodeType.CDATA && reader.Value == "  preserve significant spaces  ") metadata++;
                if (reader.NodeType != XmlNodeType.Element) continue;
                if (reader.Depth == 0 && reader.GetAttribute("custom") == "preserved") metadata++;
                if (reader.Name == "boolean" && reader.GetAttribute("value") == "true") metadata++;
                if (reader.Name == "list" && reader.GetAttribute("id") == "maps" && reader.GetAttribute("custom") == "maps") metadata++;
                if (reader.Name != "record" || reader.Depth != 2) continue;
                var source = reader.GetAttribute("from")!;
                var target = reader.GetAttribute("to")!;
                if (!sources.Add(source) || !targets.Add(target)) throw new Exception("Duplicate in final XML");
                if (source == "unrelated")
                { if (target != "graphics/pictures/club/999/logo") throw new Exception("Unrelated mapping changed"); }
                else
                {
                    if (!source.StartsWith("face_", StringComparison.Ordinal) || !int.TryParse(source.AsSpan(5), out var id)
                        || id < 1 || id > images || target != $"graphics/pictures/person/{id}/portrait")
                        throw new Exception("Incorrect source/target pair in final XML");
                }
                records++;
            }
        }
        if (records != images + 1 || metadata != 7) throw new Exception($"Output verification failed: {records} records, {metadata} metadata markers");
        using var lines = new StreamReader(path);
        string? line;
        var mappingLines = 0;
        while ((line = lines.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line)) throw new Exception("Blank formatting lines accumulated");
            if (line.TrimStart().StartsWith("<record from=", StringComparison.Ordinal)) mappingLines++;
        }
        if (mappingLines != records) throw new Exception("Mappings no longer have one record per line");
        return true;
    }
}
