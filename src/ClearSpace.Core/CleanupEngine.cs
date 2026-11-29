using System.Runtime.InteropServices;
using System.Text.Json;
using System.IO;
using System.Threading;

namespace ClearSpace.Core;

// The only destructive operation is an explicit Windows Shell recycle request for an exact,
// revalidated file. Do not use recursive delete, elevation, forced unlock, or direct unlink.
public static class CleanupEngine {
    const uint RecycleFlags=0x00080000 | 0x20000000 | 0x00004000 | 0x00002000 | 0x00000400 | 0x00100000;
    static readonly Guid Clsid=new("3AD05575-8857-4850-9277-11B85BDB8E09");
    static readonly Guid ShellItemId=new("43826D1E-E718-42EE-BC55-A1E261C37BFE");
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=true)]
    static extern int SHCreateItemFromParsingName(string name,IntPtr bind,ref Guid iid,out IntPtr item);
    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation {
        [PreserveSig] int Advise(IntPtr sink,out uint cookie);
        [PreserveSig] int Unadvise(uint cookie);
        [PreserveSig] int SetOperationFlags(uint flags);
        [PreserveSig] int SetProgressMessage(IntPtr message);
        [PreserveSig] int SetProgressDialog(IntPtr dialog);
        [PreserveSig] int SetProperties(IntPtr properties);
        [PreserveSig] int SetOwnerWindow(IntPtr hwnd);
        [PreserveSig] int ApplyPropertiesToItem(IntPtr item);
        [PreserveSig] int ApplyPropertiesToItems(IntPtr items);
        [PreserveSig] int RenameItem(IntPtr item,IntPtr name,IntPtr sink);
        [PreserveSig] int RenameItems(IntPtr items,IntPtr name);
        [PreserveSig] int MoveItem(IntPtr item,IntPtr folder,IntPtr name,IntPtr sink);
        [PreserveSig] int MoveItems(IntPtr items,IntPtr folder);
        [PreserveSig] int CopyItem(IntPtr item,IntPtr folder,IntPtr name,IntPtr sink);
        [PreserveSig] int CopyItems(IntPtr items,IntPtr folder);
        [PreserveSig] int DeleteItem(IntPtr item,[MarshalAs(UnmanagedType.Interface)] IProgressSink sink);
        [PreserveSig] int DeleteItems(IntPtr items);
        [PreserveSig] int NewItem(IntPtr folder,uint attrs,IntPtr name,IntPtr template,IntPtr sink);
        [PreserveSig] int PerformOperations();
        [PreserveSig] int GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }
    [ComVisible(true),Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProgressSink {
        [PreserveSig] int StartOperations();
        [PreserveSig] int FinishOperations(int hr);
        [PreserveSig] int PreRenameItem(uint flags,IntPtr item,IntPtr name);
        [PreserveSig] int PostRenameItem(uint flags,IntPtr item,IntPtr name,int hr,IntPtr created);
        [PreserveSig] int PreMoveItem(uint flags,IntPtr item,IntPtr folder,IntPtr name);
        [PreserveSig] int PostMoveItem(uint flags,IntPtr item,IntPtr folder,IntPtr name,int hr,IntPtr created);
        [PreserveSig] int PreCopyItem(uint flags,IntPtr item,IntPtr folder,IntPtr name);
        [PreserveSig] int PostCopyItem(uint flags,IntPtr item,IntPtr folder,IntPtr name,int hr,IntPtr created);
        [PreserveSig] int PreDeleteItem(uint flags,IntPtr item);
        [PreserveSig] int PostDeleteItem(uint flags,IntPtr item,int hr,IntPtr created);
        [PreserveSig] int PreNewItem(uint flags,IntPtr folder,IntPtr name);
        [PreserveSig] int PostNewItem(uint flags,IntPtr folder,IntPtr name,IntPtr template,uint attrs,int hr,IntPtr created);
        [PreserveSig] int UpdateProgress(uint total,uint completed);
        [PreserveSig] int ResetTimer();
        [PreserveSig] int PauseTimer();
        [PreserveSig] int ResumeTimer();
    }
    [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
    public sealed class ProgressSink(Candidate candidate,string[] installRoots):IProgressSink {
        public bool Recycled {get;private set;}
        public bool Reported {get;private set;}
        public int Result {get;private set;}
        public string? Reason {get;private set;}
        public int StartOperations()=>0;
        public int FinishOperations(int hr)=>0;
        public int PreRenameItem(uint f,IntPtr i,IntPtr n)=>0;
        public int PostRenameItem(uint f,IntPtr i,IntPtr n,int h,IntPtr c)=>0;
        public int PreMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n)=>0;
        public int PostMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n,int h,IntPtr c)=>0;
        public int PreCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n)=>0;
        public int PostCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n,int h,IntPtr c)=>0;
        public int PreDeleteItem(uint f,IntPtr i) {
            Reason=DiskEngine.Revalidate(candidate,installRoots);
            return Reason is null?0:unchecked((int)0x80004004);
        }
        public int PostDeleteItem(uint f,IntPtr i,int h,IntPtr c){Reported=true;Result=h;Recycled=h>=0&&c!=IntPtr.Zero;return 0;}
        public int PreNewItem(uint f,IntPtr d,IntPtr n)=>0;
        public int PostNewItem(uint f,IntPtr d,IntPtr n,IntPtr t,uint a,int h,IntPtr c)=>0;
        public int UpdateProgress(uint t,uint d)=>0;
        public int ResetTimer()=>0;
        public int PauseTimer()=>0;
        public int ResumeTimer()=>0;
    }
    static CleanupEntry Recycle(Candidate item,string[] installed) {
        var invalid=DiskEngine.Revalidate(item,installed);
        if(invalid!=null)return new(item.Path,"跳过",invalid);
        IFileOperation? operation=null;IntPtr shellItem=IntPtr.Zero;
        try {
            var iid=ShellItemId;
            Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(item.Path,IntPtr.Zero,ref iid,out shellItem));
            operation=(IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(Clsid,true)!)!;
            Marshal.ThrowExceptionForHR(operation.SetOperationFlags(RecycleFlags));
            var sink=new ProgressSink(item,installed);
            Marshal.ThrowExceptionForHR(operation.DeleteItem(shellItem,sink));
            var hr=operation.PerformOperations();
            var abortHr=operation.GetAnyOperationsAborted(out bool aborted);
            GC.KeepAlive(sink);
            if(sink.Recycled && !File.Exists(item.Path))return new(item.Path,"已移入回收站","Windows Shell 回调确认");
            if(sink.Reason!=null)return new(item.Path,"跳过",sink.Reason);
            if(!File.Exists(item.Path))return new(item.Path,"状态待核实","源路径已不存在，但未取得回收站确认；已停止后续操作");
            return new(item.Path,aborted?"已取消":"失败",$"Windows Shell：0x{hr:X8} / 0x{sink.Result:X8} / 0x{abortHr:X8}；源文件仍在");
        } catch(Exception e) {
            return new(item.Path,File.Exists(item.Path)?"失败":"状态待核实",e.Message);
        } finally {
            if(shellItem!=IntPtr.Zero)Marshal.Release(shellItem);
            if(operation!=null)Marshal.FinalReleaseComObject(operation);
        }
    }
    public static Task<CleanupRecord> RunAsync(IEnumerable<Candidate> selected,CancellationToken token,IProgress<(int Done,int Total)>? progress=null) {
        var candidates=selected.DistinctBy(x=>x.Path,StringComparer.OrdinalIgnoreCase).ToArray();
        var tcs=new TaskCompletionSource<CleanupRecord>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker=new Thread(()=>{
            try {
                var before=DiskEngine.Drives().ToDictionary(d=>d.Name,d=>d.Free,StringComparer.OrdinalIgnoreCase);
                var installed=DiskEngine.InstallRoots();
                var entries=new List<CleanupEntry>();
                foreach(var item in candidates) {
                    if(token.IsCancellationRequested)break;
                    var entry=Recycle(item,installed);entries.Add(entry);progress?.Report((entries.Count,candidates.Length));
                    if(entry.Status is "状态待核实" or "已取消")break;
                }
                foreach(var item in candidates.Skip(entries.Count))entries.Add(new(item.Path,"未处理","操作取消或前项状态待核实"));
                var after=DiskEngine.Drives().ToDictionary(d=>d.Name,d=>d.Free,StringComparer.OrdinalIgnoreCase);
                var touched=candidates.Select(c=>c.Volume).Distinct(StringComparer.OrdinalIgnoreCase);
                var actual=touched.Where(v=>before.ContainsKey(v)&&after.ContainsKey(v)).Sum(v=>after[v]-before[v]);
                tcs.SetResult(new(DateTime.Now,candidates.Where(c=>c.CanRecycle).Sum(c=>c.Allocated??0),actual,entries.ToArray()));
            }catch(Exception e){tcs.SetException(e);}
        }){IsBackground=true,Name="ClearSpace.Recycle"};
        worker.SetApartmentState(ApartmentState.STA);worker.Start();return tcs.Task;
    }
}

public sealed record CategoryMetric(string Category,long Bytes,int Count,string Risk);
public sealed record DashboardSnapshot(DateTime Time,bool Incomplete,long Files,long Skipped,long? LowBytes,long? ReviewBytes,DriveSnapshot[] Drives,CategoryMetric[] Groups) {
    public static DashboardSnapshot Capture(ScanResult? scan,DriveSnapshot[] drives,DateTime? now=null) {
        var groups=scan?.Candidates.GroupBy(c=>c.Rule.Category).Select(g=>new CategoryMetric(g.Key,
            g.Where(c=>c.Id is {Links:1}).Sum(c=>c.Allocated??0),g.Count(),
            g.Any(c=>c.Rule.Risk==Risk.Protected)?"含保护项":g.Any(c=>c.Rule.Risk==Risk.Review)?"人工确认":g.All(c=>c.Rule.Risk==Risk.Low)?"建议删除":"用途未知")).OrderByDescending(g=>g.Bytes).Take(12).ToArray()??Array.Empty<CategoryMetric>();
        return new(now??scan?.Time??DateTime.Now,scan?.Incomplete??false,scan?.Files??0,scan?.Skipped??0,
          scan?.Candidates.Where(c=>c.CanRecycle&&c.Rule.Risk==Risk.Low).Sum(c=>c.Allocated??0),
          scan?.Candidates.Where(c=>c.CanRecycle&&c.Rule.Risk==Risk.Review).Sum(c=>c.Allocated??0),drives.ToArray(),groups);
    }
}
public sealed record UserSettings(bool Dark=false,bool Motion=true,bool Glass=true);
public static class LocalData {
    static string Base=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ClearSpace");
    static string FilePath(string name)=>Path.Combine(Base,name);
    static T Read<T>(string name,T fallback) where T:class {
        try{var p=FilePath(name);return File.Exists(p)?JsonSerializer.Deserialize<T>(File.ReadAllText(p))??fallback:fallback;}catch{return fallback;}
    }
    static void Write<T>(string name,T value) {
        Directory.CreateDirectory(Base);
        var target=FilePath(name);var tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(value,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(tmp,target,true);
    }
    public static UserSettings Settings()=>Read("settings.json",new UserSettings());
    public static void SaveSettings(UserSettings settings)=>Write("settings.json",settings);
    public static DashboardSnapshot[] Snapshots()=>Read("snapshots.json",Array.Empty<DashboardSnapshot>());
    public static void AddSnapshot(DashboardSnapshot item)=>Write("snapshots.json",Snapshots().Where(s=>s.Time!=item.Time).Prepend(item).OrderByDescending(s=>s.Time).Take(30).ToArray());
    public static CleanupRecord[] History()=>Read("history.json",Array.Empty<CleanupRecord>());
    public static void AddHistory(CleanupRecord record)=>Write("history.json",History().Prepend(record).Take(100).ToArray());
}
