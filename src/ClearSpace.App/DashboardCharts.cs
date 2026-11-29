using ClearSpace.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;

namespace ClearSpace.App;

/// <summary>Low-overhead drawing primitives. Every point represents measured capacity or a real saved snapshot.</summary>
public sealed class CapacityDotChart : FrameworkElement {
    DriveSnapshot[] drives=Array.Empty<DriveSnapshot>();
    public const int Columns=45,Rows=5;
    public void SetDrives(DriveSnapshot[] value){
        drives=value;ToolTip="按磁盘容量分段，点阵高度表示实际已用比例";
        AutomationProperties.SetName(this,"磁盘容量点阵图");InvalidateVisual();
    }
    public static double[] Heights(DriveSnapshot[] values,int columns=Columns){
        var valid=values.Where(d=>d.Capacity>0).ToArray();double total=valid.Sum(d=>(double)d.Capacity);
        var result=new double[columns];if(total<=0)return result;
        for(int i=0;i<columns;i++){double position=(i+.5)/columns*total;double offset=0;foreach(var d in valid){offset+=d.Capacity;if(position<=offset){result[i]=Math.Clamp((double)(d.Capacity-d.Free)/d.Capacity,0,1);break;}}}
        return result;
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);if(ActualWidth<1||ActualHeight<1)return;
        var heights=Heights(drives);var ink=DesignTokens.Resource("HeroInk");var track=DesignTokens.Resource("HeroTrack");
        double spacing=Math.Min(5.4,(ActualWidth-4)/Columns),dy=Math.Min(5,(ActualHeight-3)/Rows);
        double left=(ActualWidth-(Columns-1)*spacing)/2, bottom=ActualHeight-3;
        for(int x=0;x<Columns;x++)for(int row=0;row<Rows;row++){
            var point=new Point(left+x*spacing,bottom-row*dy);dc.DrawEllipse(track,null,point,1.35,1.35);
            double power=Math.Clamp(heights[x]*Rows-row,0,1);if(power>.015){dc.PushOpacity(power);dc.DrawEllipse(ink,null,point,1.45,1.45);dc.Pop();}
        }
    }
}
public sealed class RiskTickChart : FrameworkElement {
    public static readonly DependencyProperty RatioProperty=DependencyProperty.Register(nameof(Ratio),typeof(double),typeof(RiskTickChart),new FrameworkPropertyMetadata(-1d,FrameworkPropertyMetadataOptions.AffectsRender));
    public double Ratio{get=>(double)GetValue(RatioProperty);set=>SetValue(RatioProperty,value);}
    public void SetRatio(double? ratio,bool motion){
        var next=ratio.HasValue?Math.Clamp(ratio.Value,0,1):-1d;var old=Ratio;BeginAnimation(RatioProperty,null);Ratio=next;
        if(motion&&MotionKit.Active&&old>=0&&next>=0&&Math.Abs(old-next)>.001)BeginAnimation(RatioProperty,MotionKit.Smooth(new DoubleAnimation(old,next,TimeSpan.FromMilliseconds(300)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop}));
        ToolTip=next<0?"未扫描，暂无占比":"已测建议删除容量 /（建议删除容量 + 人工确认容量） · "+next.ToString("P1",CultureInfo.CurrentCulture);
        AutomationProperties.SetName(this,(string)ToolTip);
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);var w=ActualWidth;var h=ActualHeight;if(w<8||h<8)return;
        var ink=DesignTokens.Resource("HeroInk");var track=DesignTokens.Resource("HeroTrack");var p=new Pen(track,1);p.Freeze();
        const int ticks=61;double left=3,r=w-3,y=h-2;
        for(int i=0;i<ticks;i++){double x=left+(r-left)*i/(ticks-1);double height=i%10==0?9:i%5==0?7:4.5;dc.DrawLine(p,new Point(x,y-height),new Point(x,y));}
        if(Ratio<0)return;
        double marker=left+(r-left)*Math.Clamp(Ratio,0,1);
        var strong=new Pen(ink,2);strong.Freeze();dc.DrawLine(strong,new Point(marker,y-21),new Point(marker,y));
        dc.DrawEllipse(ink,null,new Point(marker,y-21),1.6,1.6);
        var label=new FormattedText(Ratio.ToString("P0",CultureInfo.CurrentCulture),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface(DesignTokens.FontName),8.7,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(label,new Point(Math.Clamp(marker-label.Width/2,0,Math.Max(0,w-label.Width)),0));
    }
}
public sealed class MicroUsageChart : FrameworkElement {
    public double? Progress {get;private set;}
    string metric="已用";
    public void SetValues(double[] v,bool actual=true,string metric="已用"){
        this.metric=metric;Progress=actual&&v.Length>0?Math.Clamp(v[^1],0,1):null;
        ToolTip=Progress.HasValue?metric+"比例 "+Progress.Value.ToString("P1",CultureInfo.CurrentCulture):"暂无测量数据";
        AutomationProperties.SetName(this,(string)ToolTip);InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);double w=ActualWidth,h=ActualHeight;if(w<4||h<4)return;
        var ink=DesignTokens.Resource("ChartActive");var track=DesignTokens.Resource("ChartTrack");var muted=DesignTokens.Resource("Muted");
        var text=Progress.HasValue?metric+" "+Progress.Value.ToString("P0",CultureInfo.CurrentCulture):"待测量";
        var label=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface(DesignTokens.FontName),12,muted,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(label,new Point(0,0));
        const double barHeight=4.5;double y=h-barHeight-1;
        dc.DrawRoundedRectangle(track,null,new Rect(0,y,w,barHeight),barHeight/2,barHeight/2);
        if(Progress is double ratio&&ratio>0){double fill=Math.Max(1,w*ratio);dc.DrawRoundedRectangle(ink,null,new Rect(0,y,fill,barHeight),Math.Min(fill/2,barHeight/2),barHeight/2);}
    }
}
/// <summary>One measured usage position on a quiet track, rather than a progress bar.</summary>
public sealed class TaskUsageRail : FrameworkElement {
    double? ratio;
    public void SetRatio(double? value){ratio=value.HasValue?Math.Clamp(value.Value,0,1):null;ToolTip=ratio.HasValue?"已用容量 "+ratio.Value.ToString("P0"):"暂无容量数据";AutomationProperties.SetName(this,(string)ToolTip);InvalidateVisual();}
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);double w=ActualWidth,h=ActualHeight;if(w<8||h<10)return;
        var label=new FormattedText(ratio.HasValue?"磁盘已用 "+ratio.Value.ToString("P0"):"容量待测",CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface(DesignTokens.FontName),12,DesignTokens.Resource("Muted"),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(label,new Point(0,0));double y=h-5;
        dc.DrawRoundedRectangle(DesignTokens.Resource("ChartTrack"),null,new Rect(0,y,w,5),2.5,2.5);
        if(ratio is double v&&v>0)dc.DrawRoundedRectangle(DesignTokens.Resource("ChartActive"),null,new Rect(0,y,Math.Max(1,w*v),5),Math.Min(2.5,w*v/2),2.5);
    }
}
