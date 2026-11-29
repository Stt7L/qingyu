using ClearSpace.Core;
var fixture=Path.Combine(Environment.GetEnvironmentVariable("CLEARSPACE_TEST_ROOT") ?? Path.GetTempPath(),"ClearSpace-fixture-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(fixture);
int tests=0;
void Check(bool pass,string title){if(!pass)throw new Exception("FAIL "+title);Console.WriteLine("PASS "+title);tests++;}
try {
    var archive=Path.Combine(fixture,"game.zip");File.WriteAllBytes(archive,new byte[16384]);
    var vdi=Path.Combine(fixture,"virtual.vdi");File.WriteAllBytes(vdi,new byte[4096]);
    var unknown=Path.Combine(fixture,"notes.txt");File.WriteAllText(unknown,"fixture");
    var none=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    Check(DiskEngine.Within(archive,fixture),"exact root");
    Check(!DiskEngine.Within(fixture+"-other\\game.zip",fixture),"sibling boundary");
    Check(DiskEngine.Classify(archive,DateTime.UtcNow,16384,none).Risk==Risk.Review,"archive not low risk");
    Check(DiskEngine.Classify(vdi,DateTime.UtcNow,4096,none).Risk==Risk.Protected,"virtual disk protected");
    Check(DiskEngine.Classify(unknown,DateTime.UtcNow,7,none).Risk==Risk.Unknown,"unknown not deletable");
    var scan=DiskEngine.Scan(new[]{fixture},true,CancellationToken.None);
    Check(scan.Files==3,"fixture scanned");
    var disks=new[]{new DriveSnapshot("X:","Fixture",1024,512)};
    var empty=DashboardSnapshot.Capture(null,disks);
    Check(empty.LowBytes is null&&empty.ReviewBytes is null,"no scan is not a zero estimate");
    var snapshot=DashboardSnapshot.Capture(scan,disks);
    Check(snapshot.Files==3&&snapshot.ReviewBytes.HasValue&&snapshot.Drives[0].Free==512,"snapshot stores measured data");
    Check(snapshot.Groups.All(g=>!g.Category.Contains(fixture)),"snapshot contains categories not file paths");
    Check(scan.Candidates.Any(c=>c.Path==archive&&c.Allocated.HasValue),"allocation query");
    Check(scan.Candidates.Any(c=>c.Path==vdi&&!c.CanRecycle),"virtual disk cannot select");
    var c=scan.Candidates.Single(c=>c.Path==archive);
    File.AppendAllText(archive,"changed");
    Check(DiskEngine.Revalidate(c)!=null,"mutation invalidates plan");
    using var cancel=new CancellationTokenSource();cancel.Cancel();
    Check(DiskEngine.Scan(new[]{fixture},true,cancel.Token).Incomplete,"cancellation");
    // File identities and hard links are tested on the isolated fixture only.
    var shared=Path.Combine(fixture,"shared.rar");
    File.WriteAllBytes(shared,new byte[8192]);
    var other=Path.Combine(fixture,"shared-copy.rar");
    Check(Native.CreateHardLink(other,shared,IntPtr.Zero),"create fixture hard link");
    var linked=DiskEngine.Scan(new[]{fixture},true,CancellationToken.None);
    var links=linked.Candidates.Where(x=>x.Path==shared||x.Path==other).ToArray();
    Check(links.Length==2&&links.All(x=>x.Id is {Links:>1}&&!x.CanRecycle),"shared links protected");
    // Shell recycling is opt-in from the test runner, not performed against user data.
    if(Environment.GetEnvironmentVariable("CLEARSPACE_RECYCLE_TEST")=="1"){
       var target=Path.Combine(fixture,"recycle-fixture.zip");File.WriteAllBytes(target,new byte[4096]);
       var recorded=DiskEngine.Scan(new[]{fixture},true,CancellationToken.None).Candidates.Single(x=>x.Path==target);
       var result=await CleanupEngine.RunAsync(new[]{recorded},CancellationToken.None);
       Check(result.Entries.Length==1&&result.Entries[0].Status=="已移入回收站"&&!File.Exists(target),"Windows Shell recycle callback verified");
    }
    Console.WriteLine($"PASS {tests} checks");
}finally{Directory.Delete(fixture,true);}

static class Native { [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)] public static extern bool CreateHardLink(string newPath,string existing,IntPtr reserved); }
