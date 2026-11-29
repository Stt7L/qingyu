using ClearSpace.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Data;
using System.Windows.Input;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Path = System.IO.Path;
namespace ClearSpace.App;

public partial class MainWindow : Window {
    readonly string[] titles={"概览","智能扫描","空间分析","软件与残留","历史记录","设置"};
    readonly List<Button> nav=new();
    MotionKit.ScrollReveal? reveal; int navigationGeneration,requestSerial,pendingPage=-1; bool rendered; WindowShadow? frameShadow; RoundedResize? roundedResize;
    ScanResult? scan; CancellationTokenSource? scanning; CancellationTokenSource? cleaning; int activePage;
    bool dark, motion=SystemParameters.ClientAreaAnimation, glass=true;
    TextBlock? scanProgress,operationLabel;
    string operationStatus="";
    GeneratedIcon? maximizeIcon;
    List<string> roots=new();
    DriveSnapshot[] drives=Array.Empty<DriveSnapshot>();
    readonly string[] categories={"全部","建议删除","人工确认","保护","未知"};
    string candidateFilter="全部"; string candidateQuery="";
    readonly HashSet<string> purposeFilters=new(StringComparer.Ordinal);
    readonly HashSet<string> typeFilters=new(StringComparer.Ordinal);
    CandidateSelection? candidateSelection,selectionView; Action? selectionHandler;
    bool scanSetupOpen; string? lastCleanupNotice;
    CandidateSelection GetSelection(ScanResult result){
        if(candidateSelection==null||!ReferenceEquals(candidateSelection.Result,result))candidateSelection=new CandidateSelection(result);
        return candidateSelection;
    }
    void DetachCandidateView(){
        CloseCandidateFilter();
        if(selectionView!=null&&selectionHandler!=null)selectionView.Changed-=selectionHandler;
        selectionView=null;selectionHandler=null;ScanActionHost.Child=null;ScanActionHost.Visibility=Visibility.Collapsed;
    }
    public MainWindow() {
        InitializeComponent();
        // WPF WindowChrome passes the native rounding value to GDI as an ellipse diameter.
        // The rim uses the same physical curve's radius, not a second larger curve.
        System.Windows.Shell.WindowChrome.GetWindowChrome(this).CornerRadius=new CornerRadius(DesignTokens.WindowRadius*2);
        WindowRim.CornerRadius=new CornerRadius(DesignTokens.WindowRadius);
        BrandGlyphWell.Child=new GeneratedIcon("search",21,DesignTokens.BrushOf("#34594A"));
        MinimizeButton.Content=new GeneratedIcon("minus",13);
        MaximizeButton.Content=maximizeIcon=new GeneratedIcon("maximize",12);
        CloseButton.Content=new GeneratedIcon("close",12);
        var settingsText=new TextBlock{Text="设置",FontSize=12,VerticalAlignment=VerticalAlignment.Center};
        var settingsArrow=new GeneratedIcon("chevron",9){LayoutTransform=new RotateTransform(90),Margin=new Thickness(6,0,0,0)};
        SettingsButton.Content=H(settingsText,settingsArrow);
        NavDate.Text=DateTime.Now.ToString("yyyy / MM / dd")+"  ·  本地";
        Canvas.SizeChanged+=(_,_)=>{UpdateFrameClip();NavDate.Visibility=Canvas.ActualWidth<1160?Visibility.Collapsed:Visibility.Visible;};StateChanged+=(_,_)=>{UpdateFrameClip();maximizeIcon?.SetKind(WindowState==WindowState.Maximized?"restore":"maximize");};
        reveal=new MotionKit.ScrollReveal(PageScroll,Page);WireQuickMenu();WireCandidateFilter();WireCleanupModal();Closed+=(_,_)=>{EndLiveResize(false);DismissCleanupModal(false,false);roundedResize?.Dispose();DetachCandidateView();reveal?.Dispose();ClearOutgoing();frameShadow?.Dispose();};
        drives=DiskEngine.Drives(); roots=drives.Select(d=>d.Name).ToList();
        for(int i=0;i<5;i++){var b=MakeNav(i);nav.Add(b);Navigation.Children.Add(b);}
        NavPill.RenderTransform=new TranslateTransform();Navigation.SizeChanged+=(_,_)=>UpdateNavIndicator(false);
        Loaded+=(_,_)=>{var settings=LocalData.Settings();motion=settings.Motion&&SystemParameters.ClientAreaAnimation;MotionKit.Enabled=motion;glass=settings.Glass;TryBackdrop();Theme(settings.Dark);frameShadow=new WindowShadow(this);frameShadow.Refresh();roundedResize=new RoundedResize(this,BeginLiveResize,EndLiveResize);Keyboard.ClearFocus();};
        Closing+=(s,e)=>{if(cleaning!=null){e.Cancel=true;cleaning.Cancel();SetStatus("正在停止当前清理，请等待本项完成。");Render(1);return;}DismissCleanupModal(false,false);scanning?.Cancel();};
    }
    void UpdateFrameClip(){WindowRim.Visibility=WindowState==WindowState.Normal?Visibility.Visible:Visibility.Collapsed;}
    Brush B(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    TextBlock T(string s,double size=14,string? color=null,bool bold=false) {
        var t=new TextBlock{Text=s,FontSize=size,FontWeight=bold?DesignTokens.Emphasis:DesignTokens.Body};
        if(color!=null)t.Foreground=B(color);else t.SetResourceReference(TextBlock.ForegroundProperty,"Ink");return t;
    }
    TextBlock Sub(string s){var t=T(s,12);t.SetResourceReference(TextBlock.ForegroundProperty,"Muted");return t;}
    Button Btn(string text,Action action,bool primary=false){
        var b=new Button{Content=text,Background=DesignTokens.Resource(primary?"Accent":"ButtonSurface"),Foreground=DesignTokens.Resource(primary?"AccentInk":"Ink"),Margin=new Thickness(0,0,8,0)};
        b.Click+=(_,_)=>action();return b;
    }
    void ButtonGlyph(Button button,string label,string kind,bool primary=false){
        var ink=DesignTokens.Resource(primary?"AccentInk":"Ink");
        var glyph=new GeneratedIcon(kind,17,ink){Margin=new Thickness(0,0,8,0)};
        var text=T(label,13);text.Foreground=ink;text.VerticalAlignment=VerticalAlignment.Center;
        button.Content=H(glyph,text);System.Windows.Automation.AutomationProperties.SetName(button,label);
    }
    Border Card(UIElement content,int pad=20,Brush? bg=null){
        var card=PanelGlass(content,pad,DesignTokens.Radius,bg??Token("Surface"));card.Margin=new Thickness(0,0,0,12);return card;
    }
    void Add(UIElement el)=>Page.Children.Add(el);
    static StackPanel V(params UIElement[] children){var p=new StackPanel();foreach(var c in children)p.Children.Add(c);return p;}
    static StackPanel H(params UIElement[] children){var p=new StackPanel{Orientation=Orientation.Horizontal};foreach(var c in children)p.Children.Add(c);return p;}
    static string Size(long v){double n=Math.Abs((double)v);string[] units={"B","KiB","MiB","GiB","TiB"};int i=0;while(n>=1024&&i<4){n/=1024;i++;}return (v<0?"−":"")+n.ToString(i>1?"0.00":"0")+" "+units[i];}
    static string RiskText(Risk r)=>r switch{Risk.Low=>"建议删除",Risk.Review=>"人工确认",Risk.Protected=>"保护",_=>"未知"};
    Button MakeNav(int i){
        var b=new Button{Style=(Style)FindResource("NavButtonStyle"),Content=titles[i],Tag=i,Background=Brushes.Transparent,Padding=new Thickness(16,6,16,6),Height=36,FontWeight=DesignTokens.Body,FontSize=13.5,Margin=new Thickness(2,0,2,0)};
        MotionKit.SetInteractive(b,false);b.FocusVisualStyle=null;System.Windows.Automation.AutomationProperties.SetName(b,titles[i]);b.Click+=Navigate;return b;
    }
    int pillIndex=-1;
    void UpdateNavIndicator(bool animate,int? index=null){
        int i=index??(pendingPage>=0?pendingPage:activePage);if(NavPill.RenderTransform is not TranslateTransform t)return;
        if(i<0||i>=nav.Count){MotionKit.Fade(NavPill,0,120);pillIndex=-1;return;}
        var b=nav[i];if(b.ActualWidth<2||Navigation.ActualWidth<2)return;
        double x=b.TransformToAncestor(NavHost).Transform(new Point(0,0)).X,w=b.ActualWidth;
        bool move=animate&&MotionKit.Active&&pillIndex>=0&&pillIndex!=i;
        if(pillIndex==i&&Math.Abs((double)t.GetAnimationBaseValue(TranslateTransform.XProperty)-x)<.4&&Math.Abs((double)NavPill.GetAnimationBaseValue(WidthProperty)-w)<.4)return;
        pillIndex=i;
        if(move){MotionKit.Tween(t,TranslateTransform.XProperty,x,230,spring:true);MotionKit.TweenElement(NavPill,WidthProperty,w,230,true);}
        else{t.BeginAnimation(TranslateTransform.XProperty,null);t.X=x;NavPill.BeginAnimation(WidthProperty,null);NavPill.Width=w;}
        MotionKit.Fade(NavPill,1,120);
    }
    void Navigate(object sender,RoutedEventArgs e){if(sender is Button b&&int.TryParse(b.Tag?.ToString(),out int index))RequestPage(index);}
    void ClearOutgoing(){
        OutgoingPage.BeginAnimation(OpacityProperty,null);OutgoingPage.Opacity=1;
        OutgoingPage.Effect=null;OutgoingPage.CacheMode=null;OutgoingPage.Children.Clear();
        OutgoingPage.Visibility=Visibility.Collapsed;
    }
    void RequestPage(int i){
        if(cleanupConfirmation!=null)return;
        HideQuickMenu(true);CloseCandidateFilter();
        if(pendingPage==i||pendingPage<0&&rendered&&i==activePage)return;
        int serial=++requestSerial;pendingPage=i;
        UpdateNavIndicator(true,i);
        if(!rendered||!MotionKit.Active){
            pendingPage=-1;ClearOutgoing();Render(i);return;
        }
        if(i==activePage){pendingPage=-1;return;}
        // Yield to the compositor/input before creating the next page. No CPU screenshot,
        // pixel readback or bitmap encoding occurs in the click handler.
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>{
            if(serial!=requestSerial||pendingPage!=i||!IsLoaded)return;
            pendingPage=-1;
            if(!MotionKit.Active||PageViewport.ActualWidth<1){ClearOutgoing();Render(i);return;}
            SwapLivePage(i);
        }));
    }
    void SwapLivePage(int i){
        ClearOutgoing();
        var previous=PageScroll;double offset=previous.VerticalOffset;
        reveal?.Dispose();reveal=null;
        PageViewport.Children.Remove(previous);
        previous.IsHitTestVisible=false;previous.Focusable=false;
        OutgoingPage.Children.Add(previous);previous.ScrollToVerticalOffset(offset);
        OutgoingPage.Visibility=Visibility.Visible;OutgoingPage.Opacity=1;
        // Compositor-side cache: only the old transient layer is blurred, not new text.
        OutgoingPage.CacheMode=new BitmapCache{RenderAtScale=.65,EnableClearType=false};
        OutgoingPage.Effect=new BlurEffect{Radius=0,KernelType=KernelType.Gaussian,RenderingBias=RenderingBias.Performance};
        UnregisterName("PageScroll");UnregisterName("Page");
        Page=new StackPanel{Name="Page"};
        PageScroll=new ScrollViewer{Name="PageScroll",Content=Page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,PanningMode=PanningMode.VerticalOnly,FocusVisualStyle=null};
        RegisterName("PageScroll",PageScroll);RegisterName("Page",Page);
        PageViewport.Children.Insert(0,PageScroll);
        reveal=new MotionKit.ScrollReveal(PageScroll,Page);
        Render(i);
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>{
            if(!OutgoingPage.Children.Contains(previous))return;
            if(!MotionKit.Active){ClearOutgoing();return;}
            var blur=(BlurEffect)OutgoingPage.Effect;
            MotionKit.Tween(blur,BlurEffect.RadiusProperty,6,150);
            var fade=MotionKit.Smooth(new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(205)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.HoldEnd});
            fade.Completed+=(_,_)=>{if(OutgoingPage.Children.Contains(previous))ClearOutgoing();};
            OutgoingPage.BeginAnimation(OpacityProperty,fade);
        }));
    }
    void Render(int i){
        bool entering=!rendered||i!=activePage;rendered=true;++navigationGeneration;
        Page.BeginAnimation(OpacityProperty,null);Page.Opacity=1;Page.RenderTransform=null;
        activePage=i;DetachCandidateView();Page.Children.Clear();scanProgress=null;operationLabel=null;
        for(int n=0;n<nav.Count;n++){nav[n].Background=Brushes.Transparent;nav[n].FontWeight=DesignTokens.Body;System.Windows.Automation.AutomationProperties.SetItemStatus(nav[n],n==i?"已选中":"");}
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>UpdateNavIndicator(entering)));
        SettingsButton.Background=i==5?DesignTokens.Resource("NavSelected"):DesignTokens.Resource("ControlGlass");PageScroll.ScrollToTop();
        switch(i){case 0:Overview();break;case 1:ScanPage();break;case 2:Analysis();break;case 3:Software();break;case 4:History();break;case 5:Settings();break;}
        reveal?.Reset(entering);
    }
    void RiskCol(DataGrid grid){
        var style=GridTextStyle();
        foreach(var pair in new[]{(Risk.Low,"RiskLow"),(Risk.Review,"RiskReview"),(Risk.Protected,"RiskProtected"),(Risk.Unknown,"RiskUnknown")}){
            var trigger=new DataTrigger{Binding=new Binding("Rule.Risk"),Value=pair.Item1};trigger.Setters.Add(new Setter(TextBlock.ForegroundProperty,DesignTokens.Resource(pair.Item2)));style.Triggers.Add(trigger);
        }
        grid.Columns.Add(new DataGridTextColumn{Header="清理建议",Binding=new Binding("RiskLabel"),ElementStyle=style,Width=new DataGridLength(.8,DataGridLengthUnitType.Star)});
    }
    static Style GridTextStyle(){
        var style=new Style(typeof(TextBlock),(Style)Application.Current.Resources[typeof(TextBlock)]);
        style.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center));
        style.Setters.Add(new Setter(TextBlock.FontFamilyProperty,new FontFamily(DesignTokens.FontName)));
        style.Setters.Add(new Setter(TextBlock.FontWeightProperty,DesignTokens.Body));
        style.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.NoWrap));style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));
        style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding("Text"){RelativeSource=new RelativeSource(RelativeSourceMode.Self)}));
        return style;
    }
    static void GridCol(DataGrid grid,string label,string binding,double weight,string? sort=null)=>grid.Columns.Add(new DataGridTextColumn{Header=label,Binding=new Binding(binding),Width=new DataGridLength(weight,DataGridLengthUnitType.Star),SortMemberPath=sort??binding,ElementStyle=GridTextStyle()});
    void SetStatus(string value){operationStatus=value;if(operationLabel!=null){operationLabel.Text=value;operationLabel.ToolTip=value;operationLabel.Visibility=string.IsNullOrEmpty(value)?Visibility.Collapsed:Visibility.Visible;}}
    async void BeginScan(bool deep){
        if(scanning!=null||cleaning!=null||cleanupConfirmation!=null)return;if(roots.Count==0){MessageBox.Show("至少选择一个磁盘");return;}scanning=new CancellationTokenSource();var token=scanning.Token;var selected=roots.ToArray();SetStatus("扫描进行中");Render(1);
        try{
            var p=new Progress<ScanProgress>(x=>{SetStatus($"已扫描 {x.Files:N0} · 跳过 {x.Skipped:N0}");if(scanProgress!=null){scanProgress.Text=$"{x.Files:N0} 个文件 · {x.Path}";scanProgress.ToolTip=x.Path;}});
            scan=await Task.Run(()=>DiskEngine.Scan(selected,deep,token,p));candidateSelection=null;scanSetupOpen=false;candidateQuery="";purposeFilters.Clear();typeFilters.Clear();
            candidateFilter=scan.Candidates.Any(c=>c.CanRecycle&&c.Rule.Risk==Risk.Low)?"建议删除":scan.Candidates.Any(c=>c.CanRecycle&&c.Rule.Risk==Risk.Review)?"人工确认":"全部";
            try{if(scan.Files>0)LocalData.AddSnapshot(DashboardSnapshot.Capture(scan,DiskEngine.Drives()));}catch(Exception e){MessageBox.Show(this,"快照保存失败："+e.Message);}
            SetStatus(scan.Incomplete?"已取消 · 保留部分扫描结果":$"扫描完成 · {scan.Files:N0} 个文件");
        }catch(Exception ex){SetStatus("扫描失败："+ex.Message);}
        finally{scanning.Dispose();scanning=null;Render(activePage);}
    }
    async void Plan(Candidate[] selected){
        if(scanning!=null||cleaning!=null||cleanupConfirmation!=null)return;
        if(selected.Length==0){MessageBox.Show(this,"请先勾选要清理的文件。");return;}
        var allowed=selected.Where(c=>c.CanRecycle).DistinctBy(c=>c.Path,StringComparer.OrdinalIgnoreCase).ToArray();
        if(allowed.Length==0){MessageBox.Show(this,"所选项目为保护项、共享文件或身份未知，不允许清理。");return;}
        if(!await ConfirmCleanupAsync(allowed))return;
        if(!IsLoaded||scanning!=null||cleaning!=null)return;
        cleaning=new CancellationTokenSource();SetStatus("正在逐项复核和移入回收站…");Render(1);
        try{
            var report=await CleanupEngine.RunAsync(allowed,cleaning.Token,new Progress<(int Done,int Total)>(p=>SetStatus($"清理 {p.Done}/{p.Total} 项")));
            try{LocalData.AddHistory(report);}catch(Exception e){MessageBox.Show(this,"清理记录保存失败："+e.Message);}
            scan=null;candidateSelection=null;scanSetupOpen=false;
            lastCleanupNotice=$"已移入回收站 {report.Entries.Count(e=>e.Status=="已移入回收站"):N0} 项 · 未完成 / 需核实 {report.Entries.Count(e=>e.Status!="已移入回收站"):N0} 项 · 可用空间变化 {Size(report.Actual)}。";
            SetStatus(lastCleanupNotice);
        }catch(Exception e){lastCleanupNotice="清理停止："+e.Message;SetStatus(lastCleanupNotice);scan=null;candidateSelection=null;scanSetupOpen=false;}
        finally{cleaning.Dispose();cleaning=null;Render(4);}
    }
    void SetMotion(bool value){motion=value&&SystemParameters.ClientAreaAnimation;MotionKit.Enabled=motion;if(!motion)ClearOutgoing();reveal?.Reset(false);SavePreferences();}
    void Theme(bool value){
        ClearOutgoing();dark=value;DesignTokens.Apply(dark,glass,AmbientLayer,ContentShell);PrepareResizeMaterial();TryBackdrop();SavePreferences();Render(activePage);
    }
    void SavePreferences(){try{LocalData.SaveSettings(new(dark,motion,glass));}catch(Exception e){MessageBox.Show(this,"设置保存失败："+e.Message);}}
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    void TryBackdrop(){try{var h=new System.Windows.Interop.WindowInteropHelper(this).Handle;int corner=1;DwmSetWindowAttribute(h,33,ref corner,4);int border=unchecked((int)0xFFFFFFFE);DwmSetWindowAttribute(h,34,ref border,4);}catch{}}
    void Minimize(object s,RoutedEventArgs e)=>WindowState=WindowState.Minimized;
    void Maximize(object s,RoutedEventArgs e){
        BeginLiveResize();WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle,new Action(()=>EndLiveResize()));
    }
    void CloseApp(object s,RoutedEventArgs e)=>Close();
}
