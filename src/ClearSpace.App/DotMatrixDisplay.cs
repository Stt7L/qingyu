using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
namespace ClearSpace.App;

/// <summary>Fixed digit slots, local glyph transitions and a bounded pointer-driven magnetic field.</summary>
public sealed class DotMatrixDisplay : FrameworkElement {
    static readonly Dictionary<char,string[]> Glyphs=new(){
        ['0']=new[]{"01110","10001","10001","10001","10001","10001","01110"},
        ['1']=new[]{"00100","01100","00100","00100","00100","00100","01110"},
        ['2']=new[]{"01110","10001","00001","00010","00100","01000","11111"},
        ['3']=new[]{"11110","00001","00001","01110","00001","00001","11110"},
        ['4']=new[]{"00010","00110","01010","10010","11111","00010","00010"},
        ['5']=new[]{"11111","10000","10000","11110","00001","00001","11110"},
        ['6']=new[]{"01110","10000","10000","11110","10001","10001","01110"},
        ['7']=new[]{"11111","00001","00010","00100","01000","01000","01000"},
        ['8']=new[]{"01110","10001","10001","01110","10001","10001","01110"},
        ['9']=new[]{"01110","10001","10001","01111","00001","00001","01110"},
        ['%']=new[]{"11001","11010","00010","00100","01000","01011","10011"},
        ['.']=new[]{"00000","00000","00000","00000","00000","00000","00100"},
        ['-']=new[]{"00000","00000","00000","01110","00000","00000","00000"}
    };
    readonly double[] starts,targets;readonly int slots;readonly double scale;Brush ink=Brushes.Black;
    Point fieldCenter,targetCenter;double fieldStrength,targetStrength;bool listening;TimeSpan? previousFrame;
    public double FieldStrength=>fieldStrength;
    public long FieldFrames {get;private set;}
    public bool FieldAnimating=>listening;
    public static Vector MagneticOffset(Point dot,Point field,double strength,double scale){
        var delta=field-dot;double radius=29*scale,d=delta.Length;
        if(d<.01||d>=radius||strength<=0)return new Vector();
        double u=d/radius;double falloff=Math.Sin(Math.PI*u)*Math.Pow(1-u,.55);
        return delta/d*(2.35*scale*falloff*Math.Clamp(strength,0,1));
    }
    public void SetFieldTarget(Point? location){
        if(location.HasValue&&MotionKit.Active&&IsLoaded&&IsVisible){
            targetCenter=location.Value;targetStrength=1;
            if(!listening){fieldCenter=targetCenter;previousFrame=null;listening=true;CompositionTarget.Rendering+=FieldFrame;}
        }else targetStrength=0;
        if(!MotionKit.Active||!IsVisible||!IsLoaded)StopField();
    }
    void StopField(){
        if(listening)CompositionTarget.Rendering-=FieldFrame;
        listening=false;previousFrame=null;targetStrength=fieldStrength=0;InvalidateVisual();
    }
    void FieldFrame(object? sender,EventArgs e){
        if(e is not RenderingEventArgs r||previousFrame==r.RenderingTime)return;
        if(!MotionKit.Active||!IsVisible||!IsLoaded||Window.GetWindow(this)?.WindowState==WindowState.Minimized){StopField();return;}
        double dt=previousFrame.HasValue?Math.Clamp((r.RenderingTime-previousFrame.Value).TotalSeconds,.001,.05):1.0/120;
        previousFrame=r.RenderingTime;double follow=1-Math.Exp(-20*dt),relax=1-Math.Exp(-12*dt);
        fieldCenter+= (targetCenter-fieldCenter)*follow;fieldStrength+=(targetStrength-fieldStrength)*relax;
        if(targetStrength==0&&fieldStrength<.008){StopField();return;}
        FieldFrames++;InvalidateVisual();
    }
    public static readonly DependencyProperty TransitionProperty=DependencyProperty.Register(nameof(Transition),typeof(double),typeof(DotMatrixDisplay),new FrameworkPropertyMetadata(1d,FrameworkPropertyMetadataOptions.AffectsRender));
    public double Transition {get=>(double)GetValue(TransitionProperty);set=>SetValue(TransitionProperty,value);}
    public DotMatrixDisplay(int slots=6,double height=42){this.slots=slots;scale=height/42;Width=(slots*31-4)*scale;Height=height;starts=new double[slots*35];targets=new double[starts.Length];
        MouseEnter+=(_,e)=>SetFieldTarget(e.GetPosition(this));MouseMove+=(_,e)=>SetFieldTarget(e.GetPosition(this));
        MouseLeave+=(_,_)=>SetFieldTarget(null);Unloaded+=(_,_)=>StopField();IsVisibleChanged+=(_,_)=>{if(!IsVisible)StopField();};
    }
    public int DotCount=>targets.Length;
    public string CurrentText {get;private set;}="";
    public int LastChangedDots {get;private set;}
    public static bool[] Mask(char c)=>Glyphs.TryGetValue(c,out var rows)?rows.SelectMany(x=>x.Select(v=>v=='1')).ToArray():new bool[35];
    public void SetValue(string text,Brush ink,bool motion){
        CurrentText=text;AutomationProperties.SetName(this,text);ToolTip=text;LastChangedDots=0;this.ink=ink;
        var padded=text.Length>slots?text[..slots]:text.PadRight(slots);double fraction=Transition;
        var next=new double[targets.Length];var current=new double[targets.Length];
        for(int s=0;s<slots;s++){
            var mask=Mask(padded[s]);for(int i=0;i<35;i++){
                int j=s*35+i;next[j]=padded[s]==' '?0:mask[i]?1:0;
                current[j]=starts[j]+(targets[j]-starts[j])*fraction;
                if(Math.Abs(next[j]-targets[j])>.001)LastChangedDots++;
            }
        }
        if(LastChangedDots==0){InvalidateVisual();return;}
        Array.Copy(current,starts,current.Length);Array.Copy(next,targets,next.Length);
        BeginAnimation(TransitionProperty,null);Transition=1;
        if(motion&&MotionKit.Active)BeginAnimation(TransitionProperty,MotionKit.Smooth(new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(DesignTokens.MotionDot)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop}));
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);double fraction=Transition;
        // A transparent surface makes the gaps between the individual dots interactive.
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        for(int s=0;s<slots;s++)for(int y=0;y<7;y++)for(int x=0;x<5;x++){
            int i=s*35+y*5+x;double opacity=starts[i]+(targets[i]-starts[i])*fraction;if(opacity<.01)continue;
            var point=new Point((s*31+x*5.6+1.8)*scale,(y*6+2.8)*scale);
            double change=targets[i]-starts[i];
            if(Math.Abs(change)>.001&&fraction<1){
                var direction=new Vector(2-x,3-y);if(direction.Length>.01)direction.Normalize();
                point+=direction*(Math.Sign(change)*1.25*scale*Math.Sin(Math.PI*fraction));
            }
            var displacement=MagneticOffset(point,fieldCenter,fieldStrength,scale);point+=displacement;
            double radius=(1.95+.15*Math.Min(1,displacement.Length/scale))*scale;
            // Keep the glyph within its reserved cell even under interaction.
            point.Y=Math.Clamp(point.Y,radius,Math.Max(radius,RenderSize.Height-radius));
            dc.PushOpacity(Math.Clamp(opacity,0,1));dc.DrawEllipse(ink,null,point,radius,radius);dc.Pop();
        }
    }
}
