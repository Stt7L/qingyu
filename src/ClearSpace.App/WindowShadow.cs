using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ClearSpace.App;

/// <summary>The rounded native region suppresses the standard DWM shadow. A single
/// owned, click-through, nonactivating layered surface draws only the exterior shadow.
/// Keeps the real HWND region and its sharp rounded rim unchanged.</summary>
internal sealed class WindowShadow : IDisposable {
    const double Extent=34;
    readonly Window owner;
    readonly Window window;
    readonly ShadowRing ring=new();
    bool disposed,closed,suspended,scheduled; RECT? lastRect;
    IntPtr hwnd;
    public WindowShadow(Window owner){
        this.owner=owner;
        window=new Window{Owner=owner,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
            Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,Focusable=false,IsHitTestVisible=false,
            WindowStartupLocation=WindowStartupLocation.Manual,Left=owner.Left-Extent,Top=owner.Top-Extent,
            Width=Math.Max(1,owner.ActualWidth+2*Extent),Height=Math.Max(1,owner.ActualHeight+2*Extent),Content=ring,Title="轻语窗口阴影"};
        window.SourceInitialized+=(_,_)=>{
            hwnd=new WindowInteropHelper(window).Handle;
            var source=HwndSource.FromHwnd(hwnd);
            source?.AddHook(HitTest);
            long style=GetWindowLongPtr(hwnd,-20).ToInt64();
            SetWindowLongPtr(hwnd,-20,new IntPtr(style|0x08000000|0x00000080|0x00000020));
        };
        window.Closed+=(_,_)=>closed=true;
        owner.LocationChanged+=Moved;owner.SizeChanged+=Sized;owner.StateChanged+=Moved;
        owner.IsVisibleChanged+=VisibleChanged;
    }
    IntPtr HitTest(IntPtr handle,int message,IntPtr wParam,IntPtr lParam,ref bool handled){
        if(message==0x84){handled=true;return new IntPtr(-1);} // HTTRANSPARENT
        if(message==0x21){handled=true;return new IntPtr(3);} // MA_NOACTIVATE
        return IntPtr.Zero;
    }
    void Moved(object? sender,EventArgs e)=>QueueRefresh();
    void Sized(object? sender,SizeChangedEventArgs e)=>QueueRefresh();
    void QueueRefresh(){
        if(disposed||closed||suspended||scheduled)return;
        scheduled=true;owner.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render,new Action(()=>{scheduled=false;Refresh();}));
    }
    public void SuspendForResize(bool value){
        if(suspended==value)return;suspended=value;lastRect=null;
        if(value){if(hwnd!=IntPtr.Zero)ShowWindow(hwnd,0);}
        else{Refresh();if(hwnd!=IntPtr.Zero&&window.IsVisible&&owner.IsVisible&&owner.WindowState==WindowState.Normal)ShowWindow(hwnd,4);}
    }
    void VisibleChanged(object sender,DependencyPropertyChangedEventArgs e)=>Refresh();
    public void Refresh(){
        if(disposed||closed||suspended)return;
        if(!owner.IsVisible||owner.WindowState!=WindowState.Normal){if(window.IsVisible)window.Hide();lastRect=null;return;}
        var main=new WindowInteropHelper(owner).Handle;
        if(main==IntPtr.Zero||!GetWindowRect(main,out var rect))return;
        var scale=VisualTreeHelper.GetDpi(owner).DpiScaleX;
        int pad=(int)Math.Ceiling(Extent*scale);
        if(window.IsVisible&&lastRect.HasValue&&lastRect.Value.Equals(rect))return;
        lastRect=rect;
        if(!window.IsVisible){
            window.Left=owner.Left-Extent;window.Top=owner.Top-Extent;
            window.Width=Math.Max(1,owner.ActualWidth+2*Extent);window.Height=Math.Max(1,owner.ActualHeight+2*Extent);
            window.Show();
        }
        // Use physical-window coordinates to keep the ring aligned on different-DPI monitors.
        SetWindowPos(hwnd,IntPtr.Zero,rect.Left-pad,rect.Top-pad,rect.Right-rect.Left+pad*2,rect.Bottom-rect.Top+pad*2,0x0010|0x0004|0x0200);
        var shadowDpi=VisualTreeHelper.GetDpi(window).DpiScaleX;
        ring.SetPadding(pad/shadowDpi,DesignTokens.WindowRadius*scale/shadowDpi);
    }
    public void Dispose(){
        if(disposed)return;disposed=true;
        owner.LocationChanged-=Moved;owner.SizeChanged-=Sized;owner.StateChanged-=Moved;owner.IsVisibleChanged-=VisibleChanged;
        if(!closed)window.Close();
    }
    sealed class ShadowRing : FrameworkElement {
        double inset=Extent,radius=DesignTokens.WindowRadius;
        public void SetPadding(double pad,double curve){if(Math.Abs(inset-pad)<.01&&Math.Abs(radius-curve)<.01)return;inset=pad;radius=curve;InvalidateVisual();}
        protected override void OnRender(DrawingContext dc){
            double w=ActualWidth-2*inset,h=ActualHeight-2*inset;
            if(w<=0||h<=0)return;
            var inside=new Rect(inset,inset,w,h);
            // Hollow geometry: even when the owner is below this owned window, it is
            // entirely transparent over the app, including the visible white rim.
            var outer=new RectangleGeometry(new Rect(0,0,ActualWidth,ActualHeight));
            var interior=new RectangleGeometry(inside,radius,radius);
            dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,outer,interior));
            const int bands=29;
            // Start flush at the physical edge. Directional spread grows gradually
            // with distance instead of shifting the entire shadow away from the rim.
            for(int i=bands;i>=0;i--){
                double d=(i+.20)*inset/34.0;
                double alpha=0.018+0.19*Math.Exp(-Math.Pow(d/10.0,1.5));
                if(i>19)alpha*=Math.Max(0,(bands-i)/(double)(bands-19));
                var brush=new SolidColorBrush(Color.FromArgb((byte)Math.Clamp(Math.Round(alpha*255),0,255),37,49,44));brush.Freeze();
                var pen=new Pen(brush,1.85);pen.Freeze();
                var r=inside;r.Inflate(d,d);r.Offset(0,d*.16);
                dc.DrawRoundedRectangle(null,pen,r,radius+d,radius+d);
            }
            dc.Pop();
        }
    }
    [StructLayout(LayoutKind.Sequential)] struct RECT{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr handle,int command);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle,out RECT rect);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr handle,IntPtr after,int x,int y,int cx,int cy,uint flags);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr handle,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr handle,int index,IntPtr value);
}
