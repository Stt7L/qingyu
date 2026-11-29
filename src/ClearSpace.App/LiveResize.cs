using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ClearSpace.App;

public partial class MainWindow {
    bool liveSizing;
    // Always paint newly exposed HWND pixels with the theme's underlying material.
    void PrepareResizeMaterial(){
        var color=dark?"#263132":"#DFDFDD";
        Background=Canvas.Background=DesignTokens.BrushOf(color);
        if(PresentationSource.FromVisual(this) is HwndSource source&&source.CompositionTarget!=null)
            source.CompositionTarget.BackgroundColor=DesignTokens.ColorOf(color);
    }
    static IEnumerable<DependencyObject> Visuals(DependencyObject root){
        yield return root;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var item in Visuals(VisualTreeHelper.GetChild(root,i)))yield return item;
    }
    void RefreshMotionVisuals(){
        foreach(var item in Visuals(Page)){
            if(item is FlowField f)f.Refresh();
            else if(item is BreathingHalo halo)halo.Refresh();
            else if(item is ScanPulse pulse)pulse.Refresh();
            else if(item is DotMatrixDisplay dot&&!MotionKit.Active)dot.SetFieldTarget(null);
        }
    }
    void BeginLiveResize(){
        if(liveSizing)return;
        liveSizing=true;MotionKit.LiveResize=true;
        // Avoid drawing or resizing a second full-window surface for each mouse move.
        // Leave the main compositor's existing brush clocks and cached card effects
        // intact: changing them across the visual tree during a sizing loop stalls it.
        frameShadow?.SuspendForResize(true);
        HideQuickMenu(true);CloseCandidateFilter();ClearOutgoing();reveal?.ResizeMode(true);
    }
    void EndLiveResize()=>EndLiveResize(true);
    void EndLiveResize(bool restore){
        if(!liveSizing)return;liveSizing=false;MotionKit.LiveResize=false;
        if(!restore)return;
        reveal?.ResizeMode(false);RefreshMotionVisuals();frameShadow?.SuspendForResize(false);
    }
}
