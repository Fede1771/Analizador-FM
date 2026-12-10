using System.Diagnostics;
namespace FMSuperScout;
internal static class Program {
 static int Main(string[] args) {
  if(args.Length!=1 || args[0]!="scan" || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FMHUB_SCAN_DIR"))) return 64;
  Host.Kind="FMHub scanner"; Host.Version="1.7.0"; Host.Info=Console.WriteLine; Host.Warn=Console.WriteLine; Host.Error=Console.Error.WriteLine;
  try {
   using var fm=Find(); if(fm==null) { Dumper.WriteError("Abrí Football Manager y cargá una partida antes de capturar."); return 2; }
   using var game=GameProcess.Open(fm);
   try { if(!Dumper.TryDump(game))return 3; } finally { Dumper.ReleaseScan(); }
   return 0;
  } catch(Exception e) { Dumper.WriteError("No se pudo leer el juego: "+e.Message); return 1; }
 }
 static Process Find() {
  var candidates=new List<Process>();
  foreach(var p in Process.GetProcessesByName("fm")) {
   try { if(Directory.Exists(Path.Combine(Path.GetDirectoryName(p.MainModule.FileName)!,"fm_Data"))) {candidates.Add(p);continue;} } catch {p.Dispose();throw;} p.Dispose();
  }
  if(candidates.Count>1) {foreach(var p in candidates)p.Dispose();throw new InvalidOperationException("Hay más de un Football Manager abierto. Dejá solo el que querés leer.");}
  return candidates.SingleOrDefault();
 }
}