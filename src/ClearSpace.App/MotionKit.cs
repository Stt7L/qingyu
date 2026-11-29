using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace ClearSpace.App;

/// <summary>All motion is event driven and honors the application and system reduced-motion preference.</summary>
public static class MotionKit {
    public static bool Enabled { get; set; } = SystemParameters.ClientAreaAnimation;
    public static bool LiveResize {get;internal set;}
    public static bool Active => Enabled && !LiveResize && SystemParameters.ClientAreaAnimation;
    public const int TargetFrameRate=120;
    public static T Smooth<T>(T animation) where T:Timeline {Timeline.SetDesiredFrameRate(animation,TargetFrameRate);return animation;}
    public static readonly DependencyProperty InteractiveProperty=DependencyProperty.RegisterAttached("Interactive",typeof(bool),typeof(MotionKit),new PropertyMetadata(false,OnInteractive));
    public static void SetInteractive(DependencyObject o,bool value)=>o.SetValue(InteractiveProperty,value);
    public static bool GetInteractive(DependencyObject o)=>(bool)o.GetValue(InteractiveProperty);
    static void OnInteractive(DependencyObject d,DependencyPropertyChangedEventArgs e){
        // Hover/press feedback is painted by the control template; never resample text.
    }
    public sealed class DampedSpringEase : EasingFunctionBase {
        public DampedSpringEase(){EasingMode=EasingMode.EaseIn;}
        protected override Freezable CreateInstanceCore()=>new DampedSpringEase();
        protected override double EaseInCore(double t){
            static double Step(double x)=>1-Math.Exp(-8.8*x)*(Math.Cos(11.7*x)+8.8/11.7*Math.Sin(11.7*x));
            return t<=0?0:t>=1?1:Step(t)/Step(1);
        }
    }
    public static void TweenElement(FrameworkElement el,DependencyProperty property,double target,int ms,bool spring=false){
        double current=(double)el.GetValue(property);el.BeginAnimation(property,null);el.SetValue(property,target);
        if(!Active||Math.Abs(current-target)<.001)return;
        el.BeginAnimation(property,Smooth(new DoubleAnimation(current,target,TimeSpan.FromMilliseconds(ms)){EasingFunction=spring?new DampedSpringEase():new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop}));
    }
    public static void Tween(Animatable o,DependencyProperty property,double target,int milliseconds,int delay=0,bool spring=false){
        double current=(double)o.GetValue(property);o.BeginAnimation(property,null);o.SetValue(property,target);
        if(!Active||Math.Abs(current-target)<.001)return;
        IEasingFunction ease=spring?new DampedSpringEase():new CubicEase{EasingMode=EasingMode.EaseOut};
        o.BeginAnimation(property,Smooth(new DoubleAnimation(current,target,TimeSpan.FromMilliseconds(milliseconds)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=ease,FillBehavior=FillBehavior.Stop}));
    }
    public static void Fade(UIElement e,double target,int ms,int delay=0){
        double from=e.Opacity;e.BeginAnimation(UIElement.OpacityProperty,null);e.Opacity=target;
        if(Active&&Math.Abs(from-target)>.001)e.BeginAnimation(UIElement.OpacityProperty,Smooth(new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(ms)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop}));
    }
    public static readonly DependencyProperty ButtonRadiusProperty=DependencyProperty.RegisterAttached("ButtonRadius",typeof(CornerRadius),typeof(MotionKit),new PropertyMetadata(new CornerRadius(19)));
    public static void SetButtonRadius(DependencyObject element,CornerRadius value)=>element.SetValue(ButtonRadiusProperty,value);
    public static CornerRadius GetButtonRadius(DependencyObject element)=>(CornerRadius)element.GetValue(ButtonRadiusProperty);
    public static readonly DependencyProperty CardProperty=DependencyProperty.RegisterAttached("Card",typeof(bool),typeof(MotionKit),new PropertyMetadata(false));
    public static void SetCard(DependencyObject element,bool value)=>element.SetValue(CardProperty,value);
    public static bool GetCard(DependencyObject element)=>(bool)element.GetValue(CardProperty);
    // Keyframes hold the initial state throughout stagger delay; a delayed DoubleAnimation
    // with base value already set to 1 exposes a single full-opacity frame.
    static DoubleAnimationUsingKeyFrames Arrival(double from,double to,int delay,int duration,bool spring){
        var a=Smooth(new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(delay+duration),FillBehavior=FillBehavior.HoldEnd});
        a.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.Zero)));
        if(delay>0)a.KeyFrames.Add(new LinearDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay))));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(to,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay+duration)),spring?new DampedSpringEase():new CubicEase{EasingMode=EasingMode.EaseOut}));
        return a;
    }
    public static void Enter(UIElement e,int delay=0,double distance=12){
        e.BeginAnimation(UIElement.OpacityProperty,null);
        e.Opacity=Active?0:1;
        var t=new TranslateTransform(0,Active?distance:0);e.RenderTransform=t;
        if(!Active)return;
        var fade=Arrival(0,1,delay,150,false);
        var shift=Arrival(distance,0,delay,215,true);
        e.BeginAnimation(UIElement.OpacityProperty,fade);
        t.BeginAnimation(TranslateTransform.YProperty,shift);
    }
    /// <summary>Only bounded top-level sections are tracked, never virtualized data rows.</summary>
    public sealed class ScrollReveal : IDisposable {
        readonly ScrollViewer scroll;readonly Panel panel;
        readonly Dictionary<FrameworkElement,bool> states=new();
        bool queued, disposed, stagger, resizing;
        public ScrollReveal(ScrollViewer scroll,Panel panel){this.scroll=scroll;this.panel=panel;scroll.ScrollChanged+=Changed;panel.SizeChanged+=Resized;}
        public static bool Intersects(double top,double height,double viewport,double margin=32)=>height>0&&top+height>=-margin&&top<=viewport+margin;
        // Traverse layout containers only; never descend into a card's data grid/table or nested cards.
        static IEnumerable<FrameworkElement> Children(FrameworkElement e)=>e is Panel p?p.Children.OfType<FrameworkElement>():e is Border b&&b.Child is FrameworkElement child?new[]{child}:Array.Empty<FrameworkElement>();
        static bool HasCard(FrameworkElement e)=>GetCard(e)||Children(e).Any(HasCard);
        static IEnumerable<FrameworkElement> Targets(FrameworkElement e){
            if(GetCard(e)||!HasCard(e)){if(e is not Border b||b.Child!=null||b.Height>=28)yield return e;yield break;}
            foreach(var child in Children(e))foreach(var target in Targets(child))yield return target;
        }
        FrameworkElement[] Targets()=>panel.Children.OfType<FrameworkElement>().SelectMany(Targets).Distinct().ToArray();
        public void Reset(bool animate){
            foreach(var item in states.Keys)Restore(item);states.Clear();stagger=animate&&Active;
            // Prime before the first render/layout of the new tree to eliminate full-page flash.
            if(stagger)foreach(var target in Targets()){target.BeginAnimation(UIElement.OpacityProperty,null);target.Opacity=0;target.RenderTransform=new TranslateTransform(0,10);}
            Schedule();
        }
        public void ResizeMode(bool active){
            resizing=active;stagger=false;
            if(active){foreach(var el in Targets()){Restore(el);states[el]=true;}}
            else Schedule();
        }
        public void Schedule(){if(queued||disposed||resizing)return;queued=true;scroll.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(Refresh));}
        void Changed(object sender,ScrollChangedEventArgs e)=>Schedule();
        void Resized(object sender,SizeChangedEventArgs e)=>Schedule();
        static void Restore(UIElement el){el.BeginAnimation(UIElement.OpacityProperty,null);el.Opacity=1;if(el.RenderTransform is TranslateTransform t){t.BeginAnimation(TranslateTransform.YProperty,null);t.Y=0;}}
        void Refresh(){
            queued=false;if(disposed||resizing||scroll.ViewportHeight<=0||!scroll.IsLoaded)return;
            var elements=Targets().Where(c=>c.ActualHeight>0&&c.Visibility==Visibility.Visible).ToArray();
            foreach(var old in states.Keys.Where(k=>!elements.Contains(k)).ToArray()){Restore(old);states.Remove(old);}
            if(elements.Length==0)return;
            int index=0;bool initial=stagger;stagger=false;
            foreach(var el in elements){
                if(!Active){Restore(el);states[el]=true;continue;}
                double y;
                try{y=el.TransformToAncestor(scroll).Transform(new Point(0,0)).Y;}catch(InvalidOperationException){continue;}
                bool on=Intersects(y,el.ActualHeight,scroll.ViewportHeight,states.TryGetValue(el,out var wasOn)&&wasOn?48:28);
                if(!states.TryGetValue(el,out var previous)){
                    states[el]=on;
                    if(!on){el.Opacity=0;el.RenderTransform=new TranslateTransform(0,10);}
                    else if(initial)Enter(el,Math.Min(index++*15,90),GetCard(el)?10:6);
                    else Restore(el);
                }else if(on!=previous){
                    states[el]=on;
                    if(el.RenderTransform is not TranslateTransform t||t.IsFrozen){t=new TranslateTransform();el.RenderTransform=t;}
                    Fade(el,on?1:0,on?160:120);Tween(t,TranslateTransform.YProperty,on?0:8,on?220:120,spring:on);
                }
            }
        }
        public void Dispose(){disposed=true;scroll.ScrollChanged-=Changed;panel.SizeChanged-=Resized;foreach(var item in states.Keys)Restore(item);states.Clear();}
    }
}
