using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;
namespace ClearSpace.App;

/// <summary>Quiet ruler markings are visual guides; only labeled circles are real saved snapshots.</summary>
public sealed class TimelineStrip : Grid {
    readonly string[] labels;readonly Border callout;readonly TextBlock calloutText;
    readonly GeneratedIcon[] pins;readonly TextBlock[] dates;readonly bool motion;readonly Ruler[] rulers;
    public int SelectedIndex {get;private set;}=-1;
    public event Action<int>? SelectionChanged;
    // Each ruler occupies precisely the same grid column as its marker, date, and callout.
    // Even subdivisions put the center on the tick lattice. The middle tick is replaced by the real pin.
    sealed class Ruler(int segments,bool first) : FrameworkElement {
        protected override void OnRender(DrawingContext dc){
            base.OnRender(dc);double w=ActualWidth,h=ActualHeight;if(w<2||h<2)return;
            var color=DesignTokens.Resource("ChartActive").CloneCurrentValue();color.Opacity=.33;var p=new Pen(color,.85);p.Freeze();
            for(int i=first?1:0;i<segments;i++){
                if(i==segments/2)continue;
                double x=w*i/segments;double y=i%(segments/2)==0?5:9;
                dc.DrawLine(p,new Point(x,y),new Point(x,20));
            }
        }
    }
    public double TickCenter(int index)=>rulers[index].TranslatePoint(new Point(rulers[index].ActualWidth/2,0),this).X;
    public TimelineStrip(string[] labels,bool motion){
        this.labels=labels;this.motion=motion;
        pins=new GeneratedIcon[labels.Length];dates=new TextBlock[labels.Length];rulers=new Ruler[labels.Length];
        RowDefinitions.Add(new RowDefinition{Height=new GridLength(24)});
        RowDefinitions.Add(new RowDefinition{Height=new GridLength(40)});
        for(int i=0;i<labels.Length;i++)ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        int subdivisions=2*Math.Max(2,(int)Math.Round(24.0/Math.Max(1,labels.Length)));
        for(int i=0;i<labels.Length;i++){
            var ruler=new Ruler(subdivisions,i==0){IsHitTestVisible=false};rulers[i]=ruler;
            Grid.SetRow(ruler,1);Grid.SetColumn(ruler,i);Children.Add(ruler);
        }
        for(int i=0;i<labels.Length;i++){
            int idx=i;
            var pin=new GeneratedIcon("pin",21,DesignTokens.Resource("ChartActive")){Width=9,Height=21,VerticalAlignment=VerticalAlignment.Top,Opacity=.75};
            var label=new TextBlock{Text=labels[i],FontSize=12,Foreground=DesignTokens.Resource("Muted"),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,1,0,0),TextWrapping=TextWrapping.NoWrap};
            pins[i]=pin;dates[i]=label;var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Top};var dotSlot=new Grid{Height=21};dotSlot.Children.Add(pin);stack.Children.Add(dotSlot);stack.Children.Add(label);
            var b=new Button{Content=stack,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Width=92,Padding=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,ToolTip=labels[i],Style=(Style)Application.Current.Resources["NavButtonStyle"]};
            MotionKit.SetInteractive(b,false);AutomationProperties.SetName(b,"查看快照 "+labels[i]);b.Click+=(_,_)=>Select(idx);
            Grid.SetRow(b,1);Grid.SetColumn(b,i);Children.Add(b);
        }
        calloutText=new TextBlock{Text="",FontSize=12,FontWeight=FontWeights.Medium,Foreground=DesignTokens.Resource("Ink"),TextWrapping=TextWrapping.NoWrap};
        callout=new Border{Child=calloutText,Padding=new Thickness(10,3,10,3),CornerRadius=new CornerRadius(12),Background=DesignTokens.Resource("ButtonSurface"),BorderBrush=DesignTokens.Resource("Outline"),BorderThickness=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,RenderTransform=new TranslateTransform(),IsHitTestVisible=false};
        Children.Add(callout);
    }
    public void Select(int index){
        if(index<0||index>=labels.Length||index==SelectedIndex)return;
        int old=SelectedIndex;SelectedIndex=index;
        for(int i=0;i<pins.Length;i++){
            var pin=pins[i];pin.Background=DesignTokens.Resource(i==index?"Accent":"ChartActive");
            var opacity=i==index?1.0:.72;var prior=pin.Opacity;
            pin.BeginAnimation(OpacityProperty,null);pin.Opacity=opacity;
            if(motion&&MotionKit.Active&&old>=0&&Math.Abs(prior-opacity)>.01)pin.BeginAnimation(OpacityProperty,MotionKit.Smooth(new DoubleAnimation(prior,opacity,TimeSpan.FromMilliseconds(180)){FillBehavior=FillBehavior.Stop}));
            dates[i].Foreground=DesignTokens.Resource(i==index?"Ink":"Muted");dates[i].FontWeight=i==index?FontWeights.Medium:FontWeights.Normal;
        }
        calloutText.Text=index==labels.Length-1?"当前容量": "扫描快照";
        Grid.SetColumn(callout,index);
        var tx=(TranslateTransform)callout.RenderTransform;tx.BeginAnimation(TranslateTransform.XProperty,null);tx.X=0;
        if(motion&&MotionKit.Active&&old>=0&&ActualWidth>0)tx.BeginAnimation(TranslateTransform.XProperty,MotionKit.Smooth(new DoubleAnimation(TickCenter(old)-TickCenter(index),0,TimeSpan.FromMilliseconds(DesignTokens.MotionTimeline)){EasingFunction=new MotionKit.DampedSpringEase(),FillBehavior=FillBehavior.Stop}));
        SelectionChanged?.Invoke(index);
    }
}
