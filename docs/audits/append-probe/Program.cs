using BeamKeep.Windows;
var root = Path.Combine(AppContext.BaseDirectory, "fixture-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var location = SafeVault.Authorize("test", root, "");
var key = new string('a', 64);
var path = Path.Combine(root, $"source-v1-{key}.md");
for (int round = 0; round < 20; round++) {
 var before = File.Exists(path) ? ManagedNoteFormat.Inspect(File.ReadAllBytes(path), key).ToHashSet() : new HashSet<Guid>();
 using var gate = new ManualResetEventSlim(false);
 var jobs = Enumerable.Range(0, 20).Select(_ => Task.Run(() => { var id=Guid.NewGuid(); gate.Wait(); return (id, result:SafeVault.Append(location,key,id,new byte[]{65,66,67})); })).ToArray();
 gate.Set(); var results=await Task.WhenAll(jobs);
 foreach(var r in results) { if(r.result.Status=="confirmed") before.Add(r.id); else if(r.result is not {Status:"rejected",ErrorCode:"DESTINATION_BUSY"}) throw new Exception(r.result.ToString()); }
 if(!before.SetEquals(ManagedNoteFormat.Inspect(File.ReadAllBytes(path),key))) throw new Exception("lost receipt");
}
var committed=ManagedNoteFormat.Inspect(File.ReadAllBytes(path),key);
var snapshot=File.ReadAllBytes(path);
if(SafeVault.Append(location,key,committed.First(),new byte[]{1}).Status!="unknown" || !snapshot.SequenceEqual(File.ReadAllBytes(path))) throw new Exception("replay changed file");
File.AppendAllText(path,"unrelated edit"); snapshot=File.ReadAllBytes(path);
if(SafeVault.Append(location,key,Guid.NewGuid(),new byte[]{1}).Status!="rejected" || !snapshot.SequenceEqual(File.ReadAllBytes(path))) throw new Exception("edited file changed");
foreach(var bad in new[]{"../escape",new string('a',63)+"/",new string('A',64)}) if(SafeVault.Append(location,bad,Guid.NewGuid(),new byte[]{1}).Status!="rejected") throw new Exception("unsafe key");
Console.WriteLine($"PASS: 400 concurrent attempts across 20 rounds; {committed.Count} retained receipts; replay, unrelated edit and invalid source keys preserved. Fixture: {root}");
namespace BeamKeep.Windows { public sealed record DestinationLocation(string DestinationId,string RootPath,string Folder,string RootIdentity,string FolderIdentity); public sealed class BeamKeepException(string code):Exception(code){ public string Code {get;}=code;} }
