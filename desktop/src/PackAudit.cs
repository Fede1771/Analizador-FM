using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace FmGraphicsStudio;

// Read-only audit of a real pack. Reports and preview XML go only to the
// explicitly supplied output directory, never to the graphics folder.
public static class PackAudit
{
    public static int ValidatePng(byte[] bytes)
    {
        if (bytes.Length < 20 || !bytes.AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}))
            throw new InvalidDataException("Firma PNG incorrecta.");
        var offset = 8;
        while (offset <= bytes.Length - 12)
        {
            var length = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset, 4));
            var end = (long)offset + length + 12;
            if (end > bytes.Length) throw new InvalidDataException("Bloque PNG truncado.");
            if (bytes.AsSpan(offset + 4, 4).SequenceEqual("IEND"u8))
            {
                if (length != 0 || !bytes.AsSpan(offset + 8, 4).SequenceEqual(new byte[] {174,66,96,130}))
                    throw new InvalidDataException("Bloque IEND incorrecto.");
                return bytes.Length - (int)end;
            }
            offset = (int)end;
        }
        throw new InvalidDataException("PNG incompleto: falta IEND.");
    }

    public static int Run(string folder, string output)
    {
        folder = Path.GetFullPath(folder);
        output = Path.GetFullPath(output);
        if (output.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
            output.StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Guardá el informe fuera de la carpeta de gráficos.");
        Directory.CreateDirectory(output);
        var timer = Stopwatch.StartNew();
        var scan = MappingEngine.Scan(folder, false, Presets.ByKey("face"));
        var files = new List<object>();
        var errors = new List<object>();
        var imageWarnings = new List<object>();
        var invalid = scan.Rows.Where(r => !r.IsValid).Select(r => new { r.RelativePath, r.Problem }).ToList();
        foreach (var row in scan.Rows)
        {
            try
            {
                var bytes = File.ReadAllBytes(row.FullPath);
                if (Path.GetExtension(row.FullPath).Equals(".png", StringComparison.OrdinalIgnoreCase))
                {
                    var trailing = ValidatePng(bytes);
                    if (trailing > 0) imageWarnings.Add(new {file = row.RelativePath, trailingBytes = trailing, warning = "Datos adicionales después de IEND; se comprueba la decodificación de la imagen."});
                }
                using var stream = new MemoryStream(bytes, writable: false);
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                var frame = decoder.Frames[0];
                var stride = checked((frame.PixelWidth * frame.Format.BitsPerPixel + 7) / 8);
                var pixels = new byte[checked(stride * frame.PixelHeight)];
                frame.CopyPixels(pixels, stride, 0); // Force complete pixel decoding.
                files.Add(new { file = row.RelativePath, id = row.ResourceId, target = row.Target,
                    bytes = bytes.Length, width = frame.PixelWidth, height = frame.PixelHeight,
                    sha256 = Convert.ToHexString(SHA256.HashData(bytes)) });
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            { errors.Add(new { file = row.RelativePath, error = ex.Message }); }
            if ((files.Count + errors.Count) % 250 == 0)
                File.WriteAllText(Path.Combine(output, "progress.json"), JsonSerializer.Serialize(new {processed = files.Count + errors.Count, total = scan.Rows.Count, elapsedSeconds = timer.Elapsed.TotalSeconds}));
        }
        if (invalid.Count == 0 && errors.Count == 0 && scan.Rows.Count > 0)
            File.WriteAllText(Path.Combine(output, "config-preview.xml"), MappingEngine.XmlText(MappingEngine.Build(scan.Rows)), new System.Text.UTF8Encoding(false));
        File.WriteAllText(Path.Combine(output, "pack-audit.json"), JsonSerializer.Serialize(new {
            checkedAt = DateTimeOffset.Now, folder, readOnly = true, scanned = scan.Rows.Count,
            decoded = files.Count, elapsedSeconds = timer.Elapsed.TotalSeconds,
            warnings = scan.Warnings, imageWarnings, invalid, errors, files,
            gameRenderingVerified = false
        }, new JsonSerializerOptions { WriteIndented = true }));
        return errors.Count == 0 && invalid.Count == 0 && scan.Rows.Count > 0 ? 0 : 1;
    }
}
