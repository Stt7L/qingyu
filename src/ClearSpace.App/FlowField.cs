using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ClearSpace.App;

/// <summary>Quiet color-block drift on the existing mesh-gradient material. Native
/// brush clocks change only the fill; card outlines, data and typography stay fixed.</summary>
public sealed class FlowField : Border {
    readonly (RadialGradientBrush Brush,Point Center,Point Origin)[] fields;
    Window? host;
    public bool IsAnimating {get;private set;}
    public FlowField(Brush source,CornerRadius radius){
        CornerRadius=radius;IsHitTestVisible=false;Tag="FlowField";
        var fill=source.Clone();Background=fill;
        fields=fill is DrawingBrush b&&b.Drawing is DrawingGroup group?
            group.Children.OfType<GeometryDrawing>().Select(x=>x.Brush).OfType<RadialGradientBrush>()
                .Select(x=>(x,x.Center,x.GradientOrigin)).ToArray()
            :Array.Empty<(RadialGradientBrush,Point,Point)>();
        Loaded+=(_,_)=>{host=Window.GetWindow(this);if(host!=null)host.StateChanged+=HostChanged;Refresh();};
        Unloaded+=(_,_)=>{if(host!=null)host.StateChanged-=HostChanged;host=null;Stop();};
        IsVisibleChanged+=(_,_)=>Refresh();
    }
    void HostChanged(object? sender,EventArgs e)=>Refresh();
    public static Point Offset(int index,double time){
        double angle=(time+index*.24)*2*Math.PI;
        // Subtle closed loop; the larger diffuse blocks remain at their intended anchor.
        return new Point(Math.Sin(angle)*(.065+index*.006),Math.Sin(angle*2)*.042);
    }
    public void Refresh(){
        bool should=fields.Length>0&&IsLoaded&&IsVisible&&host?.WindowState!=WindowState.Minimized&&MotionKit.Active;
        if(!should){Stop();return;}if(IsAnimating)return;IsAnimating=true;
        for(int i=0;i<fields.Length;i++){
            var f=fields[i];int index=i;double duration=10.0+i*1.7;
            PointAnimationUsingKeyFrames Loop(Point origin){
                var a=new PointAnimationUsingKeyFrames{Duration=TimeSpan.FromSeconds(duration),RepeatBehavior=RepeatBehavior.Forever};
                // Native WPF animation on the mutable gradient; requested 30Hz is ample
                // for this slow material drift and leaves input/transition frames free.
                Timeline.SetDesiredFrameRate(a,30);
                var start=Offset(index,0);
                for(int step=0;step<=8;step++){
                    var shift=Offset(index,step/8d);
                    var value=new Point(origin.X+shift.X-start.X,origin.Y+shift.Y-start.Y);
                    a.KeyFrames.Add(new EasingPointKeyFrame(value,KeyTime.FromTimeSpan(TimeSpan.FromSeconds(duration*step/8d)),new SineEase{EasingMode=EasingMode.EaseInOut}));
                }
                return a;
            }
            f.Brush.BeginAnimation(RadialGradientBrush.CenterProperty,Loop(f.Center));
            f.Brush.BeginAnimation(RadialGradientBrush.GradientOriginProperty,Loop(f.Origin));
        }
    }
    void Stop(){
        if(!IsAnimating)return;IsAnimating=false;
        foreach(var f in fields){
            f.Brush.BeginAnimation(RadialGradientBrush.CenterProperty,null);f.Brush.Center=f.Center;
            f.Brush.BeginAnimation(RadialGradientBrush.GradientOriginProperty,null);f.Brush.GradientOrigin=f.Origin;
        }
    }
}
