using System.Windows;
using System.Windows.Media;
namespace ClearSpace.App;

/// <summary>Four independent rounded glass blocks. A retained visual renders at the compositor's cadence.</summary>
public sealed class BreathingHalo : FrameworkElement {
    readonly DrawingVisual drawing=new();
    readonly VisualCollection visuals;
    readonly double corner;
    static readonly Pen edge=FrozenPen("#CBFFF9F6",.9);
    static readonly Brush face=DesignTokens.Linear("#D9FFF6EE","#65FFE6E8");
    static readonly Brush glow=Glow();
    Window? host;
    RectangleGeometry? clip;
    TimeSpan? frameOrigin,lastFrame;
    public const int BlockCount=4;
    public bool IsAnimating {get;private set;}
    public long RenderedFrames {get;private set;}
    public BreathingHalo(double radius=30){
        corner=radius;visuals=new VisualCollection(this){drawing};
        IsHitTestVisible=false;HorizontalAlignment=HorizontalAlignment.Stretch;VerticalAlignment=VerticalAlignment.Stretch;
        Loaded+=(_,_)=>{host=Window.GetWindow(this);if(host!=null)host.StateChanged+=HostStateChanged;Refresh();};
        Unloaded+=(_,_)=>{if(host!=null)host.StateChanged-=HostStateChanged;host=null;Stop();};
        IsVisibleChanged+=(_,_)=>Refresh();
        SizeChanged+=(_,_)=>{clip=new RectangleGeometry(new Rect(RenderSize),Math.Max(0,corner-1),Math.Max(0,corner-1));clip.Freeze();Draw(frameOrigin.HasValue&&lastFrame.HasValue?(lastFrame.Value-frameOrigin.Value).TotalSeconds:0,IsAnimating);};
    }
    static Pen FrozenPen(string hex,double width){var p=new Pen(DesignTokens.BrushOf(hex),width);p.Freeze();return p;}
    static Brush Glow(){
        var b=new RadialGradientBrush(DesignTokens.ColorOf("#4DFFF4D8"),DesignTokens.ColorOf("#00FFF4D8"));b.Freeze();return b;
    }
    public static double Breath(int index,double seconds)=>.5+.5*Math.Sin(2*Math.PI*(seconds/2.6-index*.18)-Math.PI/2);
    public static Rect BlockBounds(int index,double seconds,bool animate,Size size){
        double breath=animate?Breath(index,seconds):.52;
        double pitch=Math.Min(35,Math.Min(size.Width,size.Height)*.185);
        double side=pitch*(.70+.18*breath);double cx=size.Width*.5+(index%2==0?-.5:.5)*pitch;
        double cy=size.Height*.47+(index<2?-.5:.5)*pitch;return new Rect(cx-side/2,cy-side/2,side,side);
    }
    protected override int VisualChildrenCount=>visuals?.Count??0;
    protected override Visual GetVisualChild(int index)=>visuals[index];
    void HostStateChanged(object? sender,EventArgs e)=>Refresh();
    public void Refresh(){
        bool should=IsLoaded&&IsVisible&&host?.WindowState!=WindowState.Minimized&&MotionKit.Active;
        if(should==IsAnimating){if(!should)Draw(0,false);return;}
        if(!should){Stop();return;}
        frameOrigin=lastFrame=null;IsAnimating=true;CompositionTarget.Rendering+=Frame;Draw(0,true);
    }
    void Stop(){if(IsAnimating)CompositionTarget.Rendering-=Frame;IsAnimating=false;frameOrigin=lastFrame=null;Draw(0,false);}
    void Frame(object? sender,EventArgs e){
        if(e is not RenderingEventArgs r||lastFrame==r.RenderingTime)return;
        if(!MotionKit.Active){Stop();return;}
        frameOrigin??=r.RenderingTime;lastFrame=r.RenderingTime;
        Draw((r.RenderingTime-frameOrigin.Value).TotalSeconds,true);RenderedFrames++;
    }
    void Draw(double seconds,bool animate){
        using var dc=drawing.RenderOpen();
        double w=ActualWidth,h=ActualHeight;if(w<2||h<2||clip==null)return;
        dc.PushClip(clip);
        for(int i=0;i<BlockCount;i++){
            double b=animate?Breath(i,seconds):.52;var rect=BlockBounds(i,seconds,animate,RenderSize);
            var aura=rect;aura.Inflate(13+b*9,13+b*9);
            dc.PushOpacity(.30+.26*b);dc.DrawRoundedRectangle(glow,null,aura,15,15);dc.Pop();
            dc.PushOpacity(.39+.53*b);dc.DrawRoundedRectangle(face,edge,rect,7,7);dc.Pop();
        }
        dc.Pop();
    }
}
