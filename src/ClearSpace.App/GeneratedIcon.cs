using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClearSpace.App;

/// <summary>High-resolution image-generated glyphs. Alpha masks allow one artwork set to adapt to both themes.</summary>
public sealed class GeneratedIcon : Border {
    static readonly Dictionary<string,ImageBrush> masks=new();
    public string Kind {get;private set;}="";
    public GeneratedIcon(string kind,double size,Brush? ink=null){
        Width=Height=size;HorizontalAlignment=HorizontalAlignment.Center;VerticalAlignment=VerticalAlignment.Center;
        IsHitTestVisible=false;
        if(ink==null)SetResourceReference(BackgroundProperty,"Ink");else Background=ink;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        SetKind(kind);
    }
    public static BitmapImage Source(string kind){
        var bitmap=new BitmapImage();bitmap.BeginInit();
        bitmap.UriSource=new Uri($"pack://application:,,,/Qingyu;component/Assets/Glyphs/{kind}.png",UriKind.Absolute);
        bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.EndInit();bitmap.Freeze();return bitmap;
    }
    public void SetKind(string kind){
        if(Kind==kind)return;
        if(!masks.TryGetValue(kind,out var mask)){
            mask=new ImageBrush(Source(kind)){Stretch=Stretch.Uniform,AlignmentX=AlignmentX.Center,AlignmentY=AlignmentY.Center};
            RenderOptions.SetBitmapScalingMode(mask,BitmapScalingMode.HighQuality);mask.Freeze();masks.Add(kind,mask);
        }
        OpacityMask=mask;Kind=kind;
    }
}
