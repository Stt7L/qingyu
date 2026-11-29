using ClearSpace.App;
using ClearSpace.Core;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Automation;
using System.Runtime.InteropServices;
internal static class Program {
    [STAThread] public static int Main(){
        var app=new App();app.InitializeComponent();
        int n=0;
        void Check(bool condition,string label){if(!condition){Console.Error.WriteLine("FAIL "+label);Environment.Exit(1);}Console.WriteLine("PASS "+label);n++;}
        var (fg,muted,active)=(Brushes.Black,Brushes.Gray,Brushes.DarkGreen);
        app.Resources["Ink"]=fg;app.Resources["Muted"]=muted;app.Resources["Accent"]=active;app.Resources["ChartActive"]=active;
        app.Resources["ChartTrack"]=muted;app.Resources["Outline"]=Brushes.White;app.Resources["ButtonSurface"]=Brushes.White;
        var dots=new DotMatrixDisplay();
        Check(DotMatrixDisplay.Mask('0').Length==35&&DotMatrixDisplay.Mask('0').Count(x=>x)>0,"5x7 dot mask");
        dots.SetValue("123.4",fg,false);Check(dots.CurrentText=="123.4"&&dots.DotCount==210,"fixed reusable layout");
        dots.SetValue("123.4",fg,false);Check(dots.LastChangedDots==0,"unchanged number has no animation");
        dots.SetValue("123.5",fg,true);Check(dots.LastChangedDots>0&&dots.LastChangedDots<35,"only changed glyph dots transition");
        dots.SetValue("--",fg,false);Check(dots.CurrentText=="--","empty snapshot no fake number");
        var pull=DotMatrixDisplay.MagneticOffset(new Point(0,0),new Point(12,0),1,1);
        Check(pull.X>0&&pull.X<2.35&&Math.Abs(pull.Y)<.01,"magnetic field is directional with bounded displacement");
        Check(DotMatrixDisplay.MagneticOffset(new Point(0,0),new Point(80,0),1,1).Length==0&&DotMatrixDisplay.MagneticOffset(new Point(0,0),new Point(12,0),0,1).Length==0,"field is local and settles to original glyph");
        var timeline=new TimelineStrip(new[]{"11/27 18:00","11/28 21:30","当前"},false);
        int idx=-1,events=0;timeline.SelectionChanged+=i=>{idx=i;events++;};
        timeline.Select(2);timeline.Select(0);timeline.Select(0);
        Check(idx==0&&events==2&&timeline.SelectedIndex==0,"timeline changes index once per selection");
        Check(timeline.ColumnDefinitions.Count==3,"timeline stable layout");
        timeline.Select(-1);Check(timeline.SelectedIndex==0,"invalid selection ignored");
        var ff=(FontFamily)app.Resources["AppFont"];
        Check(ff.Source.StartsWith("HarmonyOS Sans SC"),"HarmonyOS Sans SC shared font token");
        var font=new FontFamily("HarmonyOS Sans SC");
        var known=Fonts.SystemFontFamilies.Any(f=>f.Source=="HarmonyOS Sans SC");
        if(known){
            bool light=new Typeface(font,FontStyles.Normal,FontWeights.Light,FontStretches.Normal).TryGetGlyphTypeface(out var lf);
            bool regular=new Typeface(font,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out var rf);
            bool medium=new Typeface(font,FontStyles.Normal,FontWeights.Medium,FontStretches.Normal).TryGetGlyphTypeface(out var mf);
            Check(light&&regular&&medium&&lf.Weight.ToOpenTypeWeight()<rf.Weight.ToOpenTypeWeight()&&mf.Weight.ToOpenTypeWeight()>rf.Weight.ToOpenTypeWeight(),"native Light/Regular/Medium font faces");
            Console.WriteLine($"FONT {lf.Weight.ToOpenTypeWeight()}/{rf.Weight.ToOpenTypeWeight()}/{mf.Weight.ToOpenTypeWeight()}");
        }else Console.WriteLine("INFO HarmonyOS not installed; fallback typography used");
        Check(MotionKit.ScrollReveal.Intersects(550,90,600),"scroll section enters viewport");
        Check(!MotionKit.ScrollReveal.Intersects(700,90,600)&&!MotionKit.ScrollReveal.Intersects(-220,80,600),"scroll section outside viewport stays hidden");
        bool prior=MotionKit.Enabled;MotionKit.Enabled=false;var visible=new Border();MotionKit.Enter(visible,100,8);
        Check(visible.Opacity==1&&((TranslateTransform)visible.RenderTransform).Y==0&&!MotionKit.Active,"reduced motion leaves content immediately visible");
        MotionKit.Enabled=prior;
        if(MotionKit.Active){
            var first=new Border{Height=160};var second=new Border{Height=160};var third=new Border{Height=160};
            var panel=new StackPanel();panel.Children.Add(first);panel.Children.Add(second);panel.Children.Add(third);
            var scroll=new ScrollViewer{Height=165,Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            var host=new Window{Width=280,Height=230,Content=scroll,ShowActivated=false,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,Left=-10000,Top=-10000,WindowStyle=WindowStyle.None};
            using(var reveal=new MotionKit.ScrollReveal(scroll,panel)){
                host.Show();reveal.Reset(false);Pump(100);
                Check(first.Opacity>.9&&third.Opacity<.1,"actual scroll viewport hides distant section");
                scroll.ScrollToVerticalOffset(315);Pump(420);
                Check(first.Opacity<.1&&third.Opacity>.9,"scroll changes real section opacity");
            }
            host.Close();
        }
        var density=CapacityDotChart.Heights(new[]{new DriveSnapshot("A","sample",1000,200),new DriveSnapshot("B","sample",2000,1000)},6);
        Check(density.Length==6&&density.Take(2).All(v=>Math.Abs(v-.8)<.001)&&density.Skip(2).All(v=>Math.Abs(v-.5)<.001),"dot chart uses measured capacity partitions");
        Check(CapacityDotChart.Heights(Array.Empty<DriveSnapshot>(),6).All(x=>x==0),"no fictional capacity chart");
        var risk=new RiskTickChart();risk.SetRatio(.275,false);Check(Math.Abs(risk.Ratio-.275)<.001,"tick marker is actual low-risk ratio");
        risk.SetRatio(null,false);Check(risk.Ratio<0,"unmeasured risk has no marker");
        var meter=new MicroUsageChart();meter.SetValues(new[]{.2,.2,.52});Check(Math.Abs(meter.Progress!.Value-.52)<.001,"mini-meter uses last measured ratio, not full-width historical trend");
        meter.SetValues(new[]{.5},false);Check(meter.Progress==null,"unmeasured mini-meter has no fill");
        var ease=new MotionKit.DampedSpringEase();Check(ease.Ease(0)==0&&ease.Ease(1)==1&&ease.Ease(.30)>1,"damped spring overshoot and exact settlement");
        var b=new Button{Style=(Style)app.Resources[typeof(Button)]};b.ApplyTemplate();Check(b.FocusVisualStyle==null,"button default dotted focus adorner removed");
        foreach(var asset in new[]{"shield","cache","archive","video","disk","app-icon","brand-mark"}){
            var source=new System.Windows.Media.Imaging.BitmapImage(new Uri($"pack://application:,,,/Qingyu;component/Assets/{asset}.png"));
            Check(source.PixelWidth==256&&source.PixelHeight==256,"embedded original artwork "+asset);
        }
        foreach(var name in new[]{"cache","archive","video","disk","chart","shield","chevron","plus","minus","maximize","close","restore","search","settings","clock","folder","moon","motion","model","file"}){
            var source=GeneratedIcon.Source(name);
            Check(source.PixelWidth==256&&source.PixelHeight==256&&Math.Abs(source.DpiX-300)<1&&Math.Abs(source.DpiY-300)<1,"300 DPI generated glyph "+name);
        }
        Check(System.Windows.Media.Animation.Timeline.GetDesiredFrameRate(MotionKit.Smooth(new System.Windows.Media.Animation.DoubleAnimation()))==120,"transition clocks request 120 frames per second");
        var main=app.Windows.OfType<MainWindow>().FirstOrDefault();
        Check(main!=null,"real window initialized during dispatcher smoke");
        Check(((Grid)main!.FindName("Canvas")).Clip==null,"native frame has no duplicate rounded clip");
        var chrome=System.Windows.Shell.WindowChrome.GetWindowChrome(main);
        var rim=(Border)main.FindName("WindowRim");
        Check(chrome.CornerRadius.TopLeft==72&&rim.CornerRadius.TopLeft==36&&chrome.GlassFrameThickness==new Thickness(0)&&rim.Visibility==Visibility.Visible,"36-DIP ring matches 72-DIP native ellipse diameter");
        var hwnd=new System.Windows.Interop.WindowInteropHelper(main).Handle;
        var nativeRgn=CreateRectRgn(0,0,1,1);
        try{
            Check(GetWindowRgn(hwnd,nativeRgn)>0,"actual native window region exists");
            double radius=36*VisualTreeHelper.GetDpi(main).DpiScaleX;
            bool matches=true;foreach(int y in new[]{0,(int)(radius*.25),(int)(radius*.5),(int)(radius*.75),(int)radius}){
                int x=0;while(x<radius+4&&!PtInRegion(nativeRgn,x,y))x++;
                double py=Math.Min(radius,Math.Max(0,radius-y-.5));double expected=radius-Math.Sqrt(radius*radius-py*py);
                matches&=Math.Abs(x-expected)<4;
                Console.WriteLine($"FRAME y={y} boundary={x} expected={expected:F1}");
            }
            Check(matches&&!PtInRegion(nativeRgn,2,2)&&PtInRegion(nativeRgn,(int)radius,(int)radius),"native contour and rendered rim use same radius");
        }finally{DeleteObject(nativeRgn);}
        Check(GetWindowRect(hwnd,out var bounds),"native window bounds available");
        int inset=(int)Math.Round(12*VisualTreeHelper.GetDpi(main).DpiScaleX);
        int Hit(int x,int y)=>SendMessage(hwnd,0x84,IntPtr.Zero,(IntPtr)((long)(ushort)x|((long)(ushort)y<<16))).ToInt32();
        Check(Hit(bounds.Left+inset,bounds.Top+inset)==13&&Hit(bounds.Right-1-inset,bounds.Top+inset)==14&&Hit(bounds.Left+inset,bounds.Bottom-1-inset)==16&&Hit(bounds.Right-1-inset,bounds.Bottom-1-inset)==17,"all four visible rounded corners report native diagonal resize hit tests");
        Check(((Border)main.FindName("BrandGlyphWell")).Child is GeneratedIcon brand&&brand.Kind=="search","brand mark uses generated artwork");
        var nav=(StackPanel)main.FindName("Navigation");var navButton=(Button)nav.Children[0];navButton.ApplyTemplate();
        Check(navButton.Template.FindName("HoverVeil",navButton)==null,"navigation has no shared gray overlay");
        Check(TextOptions.GetTextRenderingMode(main)==TextRenderingMode.ClearType,"window uses native subpixel glyph rendering");
        IEnumerable<DependencyObject> Descendants(DependencyObject root){for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);yield return child;foreach(var item in Descendants(child))yield return item;}}
        var page=(StackPanel)main.FindName("Page");
        Check(main.FindName("Status")==null,"persistent footer removed");
        Check(((Button)main.FindName("MinimizeButton")).Content is GeneratedIcon mi&&mi.Kind=="minus"&&((Button)main.FindName("MaximizeButton")).Content is GeneratedIcon ma&&ma.Kind=="maximize"&&((Button)main.FindName("CloseButton")).Content is GeneratedIcon cl&&cl.Kind=="close","window controls use generated glyphs");
        var realTimeline=Descendants(page).OfType<TimelineStrip>().First();
        Check(realTimeline.ActualHeight>=64,"timeline reserves complete date label row");
        var dateButtons=realTimeline.Children.OfType<Button>().ToArray();
        foreach(var db in dateButtons){var st=(StackPanel)db.Content;var label=(TextBlock)st.Children[1];var bottom=label.TranslatePoint(new Point(0,label.ActualHeight),realTimeline).Y;Console.WriteLine($"DATE {label.Text}: {label.ActualHeight:F1}/{label.DesiredSize.Height:F1} stack {st.ActualHeight:F1}/{st.DesiredSize.Height:F1} bottom {bottom:F1}/{realTimeline.ActualHeight:F1}");}
        Check(dateButtons.Length>0&&dateButtons.All(b=>b.Content is StackPanel st&&st.Children[1] is TextBlock label&&label.ActualHeight+label.Margin.Top+label.Margin.Bottom>=label.DesiredSize.Height-.5&&st.ActualHeight>=st.DesiredSize.Height-.5&&label.TranslatePoint(new Point(0,label.ActualHeight),realTimeline).Y<=realTimeline.ActualHeight+.5),"all timeline labels fit without clipping");
        for(int i=0;i<dateButtons.Length;i++){
            var st=(StackPanel)dateButtons[i].Content;var slot=(Grid)st.Children[0];var label=(TextBlock)st.Children[1];
            var a=slot.TranslatePoint(new Point(slot.ActualWidth/2,0),realTimeline).X;
            var dateCenter=label.TranslatePoint(new Point(label.ActualWidth/2,0),realTimeline).X;
            var tick=realTimeline.TickCenter(i);
            Console.WriteLine($"AXIS {i}: tick {tick:F2}, pin {a:F2}, date {dateCenter:F2}");
            Check(Math.Abs(a-tick)<=1&&Math.Abs(dateCenter-tick)<=1,"tick, pin, date share axis "+i);
        }
        foreach(var count in new[]{1,3,7}){
            var probe=new TimelineStrip(Enumerable.Range(0,count).Select(i=>i==count-1?"当前":$"11/29 {i:D2}:00").ToArray(),false){UseLayoutRounding=true};
            const double width=700;probe.Measure(new Size(width,64));probe.Arrange(new Rect(0,0,width,64));probe.UpdateLayout();
            var pb=probe.Children.OfType<Button>().ToArray();bool aligned=pb.Length==count;
            for(int i=0;i<pb.Length;i++){var st=(StackPanel)pb[i].Content;var slot=(Grid)st.Children[0];var dt=(TextBlock)st.Children[1];double axis=probe.TickCenter(i);
                aligned&=Math.Abs(slot.TranslatePoint(new Point(slot.ActualWidth/2,0),probe).X-axis)<=1&&Math.Abs(dt.TranslatePoint(new Point(dt.ActualWidth/2,0),probe).X-axis)<=1;}
            Check(aligned,"ruler alignment with "+count+" snapshots at 700 DIP");
        }
        var art=Descendants(page).OfType<Image>().ToArray();Check(art.Length>0&&art.All(img=>img.Opacity<=.16),"artwork is ambient, not the foreground icon");
        Check(art.Any(img=>img.Source is System.Windows.Media.Imaging.BitmapImage bmp&&bmp.UriSource.ToString().EndsWith("shield-inward.png")&&bmp.PixelWidth==512&&Math.Abs(bmp.DpiX-300)<1&&img.Opacity<.16&&img.RenderTransform.Value.IsIdentity),"original inward shield artwork with unreversed check mark");
        var cardArt=art.Where(a=>a.Visibility==Visibility.Visible).Select(a=>(a.Source as System.Windows.Media.Imaging.BitmapImage)?.UriSource.ToString()??"").ToArray();
        Check(new[]{"cache.png","archive.png","video.png"}.All(k=>cardArt.Any(u=>u.EndsWith(k))),"each cleanup category has its own ambient illustration");
        var responsiveHome=Descendants(page).OfType<Grid>().Single(g=>Equals(g.Tag,"ResponsiveOverview"));
        var cleanupGrid=responsiveHome.Children.OfType<Grid>().Single(g=>g.Children.OfType<Border>().Count(MotionKit.GetCard)==3);
        var pendingChips=Descendants(cleanupGrid).OfType<TextBlock>().Where(t=>t.Text=="待扫描").Select(t=>(Border)t.Parent).ToArray();
        Check(pendingChips.Length==3&&pendingChips.All(b=>Equals(b.Background,pendingChips[0].Background)),"identical waiting status uses identical neutral chip material");
        var seeAll=Descendants(page).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="查看全部清理线索");
        seeAll.ApplyTemplate();
        Check(seeAll.ActualHeight==28&&MotionKit.GetButtonRadius(seeAll).TopLeft==14&&seeAll.Template.FindName("Body",seeAll) is Border capsule&&capsule.CornerRadius.TopLeft==14,"all-items capsule has exact half-height corner radius");
        var fields=Descendants(page).OfType<FlowField>().ToArray();
        Check(fields.Length==3,"all three requested diffuse cards have independent flow fields");
        RadialGradientBrush FirstGradient(FlowField f)=>((DrawingGroup)((DrawingBrush)f.Background).Drawing).Children.OfType<GeometryDrawing>().Select(g=>g.Brush).OfType<RadialGradientBrush>().First();
        if(MotionKit.Active){
            var centers=fields.Select(f=>FirstGradient(f).Center).ToArray();Pump(900);
            Check(fields.All(f=>f.IsAnimating)&&fields.Select((f,i)=>(FirstGradient(f).Center-centers[i]).Length).All(d=>d>.002),"native gradient centers move continuously in all three cards");
        }
        bool previousMotion=MotionKit.Enabled;MotionKit.Enabled=false;foreach(var f in fields)f.Refresh();
        Check(fields.All(f=>!f.IsAnimating&&!FirstGradient(f).HasAnimatedProperties),"reduced motion stops diffuse flow clocks");
        MotionKit.Enabled=previousMotion;foreach(var f in fields)f.Refresh();
        Check(Descendants(realTimeline).OfType<GeneratedIcon>().Count(x=>x.Kind=="pin")==dateButtons.Length,"each timeline marker uses generated image");
        var pinSource=GeneratedIcon.Source("pin");Check(pinSource.PixelWidth==128&&pinSource.PixelHeight==384&&Math.Abs(pinSource.DpiX-300)<1,"high-resolution generated pin resource");
        Check(Descendants(page).OfType<GeneratedIcon>().Count()>=12,"overview uses image-generated UI glyphs");
        var visibleGlyphs=Descendants(page).OfType<GeneratedIcon>().Select(g=>g.Kind).ToHashSet();
        Check(new[]{"disk","shield","cache","archive","video","plus","chevron","pin"}.All(visibleGlyphs.Contains),"overview uses the matching artwork for all visible icon roles");
        var shadowLayers=Descendants(page).OfType<Border>().Where(x=>Equals(x.Tag,"CardDepth")).ToArray();
        Check(shadowLayers.Length>=12&&shadowLayers.All(x=>x.Effect is System.Windows.Media.Effects.DropShadowEffect&&!x.IsHitTestVisible&&x.Child==null),"each card has an isolated optical depth layer");
        Check(!Descendants(page).OfType<TextBlock>().Any(t=>{for(DependencyObject? x=t;x!=null;x=VisualTreeHelper.GetParent(x))if(x is UIElement u&&u.Effect!=null)return true;return false;}),"text is not rasterized through card depth effects");
        var pulse=Descendants(page).OfType<ScanPulse>().Single();
        Check(pulse.ActualWidth>70&&pulse.ActualHeight>=70&&ScanPulse.LaneCount==3,"scan card has three independently breathing lanes");
        Check(Math.Abs(ScanPulse.Breath(0,.5)-ScanPulse.Breath(1,.5))>.05&&ScanPulse.LaneBounds(0,.2,true,pulse.RenderSize).Bottom<ScanPulse.LaneBounds(1,.2,true,pulse.RenderSize).Top,"scan pulse has separated phase-offset lanes");
        var halo=Descendants(page).OfType<BreathingHalo>().FirstOrDefault();Check(halo!=null,"four-block breathing visual exists");
        Check(halo!.ActualWidth>140&&halo.ActualHeight>170&&BreathingHalo.BlockCount==4,"breathing visual uses four distinct blocks");
        var blockRects=Enumerable.Range(0,4).Select(i=>BreathingHalo.BlockBounds(i,.3,true,halo.RenderSize)).ToArray();
        Check(blockRects[0].Right<blockRects[1].Left&&blockRects[0].Bottom<blockRects[2].Top&&blockRects[2].Right<blockRects[3].Left,"blocks have distinct 2 by 2 positions and optical gaps");
        Check(Math.Abs(BreathingHalo.BlockBounds(0,0,true,halo.RenderSize).Width-BreathingHalo.BlockBounds(0,1.3,true,halo.RenderSize).Width)>3&&Math.Abs(BreathingHalo.Breath(0,.4)-BreathingHalo.Breath(1,.4))>.05,"blocks breathe with phase offsets");
        var liveDots=Descendants(page).OfType<DotMatrixDisplay>().First(d=>d.IsVisible);
        if(MotionKit.Active){
            // Keep the synthetic test surface away from the physical user's pointer to avoid real MouseLeave races.
            var probeDots=new DotMatrixDisplay();probeDots.SetValue("123",fg,false);
            var probeWindow=new Window{Width=250,Height=100,Content=probeDots,ShowActivated=false,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.Manual,Left=-10000,Top=-10000,WindowStyle=WindowStyle.None};
            probeWindow.Show();Pump(200);probeDots.SetFieldTarget(new Point(12,10));Pump(700);
            Console.WriteLine($"FIELD {probeDots.FieldStrength:F3} frames={probeDots.FieldFrames} active={probeDots.FieldAnimating}");
            Check(probeDots.FieldStrength>.75&&probeDots.FieldFrames>10&&probeDots.FieldAnimating,"actual dot field responds to pointer and compositor");
            probeDots.SetFieldTarget(null);Pump(900);
            Check(!probeDots.FieldAnimating&&probeDots.FieldStrength==0,"magnetic dots stop rendering after settling");
            probeWindow.Close();
        }
        if(MotionKit.Active){
            long count=halo.RenderedFrames;long scanFrames=pulse.RenderedFrames;var sw=System.Diagnostics.Stopwatch.StartNew();Pump(1100);sw.Stop();
            double fps=(halo.RenderedFrames-count)/sw.Elapsed.TotalSeconds;
            Console.WriteLine($"RENDER_CALLBACKS {fps:F1}/s TIER {RenderCapability.Tier>>16}");
            Check(halo.RenderedFrames-count>10,"blocks advance with continuous compositor rendering callbacks");Check(pulse.RenderedFrames-scanFrames>10,"scanner lanes advance at compositor cadence");
        }
        bool oldMotion=MotionKit.Enabled;MotionKit.Enabled=false;halo!.Refresh();pulse.Refresh();Check(!pulse.IsAnimating,"scan pulse stops in reduced motion");Check(!halo.IsAnimating,"four blocks stop when reduced motion is enabled");liveDots.SetFieldTarget(new Point(12,10));Check(!liveDots.FieldAnimating,"reduced motion disables magnetic displacement");MotionKit.Enabled=oldMotion;halo.Refresh();pulse.Refresh();Check(pulse.IsAnimating==MotionKit.Active,"scan pulse follows motion preference");Check(halo.IsAnimating==MotionKit.Active,"blocks follow motion preference");
        var settings=(Button)main!.FindName("SettingsButton");var menu=(Grid)main.FindName("QuickMenuLayer");
        settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(380);
        Check(menu.Visibility==Visibility.Visible&&menu.Children.Count==1,"clicked quick menu remains open after animation");
        Check(((Border)menu.Children[0]).RenderTransform is TranslateTransform,"menu translates without scaling text");
        var menuDepth=Descendants(menu).OfType<Border>().SingleOrDefault(b=>Equals(b.Tag,"MenuDepth"));
        Check(menuDepth?.Effect is System.Windows.Media.Effects.DropShadowEffect mshadow&&mshadow.BlurRadius>=24&&!menuDepth.IsHitTestVisible,"quick settings has independent blurred depth layer");
        var shadowWindow=main.OwnedWindows.OfType<Window>().SingleOrDefault(w=>w.Title=="轻语窗口阴影");
        Check(shadowWindow!=null&&shadowWindow.IsVisible&&shadowWindow.AllowsTransparency&&!shadowWindow.ShowInTaskbar&&!shadowWindow.ShowActivated,"owned nonactivating exterior shadow is present");
        var shwnd=new System.Windows.Interop.WindowInteropHelper(shadowWindow!).Handle;
        var ex=GetWindowLongPtr(shwnd,-20).ToInt64();
        Check((ex&0x08000020)==0x08000020,"shadow window is native click-through and nonactivating");
        var ring=(FrameworkElement)shadowWindow.Content;var ringBitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(ring.ActualWidth),(int)Math.Ceiling(ring.ActualHeight),96,96,PixelFormats.Pbgra32);
        ringBitmap.Render(ring);var pixel=new byte[4];byte AlphaAt(int x,int y){ringBitmap.CopyPixels(new Int32Rect(x,y,1,1),pixel,4,0);return pixel[3];}
        int centerX=ringBitmap.PixelWidth/2;int bottomY=ringBitmap.PixelHeight-34;
        Check(AlphaAt(centerX,ringBitmap.PixelHeight/2)==0&&AlphaAt(centerX,bottomY+9)>8,"window shadow has a transparent interior and rendered exterior alpha");
        var alphaStrip=Enumerable.Range(0,12).Select(y=>AlphaAt(centerX,bottomY+y)).ToArray();
        Console.WriteLine("SHADOW_EDGE "+string.Join(",",alphaStrip));
        Check(alphaStrip.All(a=>a>6),"bottom shadow starts flush at native rim, no exposed white gap");

        var quickKinds=Descendants(menu).OfType<GeneratedIcon>().Select(g=>g.Kind).ToHashSet();
        Check(new[]{"moon","motion","cache","settings","chevron"}.All(quickKinds.Contains),"quick settings contains all generated glyph roles");
        var quickSwitches=Descendants(menu).OfType<GlassSwitch>().ToArray();
        Check(quickSwitches.Length==3&&quickSwitches.Select(AutomationProperties.GetName).ToHashSet().SetEquals(new[]{"深色外观","减少动态效果","玻璃材质"}),"quick settings has three native toggle states rather than navigation arrows");
        foreach(var sw in quickSwitches){sw.ApplyTemplate();var track=(Border)sw.Template.FindName("SwitchTrack",sw);var thumb=(Border)sw.Template.FindName("ThumbDot",sw);Check(sw.ActualWidth==48&&sw.ActualHeight==26&&track.CornerRadius.TopLeft==13&&thumb.Width==20&&thumb.Height==20,"reference-size pill switch with circular thumb");}
        var tempSwitch=new GlassSwitch{IsChecked=false};tempSwitch.ApplyTemplate();tempSwitch.IsChecked=true;Pump(200);var tempThumb=(Border)tempSwitch.Template.FindName("ThumbDot",tempSwitch);Check(tempThumb.RenderTransform is TranslateTransform moved&&Math.Abs(moved.X-22)<.1,"pill switch moves exactly to the right end");
        // Send real HWND sizing messages and repeated native resizes to the isolated test
        // window. No desktop cursor injection and no user document modifications.
        var sizeBefore=new NativeRect();GetWindowRect(hwnd,out sizeBefore);
        int nativeWidth=sizeBefore.Right-sizeBefore.Left,nativeHeight=sizeBefore.Bottom-sizeBefore.Top;
        GetWindowRect(hwnd,out var sizingRect);IntPtr sizePtr=Marshal.AllocHGlobal(Marshal.SizeOf<NativeRect>());
        void SetNativeSize(int w,int h){
            var rect=new NativeRect{Left=sizeBefore.Left,Top=sizeBefore.Top,Right=sizeBefore.Left+w,Bottom=sizeBefore.Top+h};
            Marshal.StructureToPtr(rect,sizePtr,false);SendMessage(hwnd,0x0214,(IntPtr)8,sizePtr);
            if(!SetWindowPos(hwnd,IntPtr.Zero,sizeBefore.Left,sizeBefore.Top,w,h,0x0014))throw new InvalidOperationException("SetWindowPos failed");
            main.UpdateLayout();
        }
        double MeasureResize(){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            for(int step=0;step<24;step++){int d=step<12?step:24-step;SetNativeSize(nativeWidth+d*12,nativeHeight+d*6);Pump(1);}
            SetNativeSize(nativeWidth,nativeHeight);Pump(1);return watch.Elapsed.TotalMilliseconds;
        }
        typeof(MainWindow).GetMethod("HideQuickMenu",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(main,new object[]{true});Pump(100);
        // Match all native sizing messages in both modes; only remove the app's
        // own subclass temporarily for the baseline, not WindowChrome/WPF.
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var resizeHookField=typeof(MainWindow).GetField("roundedResize",flags)!;bool motionExpected=MotionKit.Active;
        var oldHook=(IDisposable)resizeHookField.GetValue(main)!;var hookType=oldHook.GetType();
        double baseline;
        oldHook.Dispose();
        try{
            SendMessage(hwnd,0x0231,IntPtr.Zero,IntPtr.Zero);Pump(100);
            baseline=MeasureResize();
        }finally{
            SendMessage(hwnd,0x0232,IntPtr.Zero,IntPtr.Zero);Pump(300);
            var begin=(Action)Delegate.CreateDelegate(typeof(Action),main,typeof(MainWindow).GetMethod("BeginLiveResize",flags)!);
            var end=(Action)Delegate.CreateDelegate(typeof(Action),main,typeof(MainWindow).GetMethod("EndLiveResize",flags,null,Type.EmptyTypes,null)!);
            resizeHookField.SetValue(main,Activator.CreateInstance(hookType,new object[]{main,begin,end}));
        }
        Console.WriteLine("RESIZE_RENDER_TIER "+(RenderCapability.Tier>>16));
        try{
            Marshal.StructureToPtr(sizingRect,sizePtr,false);
            SendMessage(hwnd,0x0231,IntPtr.Zero,IntPtr.Zero);SendMessage(hwnd,0x0214,(IntPtr)8,sizePtr);Pump(100);
            Check(MotionKit.LiveResize&&!IsWindowVisible(shwnd)&&!MotionKit.Active,"native sizing hides exterior HWND and prevents new animated layout passes");
            Check(Descendants(page).OfType<Border>().Where(b=>Equals(b.Tag,"CardDepth")).All(b=>b.Effect is System.Windows.Media.Effects.DropShadowEffect),"native sizing avoids invalidating existing card effect surfaces");
            Check(fields.All(f=>f.Background is DrawingBrush),"native sizing retains compositor gradient resources");
            var fast=MeasureResize();
            var result=$"RESIZE native 24-step baseline={baseline:F1}ms suspended={fast:F1}ms";
            Console.WriteLine(result);
            System.IO.File.WriteAllText(System.IO.Path.Combine(Environment.GetEnvironmentVariable("CLEARSPACE_TEST_ROOT")??System.IO.Path.GetTempPath(),"resize-benchmark-033.txt"),result);
            Check(GetWindowRect(hwnd,out var sized)&&sized.Right-sized.Left==nativeWidth&&sized.Bottom-sized.Top==nativeHeight,"repeated native resize correctly settles at final bounds");
        }finally{SendMessage(hwnd,0x0232,IntPtr.Zero,IntPtr.Zero);Marshal.FreeHGlobal(sizePtr);Pump(300);}
        Check(!MotionKit.LiveResize&&IsWindowVisible(shwnd)&&MotionKit.Active==motionExpected,"resize exit resumes selected motion and reattaches exterior shadow");
        Check(Descendants(page).OfType<Border>().Where(b=>Equals(b.Tag,"CardDepth")).All(b=>b.Effect is System.Windows.Media.Effects.DropShadowEffect),"card shadow effects are restored after resize");
        Check(fields.All(f=>f.Background is DrawingBrush)&&RenderOptions.GetBitmapScalingMode(main)==BitmapScalingMode.HighQuality,"resize exit retains original decorative brushes and high-quality sampling");
        var navButtons=nav.Children.OfType<Button>().ToArray();
        void Go(int i){navButtons[i].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(550);page=(StackPanel)main.FindName("Page");}
        void Capture(string label){
            if(Environment.GetEnvironmentVariable("CLEARSPACE_UI_CAPTURE")!="1")return;
            Pump(450);main.UpdateLayout();var canvas=(Grid)main.FindName("Canvas");
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(canvas.ActualWidth),(int)Math.Ceiling(canvas.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(canvas);
            var encoder=new System.Windows.Media.Imaging.JpegBitmapEncoder{QualityLevel=93};encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            var directory=System.IO.Path.Combine(Environment.GetEnvironmentVariable("CLEARSPACE_TEST_ROOT")??System.IO.Path.GetTempPath(),"ui-qa-033");System.IO.Directory.CreateDirectory(directory);
            using var stream=System.IO.File.Create(System.IO.Path.Combine(directory,label+".jpg"));encoder.Save(stream);
            Console.WriteLine("CAPTURE "+label);
        }
        bool HasTag(string tag)=>Descendants(page).OfType<FrameworkElement>().Any(f=>Equals(f.Tag,tag));
        int DepthCount()=>Descendants(page).OfType<Border>().Count(x=>Equals(x.Tag,"CardDepth"));
        void CheckPage(string label,int depth){Check(HasTag("PageIntro")&&DepthCount()>=depth,"shared cards, typography and depth in "+label);}
        // Inspect the real transition clocks rather than only the final state.
        var outgoing=(Grid)main.FindName("OutgoingPage");
        if(MotionKit.Active){
            var viewport=(Grid)main.FindName("PageViewport");
            var former=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(viewport.ActualWidth),(int)Math.Ceiling(viewport.ActualHeight),96,96,PixelFormats.Pbgra32);
            var timing=System.Diagnostics.Stopwatch.StartNew();former.Render(viewport);former.Freeze();timing.Stop();double snapshotMs=timing.Elapsed.TotalMilliseconds;
            var oldPage=page;timing.Restart();
            navButtons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));timing.Stop();double requestMs=timing.Elapsed.TotalMilliseconds;
            Console.WriteLine($"NAV_LATENCY old_sync_capture_ms={snapshotMs:F1} new_click_handler_ms={requestMs:F1}");
            Check(requestMs<100&&ReferenceEquals(main.FindName("Page"),oldPage)&&oldPage.Children.Count>0,"click schedules fast navigation without blanking current contents");
            bool staged=false,blurred=false,staggered=false;
            for(int sample=0;sample<7;sample++){
                Pump(24);page=(StackPanel)main.FindName("Page");var scroll=(ScrollViewer)main.FindName("PageScroll");
                if(!ReferenceEquals(page,oldPage)&&outgoing.Children.Count==1&&outgoing.Opacity>0&&page.Children.Count>0)staged=true;
                blurred|=outgoing.Effect is System.Windows.Media.Effects.BlurEffect bfx&&bfx.Radius>0;
                var cards=Descendants(page).OfType<FrameworkElement>().Where(MotionKit.GetCard).Where(e=>e.RenderTransform is TranslateTransform&&e.ActualHeight>0&&e.TranslatePoint(new Point(0,0),scroll).Y<scroll.ViewportHeight).ToArray();
                Console.WriteLine($"ENTRANCE {sample} cards={cards.Length} values={string.Join(",",cards.Select(c=>c.Opacity.ToString("F2")))}");
                staggered|=cards.Length>=2&&cards.Max(c=>c.Opacity)-cards.Min(c=>c.Opacity)>.015&&cards.Any(c=>c.Opacity>0&&c.Opacity<.99);
            }
            Check(staged&&blurred,"live outgoing surface remains visible and progressively blurs without synchronous bitmap capture");
            Check(staggered,"individual visible cards start at staggered times");
            navButtons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));navButtons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump(450);page=(StackPanel)main.FindName("Page");
            Check(outgoing.Visibility==Visibility.Collapsed&&outgoing.Children.Count==0&&HasTag("ScanScope"),"rapid navigation settles to last requested page and releases outgoing visual");
            Check(fields.All(f=>!f.IsAnimating),"leaving overview releases continuous color-field clocks");Check(!pulse.IsAnimating,"leaving overview releases scanner clock");
        }else Go(1);
        CheckPage("scan",5);
        var scanKinds=Descendants(page).OfType<GeneratedIcon>().Select(g=>g.Kind).ToHashSet();
        Check(new[]{"folder","search","close","disk","shield"}.All(scanKinds.Contains),"scan uses matching generated icon roles");
        Check(HasTag("ScanScope")&&HasTag("PageHero")&&Descendants(page).OfType<GlassSwitch>().Any(),"scan range cards and native switch controls");
        Check(HasTag("PageMessage"),"empty scan result has designed state");Capture("01-scan");
        // A bounded in-memory fixture covers populated result layouts without scanning/deleting user files.
        var rlow=new Rule("测试缓存",Risk.Low,"fixture","fixture");
        var rreview=new Rule("测试媒体",Risk.Review,"fixture","fixture");
        var protectedRule=new Rule("系统与程序",Risk.Protected,"fixture","fixture");
        var unknownRule=new Rule("未知用途",Risk.Unknown,"fixture","fixture");
        foreach(var (name,type) in new[]{("movie.mkv","视频与录像"),("music.flac","音频与音乐"),("pic.png","图片与照片"),("setup.exe","安装包"),("app.msi","安装包"),("game.7z","压缩包"),("archive.tar.gz","压缩包"),("archive.r01","压缩包"),("app.exe","应用程序"),("vm.vhdx","虚拟磁盘"),("doc.pdf","PDF 文档"),("model.gguf","AI 模型"),("project.psd","设计工程"),("book.epub","电子书"),("test.cs","源代码"),("table.xlsx","电子表格"),("mail.eml","电子邮件"),("x.log","日志")})
            Check(FileKinds.TypeOf(new Candidate(name,1,1,DateTime.UtcNow,protectedRule,new Identity(1,1,1,1)))==type,"classification independent from protected risk: "+name);
        Check(ReferenceEquals(FileTypeIcons.Get(".mp4","视频与录像"),FileTypeIcons.Get(".mp4","视频与录像")),"Windows association icon cache reuses image");
        var fixture=new ScanResult(DateTime.Now,false,7,0,28672,24576,4096,
            new[]{
                new Candidate(@"D:\test\cache.tmp",4096,4096,DateTime.UtcNow,rlow,new Identity(1,1,1,4096)),
                new Candidate(@"D:\test\video.mp4",4096,4096,DateTime.UtcNow,rreview,new Identity(1,2,1,4096)),
                new Candidate(@"D:\test\protected.sys",4096,4096,DateTime.UtcNow,protectedRule,new Identity(1,3,1,4096)),
                new Candidate(@"D:\test\unknown.bin",4096,null,DateTime.UtcNow,unknownRule,null),
                new Candidate(@"D:\test\shared.tmp",4096,4096,DateTime.UtcNow,rlow,new Identity(1,5,2,4096)),
                new Candidate(@"D:\test\archive.zip",4096,4096,DateTime.UtcNow,rreview,new Identity(1,6,1,4096)),
                new Candidate(@"D:\test\installer.msi",4096,4096,DateTime.UtcNow,rreview,new Identity(1,7,1,4096))
            },
            new[]{new FolderSize(@"D:\test",28672,24576,4096)});
        var sf=typeof(MainWindow).GetField("scan",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
        var render=typeof(MainWindow).GetMethod("Render",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.DeclaredOnly)!;
        sf.SetValue(main,fixture);render.Invoke(main,new object[]{1});Pump(500);
        var grid=Descendants(page).OfType<DataGrid>().First();
        var filter=Descendants(page).OfType<FilterPills>().First();
        var actionHost=(Border)main.FindName("ScanActionHost");
        Button ActionNamed(string name)=>Descendants(actionHost).OfType<Button>().Single(b=>AutomationProperties.GetName(b)==name);
        var allCurrent=ActionNamed("全选当前可清理文件");var clean=ActionNamed("清理所选");var allLow=ActionNamed("全选当前建议删除");var clear=ActionNamed("清除全部勾选");
        Check(grid.Items.Count==7&&filter.Selected==0&&!HasTag("ScanScope"),"completed scan prioritizes results instead of setup");
        Check(actionHost.IsVisible&&!clean.IsEnabled&&grid.Columns[0] is DataGridTemplateColumn,"fixed action bar starts safe with explicit checkbox column");
        filter.Select(1);Pump(380);Check(grid.Items.Count==2&&grid.Items.OfType<CandidateRow>().All(r=>r.Rule.Risk==Risk.Low),"risk capsule filters existing table without page rebuild");
        var lowRow=grid.Items.OfType<CandidateRow>().Single(r=>r.CanSelect);
        var sharedRow=grid.Items.OfType<CandidateRow>().Single(r=>!r.CanSelect);
        grid.ScrollIntoView(lowRow);grid.UpdateLayout();Pump(100);
        var lowCheck=Descendants(grid).OfType<CheckBox>().FirstOrDefault(c=>ReferenceEquals(c.DataContext,lowRow));
        var lockedCheck=Descendants(grid).OfType<CheckBox>().FirstOrDefault(c=>ReferenceEquals(c.DataContext,sharedRow));
        Check(lowCheck!=null&&lowCheck.IsEnabled&&lockedCheck!=null&&!lockedCheck.IsEnabled,"native row checkboxes reflect individual eligibility");
        var peer=new System.Windows.Automation.Peers.CheckBoxAutomationPeer(lowCheck!);
        ((System.Windows.Automation.Provider.IToggleProvider)peer).Toggle();Pump(100);
        Check(lowRow.IsChecked&&clean.IsEnabled,"real checkbox toggle adds file and enables cleanup");
        clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(80);
        allLow.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(80);
        Check(lowRow.IsChecked&&!sharedRow.IsChecked&&clean.IsEnabled,"select current low risk excludes shared files");
        sharedRow.IsChecked=true;Check(!sharedRow.IsChecked,"ineligible row rejects programmatic selection");
        grid.SelectedItem=lowRow;Pump(100);
        Check(Descendants(page).OfType<TextBlock>().Any(t=>t.Text=="分类证据"),"selected row displays file detail and evidence");
        filter.Select(2);Pump(200);var reviewRow=grid.Items.OfType<CandidateRow>().Single(r=>r.Name=="video.mp4");
        Check(!reviewRow.IsChecked&&clean.IsEnabled&&Descendants(actionHost).OfType<TextBlock>().Any(t=>t.Text.Contains("其他筛选")),"selection persists with explicit hidden-selection count and no review auto-selection");
        reviewRow.IsChecked=true;
        filter.Select(3);Pump(100);var protectedRow=grid.Items.OfType<CandidateRow>().Single();protectedRow.IsChecked=true;
        Check(!protectedRow.CanSelect&&!protectedRow.IsChecked,"protected file cannot be checked");
        filter.Select(4);Pump(100);var unknownRow=grid.Items.OfType<CandidateRow>().Single();unknownRow.IsChecked=true;
        Check(!unknownRow.CanSelect&&!unknownRow.IsChecked,"unmeasured unknown file cannot be checked");
        filter.Select(0);Pump(250);Check(grid.Items.Count==7,"all-risk filter restores complete list");
        var candidateSearch=Descendants(page).OfType<TextBox>().Single(t=>AutomationProperties.GetName(t)=="搜索文件名、路径或用途");
        candidateSearch.Text="video";Pump(100);Check(grid.Items.Count==1&&ReferenceEquals(grid.Items[0],reviewRow)&&reviewRow.IsChecked,"filename query retains independent checked state");
        candidateSearch.Text="";Pump(100);
        Check(grid.Columns.OfType<DataGridTextColumn>().Count(c=>Equals(c.Header,"大小"))==1&&!grid.Columns.Any(c=>Equals(c.Header,"逻辑大小")||Equals(c.Header,"实际占用")),"one simple size column");
        Check(lowRow.RiskLabel=="建议删除"&&reviewRow.RiskLabel=="人工确认"&&reviewRow.FileType=="视频与录像","risk labels and separate type are displayed");
        Check(Descendants(grid).OfType<Image>().Any(i=>i.Source!=null&&i.DataContext is CandidateRow),"visible file name rows contain native association images");
        Button TypeChip(string name)=>Descendants(page).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="快速筛选 "+name);
        Check(HasTag("FileTypeStrip"),"visible file type strip above the results");
        var categoryRegion=Descendants(page).OfType<Border>().Single(x=>Equals(x.Tag,"FileTypeRegion"));var wrap=Descendants(categoryRegion).OfType<WrapPanel>().Single(x=>Equals(x.Tag,"FileTypeStrip"));
        Check(categoryRegion.Padding.Left>=12&&wrap.Children.OfType<Button>().All(b=>b.Margin.Right>=9&&b.Margin.Bottom>=8),"file type group has independent space and wrapping chips");
        Capture("02f-file-type-group");
        TypeChip("视频与录像").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(100);
        Check(grid.Items.Count==1&&ReferenceEquals(grid.Items[0],reviewRow),"visible type chip filters without a popup");
        TypeChip("压缩包").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(100);
        Check(grid.Items.Count==2,"visible type chips support additive multi-select");
        TypeChip("全部类型").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(100);
        Check(grid.Items.Count==7&&reviewRow.IsChecked,"reset type strip preserves selection");
        var facetLayer=(Grid)main.FindName("CandidateFilterLayer");
        Button FilterNamed(string name)=>Descendants(page).OfType<Button>().Single(b=>AutomationProperties.GetName(b)==name);
        void FinishFacet(){Descendants(facetLayer).OfType<Button>().Single(b=>Equals(b.Content,"完成")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(120);}
        void SelectFacet(string name){var toggle=Descendants(facetLayer).OfType<CheckBox>().Single(c=>AutomationProperties.GetName(c)==name);toggle.IsChecked=true;Pump(100);}
        FilterNamed("筛选文件类型").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(300);
        Check(facetLayer.IsVisible&&Descendants(facetLayer).OfType<Border>().Any(b=>Equals(b.Tag,"CandidateFacetGlass")&&b.CornerRadius.TopLeft==25),"type filter is an in-window rounded glass surface");
        SelectFacet("文件类型 视频与录像");SelectFacet("文件类型 压缩包");
        Check(grid.Items.Count==2&&grid.Items.OfType<CandidateRow>().All(r=>r.FileType is "视频与录像" or "压缩包"),"multiple file types combine independent of risk");
        Capture("02a-type-facet");FinishFacet();
        clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));allCurrent.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(100);
        Check(grid.Items.OfType<CandidateRow>().All(r=>r.IsChecked)&&!lowRow.IsChecked,"select all current selected types includes manual-review candidates only in current filter");
        FilterNamed("筛选文件用途").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(250);
        SelectFacet("文件用途 测试媒体");Check(grid.Items.Count==2,"purpose filter intersects selected file types");
        Capture("02c-purpose-facet");FinishFacet();
        FilterNamed("筛选文件用途").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(200);
        Descendants(facetLayer).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="显示全部用途").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));FinishFacet();
        FilterNamed("筛选文件类型").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(200);
        Descendants(facetLayer).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="显示全部文件类型").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));FinishFacet();
        Check(grid.Items.Count==7,"clearing category facets restores all risk results");
        clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));var headerBox=(CheckBox)grid.Columns[0].Header;
        headerBox.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));Pump(100);
        Check(grid.Items.OfType<CandidateRow>().Count(r=>r.IsChecked)==4&&!protectedRow.IsChecked&&!unknownRow.IsChecked&&!sharedRow.IsChecked&&headerBox.IsChecked==true,"header select all includes manual confirmation and excludes all locked files");
        headerBox.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));Pump(100);
        Check(grid.Items.OfType<CandidateRow>().All(r=>!r.IsChecked)&&headerBox.IsChecked==false,"header select all toggles off current results");
        lowRow.IsChecked=true;reviewRow.IsChecked=true;
        Check(headerBox.IsChecked==null,"header has indeterminate state for partial selection");
        Check(grid.Columns.OfType<DataGridTextColumn>().All(c=>c.ElementStyle.Setters.OfType<Setter>().Any(s=>s.Property==TextBlock.FontWeightProperty&&Equals(s.Value,FontWeights.Normal))),"table cells explicitly use regular type weight");
        clean.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(400);
        var modal=(Grid)main.FindName("CleanupModalLayer");var backdrop=(Grid)main.FindName("AppBackdrop");
        Check(modal.IsVisible&&backdrop.Effect is System.Windows.Media.Effects.BlurEffect blur&&blur.Radius>=10&&!backdrop.IsEnabled&&!backdrop.IsHitTestVisible,"cleanup confirmation is an in-window modal with genuinely blurred, blocked backdrop");
        var confirm=Descendants(modal).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="确认移入回收站");
        var ack=Descendants(modal).OfType<CheckBox>().Single(c=>AutomationProperties.GetName(c)=="确认需复核文件用途");
        var plan=Descendants(modal).OfType<DataGrid>().Single();
        Check(plan.Items.Count==2&&plan.Items.OfType<CandidateRow>().Any(r=>r.Name=="cache.tmp")&&plan.Items.OfType<CandidateRow>().Any(r=>r.Name=="video.mp4")&&!confirm.IsEnabled,"preview lists all selected paths and blocks review without acknowledgment");
        ack.IsChecked=true;Check(confirm.IsEnabled,"manual review acknowledgment enables final confirmation");
        Capture("02e-cleanup-modal");
        Descendants(modal).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="取消清理").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(150);
        Check(!modal.IsVisible&&backdrop.Effect==null&&backdrop.IsEnabled&&lowRow.IsChecked&&reviewRow.IsChecked,"cancel preview restores backdrop and leaves scan and selection unchanged");
        Capture("02-scan-results");
        var beforeW=main.Width;var beforeH=main.Height;main.Width=1080;main.Height=660;Pump(300);
        ((ScrollViewer)main.FindName("PageScroll")).ScrollToEnd();Pump(100);
        Check(actionHost.IsVisible&&clean.IsVisible&&clean.ActualWidth>=120&&clean.TranslatePoint(new Point(0,clean.ActualHeight),main).Y<=main.ActualHeight,"cleanup remains visible after scrolling at minimum supported size");
        Capture("02b-scan-compact");
        FilterNamed("筛选文件类型").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(300);
        var popup=facetLayer.Children.OfType<Border>().Single();
        var popupBottom=popup.TranslatePoint(new Point(popup.ActualWidth,popup.ActualHeight),main);
        Check(popupBottom.X<=main.ActualWidth&&popupBottom.Y<=main.ActualHeight,"glass facet is clamped to compact window");
        Capture("02d-compact-facet");FinishFacet();main.Width=beforeW;main.Height=beforeH;Pump(250);
        clear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(!clean.IsEnabled&&!lowRow.IsChecked&&!reviewRow.IsChecked,"clear all checks across filters disables cleanup");
        Go(2);CheckPage("analysis",5);
        Check(Descendants(page).OfType<CapacityDotChart>().Any()&&Descendants(page).OfType<MeasurementTicks>().Any()&&HasTag("PageHero"),"analysis has native measured dot chart and ruler");
        Check(Descendants(page).OfType<TextBlock>().Any(t=>t.Text=="D:\\test"),"fixture folder appears in occupied-space ranking");Capture("03-analysis");
        sf.SetValue(main,null);render.Invoke(main,new object[]{2});Pump(400);Check(HasTag("PageMessage"),"analysis has non-fabricated empty state");Capture("04-analysis-empty");
        Go(3);CheckPage("software",4);
        var softwareGrid=Descendants(page).OfType<DataGrid>().First();
        for(int i=0;i<12&&softwareGrid.ItemsSource==null;i++)Pump(250);
        Check(softwareGrid.ItemsSource!=null,"software registry loaded asynchronously on UI dispatcher");
        softwareGrid.UpdateLayout();
        var headerPill=Descendants(softwareGrid).OfType<Border>().SingleOrDefault(b=>Equals(b.Tag,"TableHeaderPill"));
        Check(headerPill!=null&&headerPill.CornerRadius.TopLeft==13&&headerPill.ActualWidth>100&&headerPill.Background!=null,"software table has one continuous translucent rounded header");
        var headerCells=Descendants(softwareGrid).OfType<System.Windows.Controls.Primitives.DataGridColumnHeader>().ToArray();
        Check(headerCells.Length>=4&&headerCells.All(h=>h.Background==Brushes.Transparent||h.Background is SolidColorBrush b&&b.Color.A==0),"individual column headers do not paint white rectangular blocks");
        var searchBorder=Descendants(page).OfType<Border>().Single(b=>Equals(b.Tag,"SoftwareSearch"));var tableBorder=Descendants(page).OfType<Border>().Single(b=>Equals(b.Tag,"SoftwareTable"));
        Check(Math.Abs(searchBorder.TranslatePoint(new Point(searchBorder.ActualWidth,0),main).X-tableBorder.TranslatePoint(new Point(tableBorder.ActualWidth,0),main).X)<1.2,"software search and table are aligned on both columns");
        var filler=headerCells.FirstOrDefault(h=>h.Name=="PART_FillerColumnHeader");
        Check(filler!=null&&filler.Template.FindName("HoverWell",filler)==null,"header filler has no default native painting");
        var scrolls=Descendants(softwareGrid).OfType<System.Windows.Controls.Primitives.ScrollBar>().ToArray();
        Check(scrolls.Any(s=>s.Orientation==Orientation.Vertical&&s.Width==12)&&scrolls.Any(s=>s.Orientation==Orientation.Horizontal&&s.Height==12),"both orientations use consistent custom scrollbar sizing");
        var searchBox=Descendants(page).OfType<TextBox>().First(x=>AutomationProperties.GetName(x)=="搜索软件、发布者或路径");
        int installed=softwareGrid.Items.Count;searchBox.Text="__qingyu_fixture_no_match_3e2c9__";Pump(180);
        Check(softwareGrid.Items.Count==0,"software search uses live table filter");searchBox.Text="";Pump(180);Check(softwareGrid.Items.Count==installed,"software search clearing restores records");
        if(Environment.GetEnvironmentVariable("CLEARSPACE_UI_CAPTURE")=="1"){
            softwareGrid.ItemsSource=Enumerable.Range(1,20).Select(i=>new InstalledApp("示例应用 "+i,"2.0."+i,@"D:\Example\App"+i,"示例发布者")).ToArray();Capture("05-software");
        }
        Go(4);CheckPage("history",3);
        Check(Descendants(page).OfType<GeneratedIcon>().Any(g=>g.Kind=="clock")&&HasTag("PageHero"),"history uses actual accounting metrics and generated clock");Capture("06-history");
        var historyMethod=typeof(MainWindow).GetMethod("HistoryEntryTable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!;
        var historyFixture=new[]{new CleanupEntry(@"D:\Example\cache.tmp","已移入回收站","Windows Shell 回调确认"),new CleanupEntry(@"D:\Example\video.mp4","未完成","需要核实")};
        var historyTable=(Border)historyMethod.Invoke(main,new object[]{historyFixture})!;
        page.Children.Add(historyTable);Pump(180);
        var historyGrid=Descendants(historyTable).OfType<DataGrid>().Single();
        Check(historyGrid.Items.Count==2&&historyGrid.Columns.Count==4&&Equals(historyGrid.Tag,"HistoryEntryGrid")&&historyTable.CornerRadius.TopLeft==18,"history details use the same rounded readable table with separate status and path columns");
        if(Environment.GetEnvironmentVariable("CLEARSPACE_UI_CAPTURE")=="1"){
            var pageScroll=(ScrollViewer)main.FindName("PageScroll");pageScroll.ScrollToEnd();Pump(200);Capture("06b-history-table");
        }
        page.Children.Remove(historyTable);
        settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(400);
        var allSettings=Descendants(menu).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="全部设置");allSettings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(550);page=(StackPanel)main.FindName("Page");
        CheckPage("settings",5);
        Check(HasTag("AppearanceControls")&&HasTag("MaterialPreview")&&Descendants(page).OfType<GlassSwitch>().Count()==3,"settings has three native switches and live material preview");Capture("07-settings");
        var switches=Descendants(page).OfType<GlassSwitch>();foreach(var sw in switches){sw.ApplyTemplate();Check(sw.Template.FindName("ThumbDot",sw)!=null,"switch uses custom thumb template");}
        var oldWidth=main.Width;var oldHeight=main.Height;main.Width=1080;main.Height=660;Pump(350);
        Check(page.ActualWidth<=main.ActualWidth&&Descendants(page).OfType<GlassSwitch>().All(s=>s.ActualWidth>=36),"settings fits minimum supported window");
        foreach(int i in new[]{1,2,3,4}){Go(i);Check(page.ActualWidth<=main.ActualWidth&&HasTag("PageIntro"),"minimum supported width page "+i);}
        Go(0);Pump(350);
        var responsive=Descendants(page).OfType<Grid>().Single(g=>Equals(g.Tag,"ResponsiveOverview"));
        var bottomCards=Descendants(responsive).OfType<Border>().Where(MotionKit.GetCard).ToArray();
        Check(bottomCards.Length==7&&bottomCards.All(b=>b.ActualWidth>=180),"minimum window reflows seven cards into roomy independent rows");
        var controlButtons=Descendants(page).OfType<Button>().Where(b=>new[]{"打开智能扫描","查看清理建议","查看任务"}.Contains(AutomationProperties.GetName(b))).ToArray();
        Check(controlButtons.Single(b=>AutomationProperties.GetName(b)=="查看清理建议").Content is GeneratedIcon advice&&advice.Kind=="chevron","cleanup advice uses a forward arrow rather than a plus");
        Check(controlButtons.Length==3&&controlButtons.All(b=>b.ActualWidth>=31&&b.ActualHeight>=31&&System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(b)==null),"compact overview keeps full round action icons without clipping");
        var categoryLabels=Descendants(responsive).OfType<TextBlock>().Where(t=>t.Text=="等待实际扫描").ToArray();
        Check(categoryLabels.Length==3&&categoryLabels.All(t=>t.ActualWidth>=70&&t.TextTrimming==TextTrimming.None),"compact category captions retain complete text");
        Capture("08-home-compact");((ScrollViewer)main.FindName("PageScroll")).ScrollToEnd();Capture("09-home-compact-bottom");
        main.Width=oldWidth;main.Height=oldHeight;((ScrollViewer)main.FindName("PageScroll")).ScrollToTop();Pump(400);
        Check(bottomCards.All(b=>b.ActualWidth>=140)&&responsive.Children.Cast<UIElement>().All(c=>Grid.GetRow(c)<=1),"restoring wide window returns to asymmetric one-row dashboard");
        Capture("10-home-wide");
        settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(450);Capture("11-quick-menu");
        Go(1);Go(0);

        Console.WriteLine($"PASS {n} UI checks");return 0;
    }
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr hwnd,int index);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [StructLayout(LayoutKind.Sequential)] struct NativeRect{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out NativeRect rect);
    [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr hwnd,IntPtr rgn);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
    [DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr rgn,int x,int y);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    static void Pump(int ms){
        var frame=new DispatcherFrame();var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
    }
}
