using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ClearSpace.App;

// Native frame hit-testing ahead of WindowChrome: the actual visible curved corner
// is itself a diagonal resize handle. No transparent helper windows or fake edges.
internal sealed class RoundedResize : IDisposable {
    const uint WmNcHitTest=0x84;
    readonly Window window;
    readonly Action beginResize;readonly Action endResize;bool resizing;
    readonly IntPtr hwnd;
    readonly SubclassProc callback;
    bool installed;
    public RoundedResize(Window window,Action beginResize,Action endResize){
        this.beginResize=beginResize;this.endResize=endResize;
        this.window=window;hwnd=new WindowInteropHelper(window).Handle;callback=HitTest;
        if(hwnd!=IntPtr.Zero)installed=SetWindowSubclass(hwnd,callback,(UIntPtr)1,UIntPtr.Zero);
    }
    IntPtr HitTest(IntPtr handle,uint message,IntPtr wParam,IntPtr lParam,UIntPtr id,UIntPtr data){
        try{
            // WM_SIZING is sent before the new dimensions are applied, unlike SizeChanged.
            // Pure moving never enters the expensive resize pause.
            if(message==0x0214&&!resizing){resizing=true;beginResize();}
            else if((message==0x0232||message==0x001F)&&resizing){resizing=false;window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>{if(!resizing)endResize();}));}
            if(message==WmNcHitTest&&window.WindowState==WindowState.Normal&&(window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip)&&GetWindowRect(handle,out var r)){
                var xy=lParam.ToInt64();int x=(short)(xy&0xffff),y=(short)((xy>>16)&0xffff);
                double scale=Math.Max(1u,GetDpiForWindow(handle))/96d;
                if(x>=r.Left&&x<r.Right&&y>=r.Top&&y<r.Bottom){
                    bool left=x-r.Left<r.Right-1-x,top=y-r.Top<r.Bottom-1-y;
                    double dx=Math.Min(x-r.Left,r.Right-1-x)/scale,dy=Math.Min(y-r.Top,r.Bottom-1-y)/scale;
                    double radius=DesignTokens.WindowRadius;
                    if(dx<=radius+3&&dy<=radius+3&&Math.Sqrt(Math.Pow(radius-dx,2)+Math.Pow(radius-dy,2))>=radius-11)
                        return (IntPtr)(top?(left?13:14):(left?16:17));
                }
            }
        }catch{ /* Always let the normal frame handle unsupported native conditions. */ }
        return DefSubclassProc(handle,message,wParam,lParam);
    }
    public void Dispose(){if(installed){RemoveWindowSubclass(hwnd,callback,(UIntPtr)1);installed=false;}}
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int Left,Top,Right,Bottom;}
    delegate IntPtr SubclassProc(IntPtr h,uint msg,IntPtr wp,IntPtr lp,UIntPtr id,UIntPtr data);
    [DllImport("comctl32.dll")] [return:MarshalAs(UnmanagedType.Bool)] static extern bool SetWindowSubclass(IntPtr h,SubclassProc proc,UIntPtr id,UIntPtr data);
    [DllImport("comctl32.dll")] [return:MarshalAs(UnmanagedType.Bool)] static extern bool RemoveWindowSubclass(IntPtr h,SubclassProc proc,UIntPtr id);
    [DllImport("comctl32.dll")] static extern IntPtr DefSubclassProc(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
}
