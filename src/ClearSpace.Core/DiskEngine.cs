using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics;

namespace ClearSpace.Core;

public enum Risk { Low, Review, Unknown, Protected }
public sealed record Rule(string Category, Risk Risk, string Evidence, string Impact);
public sealed record Identity(uint Volume, ulong Index, uint Links, long Allocation);
public sealed record Candidate(string Path, long Logical, long? Allocated, DateTime ModifiedUtc, Rule Rule, Identity? Id) {
    public string Name => System.IO.Path.GetFileName(Path);
    public string LogicalText => FormatSize(Logical);
    public string AllocatedText => Allocated.HasValue ? FormatSize(Allocated.Value) : "未测量";
    public string ModifiedText => ModifiedUtc.ToLocalTime().ToString("yyyy-MM-dd");
    private static string FormatSize(long bytes) { double n=bytes; string[] units={"B","KiB","MiB","GiB","TiB"}; int i=0; while(n>=1024&&i<4){n/=1024;i++;}return $"{n:0.##} {units[i]}"; }
    public string RiskLabel => Rule.Risk switch { Risk.Low => "建议删除", Risk.Review => "人工确认", Risk.Protected => "保护", _ => "未知" };
    public string Volume => System.IO.Path.GetPathRoot(Path) ?? "";
    public bool CanRecycle => (Rule.Risk is Risk.Low or Risk.Review) && Id is { Links: 1 } && Allocated.HasValue;
}
public sealed record DriveSnapshot(string Name, string Label, long Capacity, long Free);
public sealed record ScanProgress(long Files, long Skipped, string Path);
public sealed record FolderSize(string Path, long Logical, long Allocated, long Unmeasured);
public sealed record ScanResult(DateTime Time, bool Incomplete, long Files, long Skipped,
    long Logical, long Allocated, long Unmeasured, Candidate[] Candidates, FolderSize[] Folders);
public sealed record InstalledApp(string Name, string Version, string InstallLocation, string Publisher);
public sealed record CleanupEntry(string Path, string Status, string Detail);
public sealed record CleanupRecord(DateTime Time, long Planned, long Actual, CleanupEntry[] Entries);

public static class DiskEngine {
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string Windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    static readonly string ProgramFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
    static readonly string ProgramFiles86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
    static readonly (string Root, string Category, string[] Processes)[] Caches = {
        (System.IO.Path.Combine(Local, "NVIDIA", "DXCache"), "NVIDIA 着色器缓存", new[]{"nvcontainer"}),
        (System.IO.Path.Combine(Local, "NVIDIA", "GLCache"), "NVIDIA 着色器缓存", new[]{"nvcontainer"}),
        (System.IO.Path.Combine(Local, "CrashDumps"), "应用崩溃转储", Array.Empty<string>()),
        (System.IO.Path.Combine(Local, "Electron", "Cache"), "开发缓存", Array.Empty<string>()),
        (System.IO.Path.Combine(Local, "D3DSCache"), "DirectX 着色器缓存", Array.Empty<string>()),
        (System.IO.Path.Combine(Local, "npm-cache", "_cacache"), "开发缓存", new[]{"node","npm"}),
        (System.IO.Path.Combine(Local, "pip", "Cache"), "开发缓存", new[]{"python","pythonw","pip"}),
        (System.IO.Path.Combine(Local, "uv", "cache"), "开发缓存", new[]{"uv","python","pythonw"}),
        (System.IO.Path.Combine(Local, "Google", "Chrome", "User Data", "Default", "Cache"), "浏览器缓存", new[]{"chrome"}),
        (System.IO.Path.Combine(Local, "Microsoft", "Edge", "User Data", "Default", "Cache"), "浏览器缓存", new[]{"msedge"})
    };
    public static bool Within(string path, string root) {
        if (string.IsNullOrWhiteSpace(root)) return false;
        var p=System.IO.Path.GetFullPath(path).TrimEnd('\\','/');
        var r=System.IO.Path.GetFullPath(root).TrimEnd('\\','/');
        return p.Equals(r,StringComparison.OrdinalIgnoreCase) || p.StartsWith(r+"\\",StringComparison.OrdinalIgnoreCase);
    }
    public static bool IsProtected(string path) {
        if (Within(path,Windows) || Within(path,ProgramFiles) || Within(path,ProgramFiles86) || Within(path, AppContext.BaseDirectory) || Within(path, System.IO.Path.Combine(Local,"ClearSpace"))) return true;
        var root=System.IO.Path.GetPathRoot(path)??"";
        foreach(var segment in new[]{"$Recycle.Bin","System Volume Information","Recovery","WindowsApps","Windows","Program Files","Program Files (x86)","ProgramData"})
            if(root.Length>0 && Within(path,System.IO.Path.Combine(root,segment))) return true;
        return new[]{".vhd",".vhdx",".vdi",".vmdk",".avhdx",".qcow2",".sys",".dll",".exe",".lnk",".reg",".msi",".ps1",".bat",".cmd"}.Contains(System.IO.Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)
          && !new[]{".msi"}.Contains(System.IO.Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    }
    public static bool SafeChain(string file) {
        try {
            var current=System.IO.Path.GetFullPath(file);
            while(!string.IsNullOrEmpty(current)) {
                var attrs=File.GetAttributes(current);
                if ((attrs & (FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.Encrypted|(FileAttributes)0x00400000|(FileAttributes)0x00040000))!=0) return false;
                var parent=System.IO.Path.GetDirectoryName(current);
                if (parent==null || parent==current) break;
                current=parent;
            }
            return true;
        } catch { return false; }
    }
    public static Rule Classify(string path, DateTime modified, long bytes, ISet<string> running) {
        var ext=System.IO.Path.GetExtension(path).ToLowerInvariant();
        if (new[]{".vhd",".vhdx",".vdi",".vmdk",".avhdx",".qcow2"}.Contains(ext))
            return new("虚拟磁盘",Risk.Protected,"虚拟机数据盘；仅报告真实分配","删除可能导致整个客体系统及数据丢失");
        if(IsProtected(path)) return new("系统与程序",Risk.Protected,"系统目录或可执行／共享组件","交给系统或官方卸载器处理");
        foreach(var cache in Caches) if(Within(path,cache.Root)) {
            bool old=modified < DateTime.UtcNow.AddDays(-7);
            bool active=cache.Processes.Any(running.Contains);
            return new(cache.Category,active?Risk.Protected:old?Risk.Low:Risk.Review,
                active?"检测到相关进程运行":old?"精确缓存路径，修改早于 7 天":"精确缓存路径，近期修改",
                "可能需要重新下载或生成；请先关闭相关程序");
        }
        if(Within(path,System.IO.Path.Combine(Local,"Temp")) && modified < DateTime.UtcNow.AddDays(-14))
            return new("过期临时文件",Risk.Review,"位于用户临时目录且修改已超过 14 天","临时文件仍可能被应用使用");
        if(new[]{".rar",".zip",".7z",".iso",".msi",".gz",".xz",".tar"}.Contains(ext) || System.Text.RegularExpressions.Regex.IsMatch(path,@"\.(r\d\d|\d{3})$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            return new("安装包与归档",Risk.Review,"按扩展名识别；尚未证明对应软件已安装","可能是唯一的安装源或备份");
        if(new[]{".part",".crdownload",".aria2",".download"}.Contains(ext))
            return new("下载残留候选",Risk.Review,"未完成下载文件扩展名","可能属于仍在进行的下载；核实后再删除");
        if(new[]{".safetensors",".gguf",".ckpt",".onnx",".pt",".pth"}.Contains(ext))
            return new("AI 模型",Risk.Review,"常见模型扩展名；未证明模型闲置","可能需要重新下载或影响推理项目");
        if(new[]{".mp4",".mov",".mkv",".avi",".webm"}.Contains(ext))
            return new("视频与录像",Risk.Review,"个人媒体文件；仅供人工审查","删除会失去原始素材");
        if(new[]{".log",".dmp"}.Contains(ext)) return new("日志与转储",Risk.Review,"日志或转储扩展名","可能是诊断故障所需资料");
        return new("用途未知",Risk.Unknown,"暂无可靠用途证据","仅可查看，不进入清理");
    }
    public static DriveSnapshot[] Drives() => DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed && d.IsReady)
        .Select(d=>new DriveSnapshot(d.Name,d.VolumeLabel,d.TotalSize,d.AvailableFreeSpace)).ToArray();
    public static HashSet<string> Processes() {
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var p in Process.GetProcesses()) { using(p) { try { names.Add(p.ProcessName); } catch {} } }
        return names;
    }
    public static string[] QuickRoots(string[] roots) {
        var candidates=Caches.Select(c=>c.Root).Concat(new[]{System.IO.Path.Combine(Local,"Temp"),System.IO.Path.Combine(Profile,"Downloads")});
        return candidates.Where(p=>Directory.Exists(p)&&roots.Any(r=>Within(p,r))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }
    public static ScanResult Scan(string[] roots,bool deep,CancellationToken token,IProgress<ScanProgress>? progress=null) {
        var paths=deep?roots:QuickRoots(roots);
        paths=paths.Select(System.IO.Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).Where(p=>!paths.Any(q=>!System.IO.Path.GetFullPath(q).Equals(p,StringComparison.OrdinalIgnoreCase)&&Within(p,q))).ToArray();
        var installedRoots=InstallRoots();
        var processes=Processes(); var seen=new HashSet<(uint,ulong)>();
        var tops=Enum.GetValues<Risk>().ToDictionary(r=>r,_=>new PriorityQueue<Candidate,long>()); var folders=new Dictionary<string,(long Logical,long Allocated,long Unmeasured)>(StringComparer.OrdinalIgnoreCase);
        long files=0,skipped=0,logical=0,allocated=0,unmeasured=0;
        bool incomplete=false; var timer=Stopwatch.StartNew();
        foreach(var root in paths.Distinct(StringComparer.OrdinalIgnoreCase)) {
            if(token.IsCancellationRequested){incomplete=true;break;}
            if(!Directory.Exists(root)||!SafeChain(root)){skipped++;continue;}
            var pending=new Stack<string>(); pending.Push(root);
            while(pending.Count>0) {
                if(token.IsCancellationRequested){incomplete=true;break;}
                var directory=pending.Pop();
                if(IsProtected(directory)){skipped++;continue;}
                try{if((File.GetAttributes(directory)&(FileAttributes.ReparsePoint|FileAttributes.Offline|(FileAttributes)0x00400000|(FileAttributes)0x00040000))!=0){skipped++;continue;}}catch{skipped++;continue;}
                try {
                    foreach(var entry in Directory.EnumerateFileSystemEntries(directory)) {
                        if(token.IsCancellationRequested){incomplete=true;break;}
                        try {
                            var attributes=File.GetAttributes(entry);
                            if((attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.Encrypted|(FileAttributes)0x00400000|(FileAttributes)0x00040000))!=0){skipped++;continue;}
                            if((attributes&FileAttributes.Directory)!=0){pending.Push(entry);continue;}
                            var info=new FileInfo(entry); long size=info.Length; files++;
                            var identity=GetIdentity(entry);
                            long physical=0;
                            if(identity is null)unmeasured+=size;
                            else if(seen.Add((identity.Volume,identity.Index)))physical=identity.Allocation;
                            logical+=size;allocated+=physical;
                            var relative=System.IO.Path.GetRelativePath(root,entry);
                            var key=System.IO.Path.Combine(root,relative.Split(System.IO.Path.DirectorySeparatorChar)[0]);
                            var current=folders.GetValueOrDefault(key);
                            folders[key]=(current.Logical+size,current.Allocated+physical,current.Unmeasured+(identity==null?size:0));
                            var rule=Classify(entry,info.LastWriteTimeUtc,size,processes);
                            if(rule.Risk is Risk.Low or Risk.Review && installedRoots.Any(r=>Within(entry,r)))rule=new("已登记软件的安装目录",Risk.Protected,"安装位置存在 Windows 登记证据","应通过软件本身或官方卸载入口处理");
                            if(identity is {Links:>1})rule=new("共享硬链接",Risk.Protected,"存在多个硬链接；不能以单个路径估算释放量","保留以避免破坏共享组件");
                            if(rule.Risk!=Risk.Unknown||size>=64L*1024*1024) {
                                var item=new Candidate(entry,size,identity?.Allocation,info.LastWriteTimeUtc,rule,identity);
                                long rank=identity?.Allocation??size;
                                var top=tops[rule.Risk]; top.Enqueue(item,rank); if(top.Count>1000)top.Dequeue();
                            }
                            if(timer.ElapsedMilliseconds>=150) { progress?.Report(new(files,skipped,directory));timer.Restart(); }
                        } catch(IOException){skipped++;} catch(UnauthorizedAccessException){skipped++;}
                    }
                } catch(IOException){skipped++;} catch(UnauthorizedAccessException){skipped++;}
            }
            if(incomplete)break;
        }
        return new(DateTime.Now,incomplete,files,skipped,logical,allocated,unmeasured,
          tops.Values.SelectMany(q=>q.UnorderedItems).Select(x=>x.Element).OrderByDescending(x=>x.Allocated??x.Logical).ToArray(),
          folders.OrderByDescending(x=>x.Value.Allocated).Take(100).Select(x=>new FolderSize(x.Key,x.Value.Logical,x.Value.Allocated,x.Value.Unmeasured)).ToArray());
    }
    [StructLayout(LayoutKind.Sequential)] struct StandardInfo { public long AllocationSize,EndOfFile; public uint NumberOfLinks; public byte DeletePending,Directory; }
    [StructLayout(LayoutKind.Sequential)] struct HandleInfo { public uint Attributes,CreationLow,CreationHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,VolumeSerial,SizeHigh,SizeLow,Links,IndexHigh,IndexLow; }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetFileInformationByHandleEx(SafeFileHandle h,int kind,out StandardInfo result,uint size);
    [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetFileInformationByHandle(SafeFileHandle h,out HandleInfo result);
    public static Identity? GetIdentity(string path) {
        if(!OperatingSystem.IsWindows())return null;
        try {
            using var h=CreateFile(path,0x80,7,IntPtr.Zero,3,0x00200000,IntPtr.Zero);
            if(h.IsInvalid)return null;
            if(!GetFileInformationByHandle(h,out var basic)||!GetFileInformationByHandleEx(h,1,out var standard,(uint)Marshal.SizeOf<StandardInfo>())||standard.Directory!=0||standard.DeletePending!=0||(basic.Attributes&0x400)!=0)return null;
            return new(basic.VolumeSerial,((ulong)basic.IndexHigh<<32)|basic.IndexLow,basic.Links,standard.AllocationSize);
        } catch { return null; }
    }
    public static InstalledApp[] Installed() {
        var result=new List<InstalledApp>();
        foreach(var hive in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser})
        foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}) {
            try {
                using var root=RegistryKey.OpenBaseKey(hive,view);
                using var uninstall=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if(uninstall==null)continue;
                foreach(var name in uninstall.GetSubKeyNames()) {
                    using var key=uninstall.OpenSubKey(name); 
                    string? title=key?.GetValue("DisplayName") as string;
                    if(string.IsNullOrWhiteSpace(title))continue;
                    result.Add(new(title,key?.GetValue("DisplayVersion") as string??"",key?.GetValue("InstallLocation") as string??"",key?.GetValue("Publisher") as string??""));
                }
            } catch {}
        }
        return result.Distinct().OrderBy(a=>a.Name).ToArray();
    }
    public static string[] InstallRoots()=>Installed().Select(a=>a.InstallLocation.Trim().Trim('"')).Where(p=>!string.IsNullOrWhiteSpace(p)&&System.IO.Path.IsPathFullyQualified(p)).Select(p=>{try{return System.IO.Path.GetFullPath(p);}catch{return "";}}).Where(p=>p.Length>3&&Directory.Exists(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    public static string? Revalidate(Candidate c, string[]? installRoots=null, ISet<string>? processes=null) {
        if(!c.CanRecycle||!SafeChain(c.Path)||IsProtected(c.Path))return "保护、身份未知或路径发生变化";
        try {
            if((File.GetAttributes(c.Path)&(FileAttributes.System|FileAttributes.ReadOnly))!=0)return "系统或只读属性";
            var f=new FileInfo(c.Path);
            if(!f.Exists||f.Length!=c.Logical||f.LastWriteTimeUtc!=c.ModifiedUtc||GetIdentity(c.Path)!=c.Id)return "文件身份、长度或修改时间已变化";
            if((installRoots??InstallRoots()).Any(root=>Within(c.Path,root)))return "位于已登记的软件安装目录";
            using(var lockCheck=File.OpenHandle(c.Path,FileMode.Open,FileAccess.Read,FileShare.Read)){}
            var current=Classify(c.Path,f.LastWriteTimeUtc,f.Length,processes??Processes());
            if(current.Risk!=c.Rule.Risk||current.Risk is Risk.Unknown or Risk.Protected)return "当前风险与扫描结果不同";
            if(new DriveInfo(c.Volume).DriveType!=DriveType.Fixed)return "仅支持本地固定磁盘";
            return null;
        } catch(Exception e){return e.Message;}
    }
}
