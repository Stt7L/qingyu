using System.Windows;
using System.Windows.Media;

namespace ClearSpace.App;

/// <summary>Three staggered glass scanner lanes. No continuous work while offscreen or reduced motion.</summary>
public sealed class ScanPulse : FrameworkElement {
    readonly DrawingVisual drawing=new();
    readonly VisualCollection visuals;
    readonly Brush face,glow,light;
    readonly Pen rim;
    Window? host;
    TimeSpan? origin,lastFrame;
    public const int LaneCount=3;
    public bool IsAnimating{get;private set;}
    public long RenderedFrames{get;private set;}
    public ScanPulse(bool dark){
        visuals=new VisualCollection(this){drawing};
        face=DesignTokens.Linear(dark?"#CAA7D9B7":"#E8E3EEDA",dark?"#6691BE9D":"#BA83AD90");
        light=DesignTokens.BrushOf(dark?"#D7C6F3C9":"#BD477D58");
        var g=new RadialGradientBrush(DesignTokens.ColorOf(dark?"#6093CBA6":"#7793CBA6"),Colors.Transparent);g.Freeze();glow=g;
        rim=new Pen(DesignTokens.BrushOf(dark?"#ABC5E3C9":"#EFFFFFFF"),.9);rim.Freeze();
        MaxWidth=114;Height=75;HorizontalAlignment=HorizontalAlignment.Stretch;VerticalAlignment=VerticalAlignment.Center;IsHitTestVisible=false;
        Loaded+=(_,_)=>{host=Window.GetWindow(this);if(host!=null)host.StateChanged+=HostChanged;Refresh();};
        Unloaded+=(_,_)=>{if(host!=null)host.StateChanged-=HostChanged;host=null;Stop();};
        IsVisibleChanged+=(_,_)=>Refresh();SizeChanged+=(_,_)=>Draw(lastFrame.HasValue&&origin.HasValue?(lastFrame.Value-origin.Value).TotalSeconds:0,IsAnimating);
    }
    protected override int VisualChildrenCount=>visuals?.Count??0;
    protected override Visual GetVisualChild(int index)=>visuals[index];
    public static double Breath(int lane,double seconds)=>.5+.5*Math.Sin(2*Math.PI*(seconds/2.8-lane*.19)-Math.PI/2);
    public static Rect LaneBounds(int lane,double seconds,bool motion,Size size){
        var b=motion?Breath(lane,seconds):.58;
        double width=Math.Min(size.Width*.77,84)*( .80+.20*b),height=Math.Min(16,size.Height*.22);
        return new Rect((size.Width-width)/2, size.Height*.5+(lane-1)*20-height/2,width,height);
    }
    void HostChanged(object? sender,EventArgs e)=>Refresh();
    public void Refresh(){
        bool should=IsLoaded&&IsVisible&&host?.WindowState!=WindowState.Minimized&&MotionKit.Active;
        if(should==IsAnimating){if(!should)Draw(0,false);return;}
        if(!should){Stop();return;}origin=lastFrame=null;IsAnimating=true;CompositionTarget.Rendering+=Frame;Draw(0,true);
    }
    void Stop(){if(IsAnimating)CompositionTarget.Rendering-=Frame;origin=lastFrame=null;IsAnimating=false;Draw(0,false);}
    void Frame(object? sender,EventArgs e){
        if(e is not RenderingEventArgs r||lastFrame==r.RenderingTime)return;
        if(!MotionKit.Active){Stop();return;}origin??=r.RenderingTime;lastFrame=r.RenderingTime;Draw((r.RenderingTime-origin.Value).TotalSeconds,true);RenderedFrames++;
    }
    void Draw(double seconds,bool animate){
        using var dc=drawing.RenderOpen();if(ActualWidth<2||ActualHeight<2)return;
        for(int i=0;i<LaneCount;i++){
            double b=animate?Breath(i,seconds):.58;var rect=LaneBounds(i,seconds,animate,RenderSize);var aura=rect;aura.Inflate(9+b*6,9+b*3);
            dc.PushOpacity(.27+.35*b);dc.DrawRoundedRectangle(glow,null,aura,13,13);dc.Pop();
            dc.PushOpacity(.61+.39*b);dc.DrawRoundedRectangle(face,rim,rect,8,8);dc.Pop();
            var core=new Rect(rect.X+7,rect.Y+rect.Height/2-1.3,Math.Max(6,(rect.Width-14)*(.27+.67*b)),2.6);
            dc.PushOpacity(.34+.45*b);dc.DrawRoundedRectangle(light,null,core,1.3,1.3);dc.Pop();
        }
    }
}
