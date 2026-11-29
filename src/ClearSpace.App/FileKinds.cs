using ClearSpace.Core;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClearSpace.App;

/// <summary>Descriptive type facets, deliberately independent of the engine's cleanup eligibility.</summary>
public static class FileKinds {
    static readonly (string Label,string Representative,string Extensions)[] groups={
        ("视频与录像",".mp4","mp4 mov mkv avi webm m4v wmv flv ts m2ts mpg mpeg rm rmvb 3gp vob asf"),
        ("音频与音乐",".mp3","mp3 wav flac aac m4a ogg opus wma ape aiff alac mid midi ac3 dts"),
        ("图片与照片",".jpg","jpg jpeg png webp gif bmp tiff tif heic heif avif raw dng cr2 cr3 nef arw ico svg"),
        ("安装包",".msi","msi msp msix msixbundle appx appxbundle apk xapk deb rpm dmg pkg"),
        ("压缩包",".zip","zip rar 7z tar gz bz2 xz tgz zst cab lz lzma tbz tbz2 txz 001 002"),
        ("应用程序",".exe","exe com scr"),
        ("系统组件",".dll","dll sys ocx drv cpl mui cat inf"),
        ("PDF 文档",".pdf","pdf"),
        ("办公文档",".docx","doc docx docm odt rtf wps pages"),
        ("电子表格",".xlsx","xls xlsx xlsm xlsb csv ods et numbers"),
        ("演示文稿",".pptx","ppt pptx pptm odp dps key"),
        ("文本与笔记",".txt","txt md markdown org rst nfo"),
        ("电子书",".epub","epub mobi azw azw3 fb2"),
        ("字幕与歌词",".srt","srt ass ssa vtt lrc sub"),
        ("设计工程",".psd","psd psb ai eps ind indesign indd idml afl afdesign afphoto sketch fig"),
        ("视频与剪辑工程",".prproj","prproj aep aepx drp dra fcpxml veg edius kdenlive"),
        ("3D 模型与工程",".blend","blend fbx obj stl glb gltf max ma mb c4d usd usdz ply dae step stp dwg dxf"),
        ("AI 模型",".onnx","safetensors gguf ckpt onnx pt pth tflite h5"),
        ("字体",".ttf","ttf otf ttc woff woff2 fon"),
        ("磁盘镜像",".iso","iso img nrg mdf cue binimage"),
        ("虚拟磁盘",".vhdx","vhd vhdx vdi vmdk avhdx qcow qcow2"),
        ("数据库",".sqlite","db sqlite sqlite3 mdb accdb sql dbf"),
        ("源代码",".cs","cs cpp c h hpp java kt swift py js jsx tsx vue rs go rb php html htm css scss less dart lua"),
        ("脚本",".ps1","ps1 bat cmd sh bash vbs vbe wsf"),
        ("配置与数据",".json","json xml yaml yml toml ini cfg conf reg properties plist"),
        ("日志",".log","log"),
        ("崩溃转储",".dmp","dmp mdmp hprof dump"),
        ("临时文件",".tmp","tmp temp swp swo"),
        ("缓存",".cache","cache cached crcache"),
        ("未完成下载",".part","part crdownload aria2 download partial"),
        ("备份与恢复",".bak","bak backup old bkp"),
        ("电子邮件",".eml","eml msg pst ost mbox"),
        ("快捷方式",".lnk","lnk url"),
        ("游戏与素材资源",".pak","pak uasset unitypackage asset bundle big vpk wad res"),
        ("二进制数据",".bin","bin dat data rawdata")
    };
    static readonly Dictionary<string,string> lookup=groups.SelectMany(g=>g.Extensions.Split(' ',StringSplitOptions.RemoveEmptyEntries).Select(e=>(Ext:"."+e,Label:g.Label))).GroupBy(x=>x.Ext,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.First().Label,StringComparer.OrdinalIgnoreCase);
    public static string Representative(string label)=>groups.FirstOrDefault(g=>g.Label==label).Representative??".file";
    public static string TypeOf(Candidate c){
        string ext=Path.GetExtension(c.Path).ToLowerInvariant(),name=c.Name.ToLowerInvariant();
        if(ext==".exe"&&(name.Contains("setup")||name.Contains("installer")||name.EndsWith("-install.exe")||name.EndsWith("_install.exe")||name.StartsWith("install-")))return "安装包";
        if(name.EndsWith(".tar.gz")||name.EndsWith(".tar.xz")||name.EndsWith(".tar.bz2")||System.Text.RegularExpressions.Regex.IsMatch(ext,@"^\.(r\d{2}|z\d{2}|\d{3})$"))return "压缩包";
        if(lookup.TryGetValue(ext,out var label))return label;
        if(c.Rule.Category.Contains("缓存"))return "缓存";
        if(c.Rule.Category.Contains("临时"))return "临时文件";
        if(c.Rule.Category.Contains("转储"))return "崩溃转储";
        if(c.Rule.Category.Contains("系统")||c.Rule.Category.Contains("组件"))return "系统组件";
        return ext.Length==0?"无扩展名文件":"其他文件";
    }
}

/// <summary>Use Windows' registered file association icon by extension, without opening the candidate path.</summary>
public static class FileTypeIcons {
    static readonly Dictionary<string,ImageSource> cache=new(StringComparer.OrdinalIgnoreCase);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct ShellInfo {
        public IntPtr Icon;public int Index;public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string TypeName;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string name,uint attributes,out ShellInfo info,uint size,uint flags);
    [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)] static extern bool DestroyIcon(IntPtr icon);
    public static ImageSource Get(string extension,string type){
        // Some Windows associations are just blank document icons. Use the existing branded
        // functional artwork for cache/temporary items so these common categories remain recognizable.
        if(type is "缓存" or "临时文件"){
            string brandKey="brand:"+type;if(cache.TryGetValue(brandKey,out var mark))return mark;
            return cache[brandKey]=GeneratedIcon.Source(type=="缓存"?"cache":"clock");
        }
        string key=extension.Length>1&&extension.Length<=24&&extension.Skip(1).All(char.IsLetterOrDigit)?extension:FileKinds.Representative(type);
        if(cache.Count>=512)cache.Clear();
        if(cache.TryGetValue(key,out var value))return value;
        // SHGFI_USEFILEATTRIBUTES | SHGFI_ICON; request a 32px association icon. No access to user's file.
        IntPtr handle=IntPtr.Zero;
        try {
            if(SHGetFileInfo("file"+key,0x80,out var info,(uint)Marshal.SizeOf<ShellInfo>(),0x10|0x100)!=IntPtr.Zero&&info.Icon!=IntPtr.Zero){
                handle=info.Icon;var image=Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());image.Freeze();return cache[key]=image;
            }
        }catch{}
        finally{if(handle!=IntPtr.Zero)DestroyIcon(handle);}
        var fallback=type=="视频与录像"?"video":type=="压缩包"||type=="安装包"?"archive":type=="缓存"?"cache":type=="AI 模型"?"model":"file";
        return cache[key]=GeneratedIcon.Source(fallback);
    }
}
