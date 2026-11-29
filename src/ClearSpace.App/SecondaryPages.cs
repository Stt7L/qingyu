using ClearSpace.Core;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace ClearSpace.App;

/// <summary>Secondary pages share the overview's material, tiered typography, real-data visual primitives and navigation.</summary>
public partial class MainWindow {
    void Gap(double height=18)=>Add(new Border{Height=height,IsHitTestVisible=false});
    void Intro(string kicker,string title,string subtitle,string badge){
        var grid=Columns(1,.25);
        var k=Txt(kicker,12,false,true);
        var heading=T(title,40);heading.FontWeight=DesignTokens.Headline;
        TextOptions.SetTextFormattingMode(heading,TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(heading,TextRenderingMode.Grayscale);
        heading.Margin=new Thickness(0,1,0,2);heading.TextWrapping=TextWrapping.NoWrap;
        var caption=Sub(subtitle);caption.FontSize=13;
        Put(grid,V(k,heading,caption),0);
        var chip=Chip(badge,true);chip.HorizontalAlignment=HorizontalAlignment.Right;chip.VerticalAlignment=VerticalAlignment.Bottom;chip.Margin=new Thickness(0,0,0,2);Put(grid,chip,1);
        grid.Tag="PageIntro";Add(grid);Gap(18);
    }
    Grid PageRow(double[] weights,params UIElement[] elements){
        var g=Columns(weights);g.Tag="PageCardRow";
        for(int i=0;i<elements.Length;i++){if(elements[i] is FrameworkElement el)el.Margin=new Thickness(0,0,i<elements.Length-1?DesignTokens.Space:0,0);Put(g,elements[i],i);}
        return g;
    }
    void SectionHeader(string title,string subtitle="",UIElement? action=null){
        var g=Columns(1,.35);
        var stack=V(T(title,19,null,true));if(subtitle!="")stack.Children.Add(Sub(subtitle));
        Put(g,stack,0);if(action!=null){if(action is FrameworkElement e){e.HorizontalAlignment=HorizontalAlignment.Right;e.VerticalAlignment=VerticalAlignment.Center;}Put(g,action,1);}
        Add(g);Gap(9);
    }
    UIElement CardHeading(string label,string kind,Brush? foreground=null,bool strong=false){
        var ink=foreground??Token("Ink");var icon=ImageIcon(kind,strong?18:16,ink);icon.Margin=new Thickness(0,0,7,0);
        var text=T(label,strong?15:13);text.Foreground=ink;text.VerticalAlignment=VerticalAlignment.Center;text.TextWrapping=TextWrapping.NoWrap;
        return H(icon,text);
    }
    Button IconButton(string label,string glyph,Action action,bool primary=false){
        var b=Btn(label,action,primary);ButtonGlyph(b,label,glyph,primary);b.MinHeight=36;b.Padding=new Thickness(13,8,13,8);return b;
    }
    Button ArrowButton(string label,Action action,bool primary=false){
        var b=Btn(label,action,primary);var fg=Token(primary?"AccentInk":"Ink");
        var t=T(label,13);t.Foreground=fg;t.VerticalAlignment=VerticalAlignment.Center;
        var mark=ImageIcon("chevron",10,fg);mark.Margin=new Thickness(7,0,0,0);b.Content=H(t,mark);
        b.Padding=new Thickness(15,9,15,9);b.MinHeight=36;AutomationProperties.SetName(b,label);return b;
    }
    Border Metric(string label,string kind,(string Digits,string Unit) value,string foot,string? badge=null,double height=136){
        var grid=Rows(28,-1,20);var header=Columns(1,.42);Put(header,CardHeading(label,kind),0);
        if(badge!=null){var tag=Chip(badge,badge=="已测"||badge=="可用");tag.HorizontalAlignment=HorizontalAlignment.Right;Put(header,tag,1);}
        Row(grid,header,0);var dots=new DotValue(6,34,Token("Ink"),false,11.5);dots.Set(value,Token("Ink"),motion);dots.Root.VerticalAlignment=VerticalAlignment.Center;Row(grid,dots.Root,1);
        var detail=Txt(foot,12,false,true);detail.ToolTip=foot;Row(grid,detail,2);
        var shell=PanelGlass(grid,15,DesignTokens.MiniRadius);shell.Height=height;shell.Tag="PageMetric";return shell;
    }
    Border HeroMetric(string label,string kind,(string Digits,string Unit) value,string detail,string footer,bool green,FrameworkElement? chart=null,double height=190){
        var body=Rows(30,-1,22,21,chart==null?0:28);var ink=Token("HeroInk");
        var head=CardHeading(label,kind,ink);if(head is FrameworkElement header)header.HorizontalAlignment=HorizontalAlignment.Center;
        Row(body,head,0);var dots=new DotValue(7,45,ink,true,12);dots.Set(value,ink,motion);Row(body,dots.Root,1);
        var d=Txt(detail,13);d.Foreground=ink;d.HorizontalAlignment=HorizontalAlignment.Center;d.ToolTip=detail;Row(body,d,2);
        var f=Txt(footer,12);f.Foreground=ink;f.HorizontalAlignment=HorizontalAlignment.Center;f.ToolTip=footer;Row(body,f,3);
        if(chart!=null)Row(body,chart,4);
        var shell=PanelGlass(body,16,DesignTokens.HeroRadius,DesignTokens.Hero(green,dark,glass),true);shell.Height=height;shell.Tag="PageHero";return shell;
    }
    Grid WithArt(UIElement foreground,string key,double size=145,double opacity=.13){
        var g=new Grid{ClipToBounds=true};
        var art=Artwork(key,size,size);art.Opacity=opacity;art.HorizontalAlignment=HorizontalAlignment.Right;art.VerticalAlignment=VerticalAlignment.Center;art.Margin=new Thickness(0,0,5,0);
        g.Children.Add(art);g.Children.Add(foreground);return g;
    }
    Border MessageCard(string title,string description,string icon,string art,Button? action=null,double height=164){
        var left=Rows(26,-1,action==null?0:36);Row(left,CardHeading("当前状态",icon),0);
        var t=T(title,25);t.FontWeight=DesignTokens.Headline;t.Margin=new Thickness(0,0,0,5);
        var desc=Sub(description);desc.FontSize=13;desc.MaxWidth=500;desc.HorizontalAlignment=HorizontalAlignment.Left;
        var middle=V(t,desc);middle.VerticalAlignment=VerticalAlignment.Center;middle.Margin=new Thickness(0,0,22,0);Row(left,middle,1);
        if(action!=null){action.HorizontalAlignment=HorizontalAlignment.Left;Row(left,action,2);}
        var card=PanelGlass(WithArt(left,art,145,.145),17,DesignTokens.HeroRadius,Token("Surface"),true);card.Height=height;card.Tag="PageMessage";return card;
    }
    static (string Digits,string Unit) Percent(double? value)=>value.HasValue?((value.Value*100).ToString("0",CultureInfo.InvariantCulture),"%"):("--","");
    Border Meter(double ratio,Brush? tone=null,double height=5){
        var track=new Grid{Height=height};track.Children.Add(new Border{Background=Token("ChartTrack"),CornerRadius=new CornerRadius(height/2)});
        var fill=new Border{Background=tone??Token("ChartActive"),CornerRadius=new CornerRadius(height/2),HorizontalAlignment=HorizontalAlignment.Left,Width=0};track.Children.Add(fill);
        track.SizeChanged+=(_,_)=>{double w=Math.Max(0,track.ActualWidth*Math.Clamp(ratio,0,1));MotionKit.TweenElement(fill,FrameworkElement.WidthProperty,w,360);};
        return new Border{Child=track};
    }
    FrameworkElement DriveTile(DriveSnapshot drive){
        var label=drive.Name.TrimEnd('\\')+" 盘";
        var checkedBox=new GlassSwitch{IsChecked=roots.Contains(drive.Name,StringComparer.OrdinalIgnoreCase),IsEnabled=scanning==null&&cleaning==null,HorizontalAlignment=HorizontalAlignment.Right};
        AutomationProperties.SetName(checkedBox,"扫描 "+label);
        checkedBox.Checked+=(_,_)=>{if(!roots.Contains(drive.Name,StringComparer.OrdinalIgnoreCase))roots.Add(drive.Name);};
        checkedBox.Unchecked+=(_,_)=>roots.RemoveAll(r=>r.Equals(drive.Name,StringComparison.OrdinalIgnoreCase));
        var head=Columns(1,.32);Put(head,CardHeading(label,"disk"),0);Put(head,checkedBox,1);
        var free=Txt(CapacitySummary(drive.Free,drive.Capacity)+" 可用",12,true,true);free.Margin=new Thickness(0,8,0,7);free.ToolTip=drive.Label;
        var body=V(head,free,Meter(drive.Capacity>0?1-(double)drive.Free/drive.Capacity:0));
        return new Border{Background=Token("InsetSurface"),CornerRadius=new CornerRadius(17),BorderBrush=Token("Outline"),BorderThickness=new Thickness(.8),Padding=new Thickness(12,10,12,11),Margin=new Thickness(0,0,10,8),Child=body};
    }
    void ScanPage(){
        bool ready=scan!=null&&scanning==null&&cleaning==null&&!scanSetupOpen;
        Intro("磁盘与空间  /  SCAN","智能扫描",ready?"筛选候选、勾选文件，然后预览并确认清理。":"先发现占用，再核实用途与清理风险。",ready?(scan!.Incomplete?"部分结果":"待清理"):scanning!=null?"扫描中":cleaning!=null?"正在复核":"本地只读");
        if(ready){
            ScanMetrics(scan,120);Gap(14);
            SectionHeader("扫描结果",$"候选 {scan!.Candidates.Length:N0} 项 · 每种风险最多 1000 项",IconButton("重新扫描","search",()=>{scanSetupOpen=true;Render(1);}));
            RenderCandidatePanel(scan);return;
        }
        var scope=Rows(31,-1,24,42);Row(scope,CardHeading("扫描范围","folder",strong:true),0);
        var drivesGrid=new UniformGrid{Columns=Math.Max(1,Math.Min(3,drives.Length)),Margin=new Thickness(0,5,-10,0)};
        foreach(var d in drives)drivesGrid.Children.Add(DriveTile(d));
        if(drives.Length==0)drivesGrid.Children.Add(Sub("未发现可用的本地磁盘，可选择目录。"));
        Row(scope,new ScrollViewer{Content=drivesGrid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},1);
        var custom=roots.Where(r=>!drives.Any(d=>d.Name.Equals(r,StringComparison.OrdinalIgnoreCase))).ToArray();
        var scopeInfo=Txt(custom.Length>0?"自选目录："+string.Join("；",custom):"快速扫描常见缓存与下载目录；深度扫描选中磁盘。",12,false,true);scopeInfo.ToolTip=scopeInfo.Text;Row(scope,scopeInfo,2);
        var browse=IconButton("选择目录","folder",()=>{var picker=new Microsoft.Win32.OpenFolderDialog{Title="选择只读扫描目录",Multiselect=false};if(picker.ShowDialog(this)==true){roots.Clear();roots.Add(picker.FolderName);Render(1);}});
        var fast=IconButton("快速扫描","search",()=>BeginScan(false),true);
        var deep=IconButton("深度扫描","chart",()=>BeginScan(true));
        browse.IsEnabled=fast.IsEnabled=deep.IsEnabled=scanning==null&&cleaning==null;
        var scopeButtons=H(fast,deep,browse);
        if(scan!=null&&scanning==null&&cleaning==null)scopeButtons.Children.Add(ArrowButton("查看扫描结果",()=>{scanSetupOpen=false;Render(1);}));
        scopeButtons.VerticalAlignment=VerticalAlignment.Bottom;Row(scope,scopeButtons,3);
        var scopeCard=PanelGlass(scope,18,DesignTokens.HeroRadius,Token("Surface"),true);scopeCard.Height=220;scopeCard.Tag="ScanScope";

        var status=Rows(30,-1,20,40);var ink=Token("HeroInk");Row(status,CardHeading("扫描状态","shield",ink),0);
        var statusTitle=T(cleaning!=null?"正在复核":scanning!=null?"扫描中":scan==null?"准备就绪":scan.Incomplete?"部分结果":"扫描完成",29);statusTitle.FontWeight=DesignTokens.Headline;statusTitle.Foreground=ink;
        scanProgress=Txt(scanning!=null?"正在枚举文件…":scan==null?"选择扫描范围，开始检查":$"扫描 {scan.Files:N0} 个文件 · 跳过 {scan.Skipped:N0} 项",12);scanProgress.Foreground=ink;scanProgress.ToolTip=scanProgress.Text;scanProgress.Margin=new Thickness(0,4,0,0);
        var stateStack=V(statusTitle,scanProgress);stateStack.VerticalAlignment=VerticalAlignment.Center;stateStack.Margin=new Thickness(0,0,18,0);Row(status,stateStack,1);
        operationLabel=Txt(operationStatus,12);operationLabel.Foreground=ink;operationLabel.ToolTip=operationStatus;operationLabel.Opacity=.86;Row(status,operationLabel,2);
        var cancel=IconButton(cleaning!=null?"停止清理":"取消扫描","close",()=>{if(cleaning!=null)cleaning.Cancel();else scanning?.Cancel();});cancel.IsEnabled=scanning!=null||cleaning!=null;
        cancel.Margin=new Thickness(0);cancel.HorizontalAlignment=HorizontalAlignment.Right;
        var footer=Columns(1,.75);
        if(scanning!=null||cleaning!=null){var progress=new ProgressBar{Height=5,IsIndeterminate=true,Foreground=ink,Background=Token("HeroTrack"),BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center};Put(footer,progress,0);}
        else {var quiet=Txt("只读检查",12);quiet.Foreground=ink;quiet.VerticalAlignment=VerticalAlignment.Center;Put(footer,quiet,0);}
        Put(footer,cancel,1);Row(status,footer,3);
        var scanArt=WithArt(status,"shield-inward",138,.13);
        var statusCard=PanelGlass(scanArt,18,DesignTokens.HeroRadius,DesignTokens.Hero(true,dark,glass),true);statusCard.Height=220;statusCard.Tag="PageHero";
        Add(PageRow(new[]{1.62,1.0},scopeCard,statusCard));Gap();
        ScanMetrics(scanning==null&&cleaning==null?scan:null);Gap();
        if(scan==null&&scanning==null&&cleaning==null){SectionHeader("扫描结果","按用途与风险分组");Add(MessageCard("等待首次扫描","完成扫描后，筛选并勾选准备清理的文件。","search","disk",null,144));Gap(12);}
    }
    void ScanMetrics(ScanResult? result,double height=136){
        var low=result?.Candidates.Where(c=>c.Rule.Risk==Risk.Low&&c.CanRecycle).Sum(c=>c.Allocated??0);
        var review=result?.Candidates.Where(c=>c.Rule.Risk==Risk.Review&&c.CanRecycle).Sum(c=>c.Allocated??0);
        string measured=result==null?"待扫描":"已测";
        Add(PageRow(new[]{1.0,1,1,1},
            Metric("扫描文件","search",CountValue(result?.Files),result==null?"等待检查":$"{result.Files:N0} 个文件",measured,height),
            Metric("建议删除","cache",DisplayValue(low),result==null?"等待测量":"可勾选清理",measured,height),
            Metric("人工确认","shield",DisplayValue(review),result==null?"等待测量":"需要人工复核",measured,height),
            Metric("跳过项目","file",CountValue(result?.Skipped),result==null?"等待检查":"受保护 / 不可读取等",measured,height)));
    }
    void RenderCandidatePanel(ScanResult result){
        var board=GetSelection(result);
        var filter=new FilterPills(categories,Math.Max(0,Array.IndexOf(categories,candidateFilter)));
        purposeFilters.IntersectWith(board.Rows.Select(r=>r.Rule.Category));typeFilters.IntersectWith(board.Rows.Select(r=>r.FileType));
        var typeButton=ArrowButton("文件类型",()=>{});var purposeButton=ArrowButton("全部用途",()=>{});
        foreach(var button in new[]{typeButton,purposeButton}){button.Margin=new Thickness(0,0,8,0);button.MaxWidth=150;button.MinHeight=36;button.Padding=new Thickness(12,8,12,8);}
        AutomationProperties.SetName(typeButton,"筛选文件类型");AutomationProperties.SetName(purposeButton,"筛选文件用途");
        var search=new TextBox{Style=(Style)FindResource("GlassSearchStyle"),Text=candidateQuery,FontSize=13,MaxLength=256};
        AutomationProperties.SetName(search,"搜索文件名、路径或用途");
        var searchIcon=ImageIcon("search",16,Token("Muted"));searchIcon.Margin=new Thickness(5,0,5,0);
        var searchRow=new Grid();searchRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});searchRow.ColumnDefinitions.Add(new ColumnDefinition());Put(searchRow,searchIcon,0);Put(searchRow,search,1);
        var placeholder=Txt("搜索名称、路径、类型",12,false,true);placeholder.Margin=new Thickness(7,0,0,0);placeholder.VerticalAlignment=VerticalAlignment.Center;placeholder.IsHitTestVisible=false;placeholder.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Put(searchRow,placeholder,1);
        var searchShell=new Border{Background=Token("InsetSurface"),CornerRadius=new CornerRadius(18),Padding=new Thickness(8,2,9,2),BorderBrush=Token("Outline"),BorderThickness=new Thickness(.8),Child=searchRow};
        var filterRow=new Grid();
        filterRow.ColumnDefinitions.Add(new ColumnDefinition());filterRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});filterRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});filterRow.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(220)});
        filter.VerticalAlignment=VerticalAlignment.Center;purposeButton.VerticalAlignment=VerticalAlignment.Center;purposeButton.MinHeight=38;searchShell.Height=40;searchShell.VerticalAlignment=VerticalAlignment.Center;
        Put(filterRow,filter,0);Put(filterRow,purposeButton,2);Put(filterRow,searchShell,3);Add(filterRow);Gap(16);
        var typeChips=new WrapPanel{Orientation=Orientation.Horizontal,Tag="FileTypeStrip"};
        var typeScroll=new ScrollViewer{Content=typeChips,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=94,Focusable=false};
        var typeHead=new Grid();typeHead.ColumnDefinitions.Add(new ColumnDefinition());typeHead.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var stripLabel=H(T("文件类型",14,null,true),Sub(" · 可多选"));stripLabel.VerticalAlignment=VerticalAlignment.Center;
        typeButton.MinHeight=30;typeButton.Padding=new Thickness(11,5,11,5);typeButton.Margin=new Thickness(0);typeButton.VerticalAlignment=VerticalAlignment.Center;
        Put(typeHead,stripLabel,0);Put(typeHead,typeButton,1);
        var typeBody=V(typeHead,new Border{Height=8},typeScroll);
        var typeRegion=new Border{Tag="FileTypeRegion",Background=Token("Surface"),BorderBrush=Token("Outline"),BorderThickness=new Thickness(.7),CornerRadius=new CornerRadius(20),Padding=new Thickness(14,10,12,10),Child=typeBody};
        Add(typeRegion);Gap(16);
        var grid=new DataGrid{Height=316,SelectionUnit=DataGridSelectionUnit.FullRow,SelectionMode=DataGridSelectionMode.Single};
        var check=new FrameworkElementFactory(typeof(CheckBox));check.SetValue(FrameworkElement.StyleProperty,FindResource("CandidateCheckStyle"));check.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);check.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        check.SetBinding(ToggleButton.IsCheckedProperty,new Binding("IsChecked"){Mode=BindingMode.TwoWay,UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
        check.SetBinding(UIElement.IsEnabledProperty,new Binding("CanSelect"));check.SetBinding(FrameworkElement.ToolTipProperty,new Binding("SelectHint"));check.SetValue(ToolTipService.ShowOnDisabledProperty,true);
        check.SetBinding(AutomationProperties.NameProperty,new Binding("Name"){StringFormat="勾选 {0}"});
        var headerCheck=new CheckBox{Style=(Style)FindResource("CandidateCheckStyle"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,ToolTip="全选或取消当前筛选中的可清理文件"};
        AutomationProperties.SetName(headerCheck,"全选当前筛选");
        grid.Columns.Add(new DataGridTemplateColumn{Header=headerCheck,Width=54,CanUserSort=false,CellTemplate=new DataTemplate{VisualTree=check}});
        var fileCell=new FrameworkElementFactory(typeof(DockPanel));fileCell.SetValue(DockPanel.LastChildFillProperty,true);
        var fileIcon=new FrameworkElementFactory(typeof(Image));fileIcon.SetValue(DockPanel.DockProperty,Dock.Left);fileIcon.SetValue(FrameworkElement.WidthProperty,24.0);fileIcon.SetValue(FrameworkElement.HeightProperty,24.0);fileIcon.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,8,0));fileIcon.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);fileIcon.SetValue(RenderOptions.BitmapScalingModeProperty,BitmapScalingMode.HighQuality);fileIcon.SetBinding(Image.SourceProperty,new Binding("FileIcon"));fileCell.AppendChild(fileIcon);
        var fileName=new FrameworkElementFactory(typeof(TextBlock));fileName.SetValue(FrameworkElement.StyleProperty,GridTextStyle());fileName.SetBinding(TextBlock.TextProperty,new Binding("Name"));fileName.SetBinding(FrameworkElement.ToolTipProperty,new Binding("Path"));fileCell.AppendChild(fileName);
        grid.Columns.Add(new DataGridTemplateColumn{Header="文件名",SortMemberPath="Name",Width=new DataGridLength(2.2,DataGridLengthUnitType.Star),CellTemplate=new DataTemplate{VisualTree=fileCell}});
        GridCol(grid,"文件类型","FileType",1.12);GridCol(grid,"用途","Rule.Category",1.55);RiskCol(grid);
        var sizeStyle=GridTextStyle();sizeStyle.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding("SizeHint")));
        grid.Columns.Add(new DataGridTextColumn{Header="大小",Binding=new Binding("SizeText"),SortMemberPath="SortSize",Width=new DataGridLength(1.0,DataGridLengthUnitType.Star),ElementStyle=sizeStyle});
        GridCol(grid,"修改时间","ModifiedText",1.0,"ModifiedUtc");
        // Give localized status/date columns room at the minimum window width.
        grid.Columns[1].MinWidth=145;grid.Columns[2].MinWidth=99;grid.Columns[3].MinWidth=94;
        grid.Columns[4].MinWidth=83;grid.Columns[5].MinWidth=93;grid.Columns[6].MinWidth=108;
        var detail=V();var detailsScroll=new ScrollViewer{Content=detail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        void Describe(Candidate? c){
            detail.Children.Clear();
            if(c==null){detail.Children.Add(T("选中候选",22));detail.Children.Add(Sub("点击文件行查看路径、证据和清理影响。"));return;}
            var name=T(c.Name,20);name.FontWeight=DesignTokens.Emphasis;name.TextWrapping=TextWrapping.Wrap;name.Margin=new Thickness(0,0,0,8);detail.Children.Add(name);
            var r=Chip(c.RiskLabel,c.Rule.Risk==Risk.Low);r.Margin=new Thickness(0,0,0,8);detail.Children.Add(r);
            var kind=FileKinds.TypeOf(c);
            var fileKindRow=H(new Image{Source=FileTypeIcons.Get(System.IO.Path.GetExtension(c.Path),kind),Width=24,Height=24,Margin=new Thickness(0,0,8,0)},Txt(kind,13));fileKindRow.Margin=new Thickness(0,0,0,9);detail.Children.Add(fileKindRow);
            var size=T(c.Allocated.HasValue?c.AllocatedText:c.LogicalText,25);size.FontWeight=DesignTokens.Headline;detail.Children.Add(size);
            detail.Children.Add(Sub(c.Allocated.HasValue?"磁盘占用 · 文件大小 "+c.LogicalText:"文件大小 · 磁盘占用未测量"));
            detail.Children.Add(Sub(c.CanRecycle?(c.Rule.Risk==Risk.Review?"需手动勾选并确认用途":"可加入清理计划"):"此文件不可清理"));
            foreach(var pair in new[]{("完整路径",c.Path),("文件用途",c.Rule.Category),("分类证据",c.Rule.Evidence),("操作影响",c.Rule.Impact)}){
                var h=Txt(pair.Item1,12,true,true);h.Margin=new Thickness(0,12,0,4);detail.Children.Add(h);
                var body=T(pair.Item2,13);body.TextWrapping=TextWrapping.Wrap;detail.Children.Add(body);
            }
        }
        Describe(null);
        var locate=IconButton("定位文件","folder",()=>{if(grid.SelectedItem is CandidateRow r)try{Process.Start("explorer.exe","/select,\""+r.Path+"\"");}catch(Exception e){MessageBox.Show(this,e.Message);}});locate.IsEnabled=false;locate.HorizontalAlignment=HorizontalAlignment.Left;
        grid.SelectionChanged+=(_,_)=>{Describe((grid.SelectedItem as CandidateRow)?.Item);locate.IsEnabled=grid.SelectedItem is CandidateRow;};
        var count=Txt("",12,false,true);count.Margin=new Thickness(8,0,0,7);
        var tableCard=PanelGlass(V(count,grid),12,DesignTokens.Radius);
        var detailGrid=Rows(32,-1,38);Row(detailGrid,CardHeading("候选详情","file",strong:true),0);Row(detailGrid,detailsScroll,1);Row(detailGrid,locate,2);
        var detailCard=PanelGlass(detailGrid,18,DesignTokens.Radius);detailCard.Height=365;
        var tableRow=PageRow(new[]{2.65,1.0},tableCard,detailCard);Add(tableRow);Gap(6);
        var resultScroll=PageScroll;var resultPage=Page;
        void FitTable(){
            if(!tableRow.IsLoaded||resultScroll.ViewportHeight<1)return;
            double top=tableRow.TranslatePoint(new Point(),resultPage).Y;
            double height=Math.Clamp(resultScroll.ViewportHeight-top-56,252,700);
            if(Math.Abs(grid.Height-height)>.9){grid.Height=height;detailCard.Height=height+49;}
        }
        ScrollChangedEventHandler viewportChanged=(_,e)=>{if(Math.Abs(e.ViewportHeightChange)>.5)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(FitTable));};
        resultScroll.ScrollChanged+=viewportChanged;
        tableRow.Loaded+=(_,_)=>Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(FitTable));
        tableRow.Unloaded+=(_,_)=>resultScroll.ScrollChanged-=viewportChanged;
        CandidateRow[] visible=Array.Empty<CandidateRow>();
        var selectionLabel=T("已勾选 0 项",18,null,true);var selectionHint=Txt("请勾选准备清理的文件",12,false,true);
        var allLow=IconButton("全选建议删除","shield",()=>board.SetLowRisk(visible));AutomationProperties.SetName(allLow,"全选当前建议删除");
        void ToggleVisible(){var eligible=visible.Where(r=>r.CanSelect).ToArray();if(eligible.Length>0)board.SetVisible(eligible,!eligible.All(r=>r.IsChecked));}
        var allVisible=Btn("全选当前",ToggleVisible);AutomationProperties.SetName(allVisible,"全选当前可清理文件");
        headerCheck.Click+=(_,_)=>ToggleVisible();
        grid.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.A&&System.Windows.Input.Keyboard.Modifiers==System.Windows.Input.ModifierKeys.Control){board.SetVisible(visible);e.Handled=true;}};
        var clear=Btn("清空勾选",board.Clear);AutomationProperties.SetName(clear,"清除全部勾选");
        var clean=ArrowButton("清理所选",()=>Plan(board.Checked),true);
        clean.Margin=new Thickness(0);clean.MinWidth=120;clean.MinHeight=42;
        var actionRow=new Grid();actionRow.ColumnDefinitions.Add(new ColumnDefinition());actionRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var summary=V(selectionLabel,selectionHint);summary.VerticalAlignment=VerticalAlignment.Center;summary.Margin=new Thickness(0,0,12,0);Put(actionRow,summary,0);
        var actionButtons=H(allLow,allVisible,clear,clean);actionButtons.VerticalAlignment=VerticalAlignment.Center;Put(actionRow,actionButtons,1);
        var bar=PanelGlass(actionRow,15,DesignTokens.Radius,Token("Surface"),true);bar.Tag="ScanActionBar";
        ScanActionHost.Child=bar;ScanActionHost.Visibility=Visibility.Visible;
        void UpdateSelection(){
            var selected=board.Checked;int hidden=selected.Length-visible.Count(r=>r.IsChecked);int review=selected.Count(r=>r.Rule.Risk==Risk.Review);
            selectionLabel.Text=$"已勾选 {selected.Length:N0} 项 · {Size(selected.Sum(c=>c.Allocated??0))}";
            var eligible=visible.Where(r=>r.CanSelect).ToArray();int chosen=eligible.Count(r=>r.IsChecked);
            headerCheck.IsEnabled=eligible.Length>0;headerCheck.IsChecked=chosen==0?false:chosen==eligible.Length?true:null;
            allVisible.IsEnabled=eligible.Length>0;allVisible.Content=eligible.Length>0&&chosen==eligible.Length?"取消当前":"全选当前";
            selectionHint.Text=selected.Length==0?"可全选当前结果 · 保护及未知文件不可勾选":$"人工确认 {review:N0} 项"+(hidden>0?$" · 另有 {hidden:N0} 项在其他筛选（仍将纳入预览）":" · 清理前预览并复核");
            clean.IsEnabled=selected.Length>0;clear.IsEnabled=selected.Length>0;allLow.IsEnabled=visible.Any(r=>r.CanSelect&&r.Rule.Risk==Risk.Low&&!r.IsChecked);
        }
        bool InRisk(CandidateRow r)=>candidateFilter=="全部"||r.RiskLabel==candidateFilter;
        bool InSearch(CandidateRow r){var q=candidateQuery.Trim();return q.Length==0||r.Path.Contains(q,StringComparison.OrdinalIgnoreCase)||r.Rule.Category.Contains(q,StringComparison.OrdinalIgnoreCase)||r.FileType.Contains(q,StringComparison.OrdinalIgnoreCase);}
        bool InType(CandidateRow r)=>typeFilters.Count==0||typeFilters.Contains(r.FileType);
        bool InPurpose(CandidateRow r)=>purposeFilters.Count==0||purposeFilters.Contains(r.Rule.Category);
        string FilterLabel(string all,HashSet<string> values)=>values.Count==0?all:values.Count==1?values.First():$"已选 {values.Count} 类";
        void Apply(){
            visible=board.Rows.Where(r=>InRisk(r)&&InSearch(r)&&InType(r)&&InPurpose(r)).ToArray();
            grid.ItemsSource=visible;count.Text=$"显示 {visible.Length:N0} 项 · 可勾选 {visible.Count(r=>r.CanSelect):N0} 项";UpdateSelection();
            string Compact(string value)=>value.Length>8?value[..7]+"…":value;
            typeButton.Content=ArrowLabel(typeFilters.Count==0?"完整分类":$"已选 {typeFilters.Count} 类",12);purposeButton.Content=ArrowLabel(Compact(FilterLabel("全部用途",purposeFilters)),12);
            typeButton.ToolTip=typeFilters.Count==0?"按文件类型筛选":string.Join("、",typeFilters);
            purposeButton.ToolTip=purposeFilters.Count==0?"按文件用途筛选":string.Join("、",purposeFilters);
            RefreshTypeStrip();
        }
        FacetChoice[] Choices(bool type){
            var rows=board.Rows.Where(r=>InRisk(r)&&InSearch(r)&&(type?InPurpose(r):InType(r)));
            var counts=rows.GroupBy(r=>type?r.FileType:r.Rule.Category).ToDictionary(g=>g.Key,g=>g.Count());
            var keys=(type?typeFilters:purposeFilters).Concat(counts.Keys).Distinct().OrderByDescending(k=>counts.GetValueOrDefault(k)).ThenBy(k=>k);
            return keys.Select(k=>new FacetChoice(k,counts.GetValueOrDefault(k),CategoryIcon(k))).ToArray();
        }
        void RefreshTypeStrip(){
            var options=Choices(true);
            var focused=System.Windows.Input.Keyboard.FocusedElement as Button;var focusName=focused!=null&&typeChips.Children.Contains(focused)?AutomationProperties.GetName(focused):null;
            double offset=typeScroll.VerticalOffset;typeChips.Children.Clear();
            void AddTypeChip(string label,int count,string? kind,bool chosen,Action action){
                var btn=Btn("",action);btn.Margin=new Thickness(0,0,9,8);btn.MinHeight=32;btn.Padding=new Thickness(10,5,10,5);
                btn.Background=chosen?Token("Accent"):Brushes.Transparent;btn.Foreground=Token(chosen?"AccentInk":"Ink");
                MotionKit.SetButtonRadius(btn,new CornerRadius(15));
                var row=new StackPanel{Orientation=Orientation.Horizontal};
                if(kind!=null){var glyph=new Image{Source=FileTypeIcons.Get(FileKinds.Representative(label),label),Width=16,Height=16,Margin=new Thickness(0,0,5,0),VerticalAlignment=VerticalAlignment.Center};RenderOptions.SetBitmapScalingMode(glyph,BitmapScalingMode.HighQuality);row.Children.Add(glyph);}
                var title=Txt(label,12);title.Foreground=btn.Foreground;title.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(title);
                var n=Txt(count.ToString("N0"),12);n.Foreground=btn.Foreground;n.Opacity=.72;n.Margin=new Thickness(6,0,0,0);n.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(n);
                btn.Content=row;btn.ToolTip=label+" · "+count.ToString("N0")+" 项";AutomationProperties.SetName(btn,"快速筛选 "+label);AutomationProperties.SetItemStatus(btn,chosen?"已选中":"未选中");
                typeChips.Children.Add(btn);
            }
            AddTypeChip("全部类型",options.Sum(o=>o.Count),null,typeFilters.Count==0,()=>{typeFilters.Clear();Apply();});
            foreach(var option in options)AddTypeChip(option.Label,option.Count,option.Kind,typeFilters.Contains(option.Label),()=>{if(!typeFilters.Add(option.Label))typeFilters.Remove(option.Label);Apply();});
            typeScroll.ScrollToVerticalOffset(offset);if(focusName!=null)typeChips.Children.OfType<Button>().FirstOrDefault(b=>AutomationProperties.GetName(b)==focusName)?.Focus();
        }
        typeButton.Click+=(_,_)=>OpenCandidateFilter(typeButton,"文件类型",true,Choices(true),typeFilters,Apply);
        purposeButton.Click+=(_,_)=>OpenCandidateFilter(purposeButton,"文件用途",false,Choices(false),purposeFilters,Apply);
        filter.SelectionChanged+=i=>{candidateFilter=categories[i];Apply();};
        search.TextChanged+=(_,_)=>{candidateQuery=search.Text;placeholder.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Apply();};
        selectionView=board;selectionHandler=UpdateSelection;board.Changed+=UpdateSelection;
        Apply();
    }
    void Analysis(){
        Intro("磁盘与空间  /  ANALYSIS","空间分析","以实际分配大小组织磁盘与目录占用。",scan==null?"容量实测":"已测目录");
        var capacity=drives.Sum(d=>d.Capacity);var free=drives.Sum(d=>d.Free);
        var graph=new CapacityDotChart{Width=240,Height=27,HorizontalAlignment=HorizontalAlignment.Center};graph.SetDrives(drives);
        var allocated=scan?.Allocated;var coverage=scan!=null&&scan.Logical>0?(double)(scan.Logical-scan.Unmeasured)/scan.Logical:(double?)null;
        var first=HeroMetric("磁盘可用","disk",DisplayValue(capacity>0?free:null),capacity>0?CapacitySummary(free,capacity):"暂无磁盘",capacity>0?"已用 "+(1-(double)free/capacity).ToString("P0"):"待发现",true,graph);
        var measure=new MeasurementTicks{Height=26,HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(12,0,12,0)};measure.SetRatio(coverage);
        var second=HeroMetric("已测实际分配","chart",DisplayValue(allocated),scan==null?"完成扫描后显示":$"逻辑总量 {Size(scan.Logical)}",scan==null?"未测量":$"未测逻辑 {Size(scan.Unmeasured)}",false,measure);
        var third=MessageCard(scan==null?"尚未扫描":scan.Incomplete?"部分结果":"扫描完成",scan==null?"测量目录真实占用":$"{scan.Files:N0} 个文件 · {scan.Skipped:N0} 项跳过","search","disk",ArrowButton("前往扫描",()=>RequestPage(1)),190);
        Add(PageRow(new[]{1.0,1,1.05},first,second,third));Gap();
        SectionHeader("磁盘使用","实际可用空间与使用比例");
        var tiles=drives.Select(d=>{
            var body=Rows(27,-1,21,9);Row(body,CardHeading(d.Name.TrimEnd('\\')+" 盘","disk"),0);
            var value=new DotValue(6,32,Token("Ink"));value.Set(DisplayValue(d.Free,true),Token("Ink"),motion);Row(body,value.Root,1);
            Row(body,Txt(CapacitySummary(d.Free,d.Capacity)+" 可用",12,false,true),2);
            Row(body,Meter(d.Capacity>0?1-(double)d.Free/d.Capacity:0),3);
            var card=PanelGlass(body,15,DesignTokens.MiniRadius);card.Height=132;return (UIElement)card;}).ToArray();
        if(tiles.Length==0)Add(MessageCard("未发现本地磁盘","无法读取容量时不会显示估算结果。","disk","disk",null,132));
        else for(int i=0;i<tiles.Length;i+=4){var group=tiles.Skip(i).Take(4).ToArray();Add(PageRow(group.Select(_=>1d).ToArray(),group));if(i+4<tiles.Length)Gap(10);}
        Gap();SectionHeader("目录占用排行","按已测实际分配大小排序");
        if(scan==null){Add(MessageCard("等待目录分析","开始扫描后，这里会呈现占用最多的目录。","chart","archive",ArrowButton("开始扫描",()=>RequestPage(1)),154));Gap(12);return;}
        var folders=scan.Folders.OrderByDescending(f=>f.Allocated).Take(12).ToArray();
        var list=V();double total=Math.Max(1,scan.Folders.Sum(f=>(double)f.Allocated));
        foreach(var item in folders){
            var line=Columns(1,.24);var path=Txt(item.Path,13);path.ToolTip=item.Path;Put(line,path,0);var amount=Txt(Size(item.Allocated),13,true);amount.HorizontalAlignment=HorizontalAlignment.Right;Put(line,amount,1);
            line.Margin=new Thickness(0,8,0,6);list.Children.Add(line);list.Children.Add(Meter(item.Allocated/total,null,6));
        }
        if(folders.Length==0)list.Children.Add(Sub("没有可展示的已测目录。"));
        var measurement=V(CardHeading("测量口径","shield",strong:true),new Border{Height=14},T("实际分配",24),Sub("重复硬链接仅累计一次。"),new Border{Height=16},T("未测量大小",17,null,true),Sub(Size(scan.Unmeasured)+" 的逻辑大小未取得实际分配。"),new Border{Height=16},T("扫描范围",17,null,true),Sub("目录排行不是完整磁盘容量，未扫描系统区域不在统计内。"));
        Add(PageRow(new[]{2.15,1.0},PanelGlass(list,18,DesignTokens.Radius),PanelGlass(measurement,18,DesignTokens.Radius)));Gap(12);
    }
    async void Software(){
        Intro("磁盘与空间  /  APPS","软件与残留","查看已登记应用、发布者及安装位置。","系统登记");
        var metric=new DotValue(6,46,Token("HeroInk"),true,12);metric.Set(("--",""),Token("HeroInk"),false);
        var mainMetric=Rows(30,-1,22,22);var mh=CardHeading("已登记软件","archive",Token("HeroInk"));((FrameworkElement)mh).HorizontalAlignment=HorizontalAlignment.Center;Row(mainMetric,mh,0);Row(mainMetric,metric.Root,1);
        var countLabel=Txt("正在读取软件清单",13);countLabel.Foreground=Token("HeroInk");countLabel.HorizontalAlignment=HorizontalAlignment.Center;Row(mainMetric,countLabel,2);
        var foot=Txt("Windows 卸载登记",12);foot.Foreground=Token("HeroInk");foot.HorizontalAlignment=HorizontalAlignment.Center;Row(mainMetric,foot,3);
        var hero=PanelGlass(mainMetric,17,DesignTokens.HeroRadius,DesignTokens.Hero(true,dark,glass),true);hero.Height=180;hero.Tag="PageHero";
        var publishValue=new DotValue(6,36,Token("Ink"));publishValue.Set(("--",""),Token("Ink"),false);
        var summary=Rows(30,-1,24);Row(summary,CardHeading("发布者","file"),0);Row(summary,publishValue.Root,1);Row(summary,Txt("不同登记发布者",12,false,true),2);var pub=PanelGlass(summary,18,DesignTokens.HeroRadius);pub.Height=180;
        var system=MessageCard("Windows 应用设置","通过系统界面管理卸载。","settings","archive",ArrowButton("打开应用设置",()=>{try{Process.Start(new ProcessStartInfo("ms-settings:appsfeatures"){UseShellExecute=true});}catch(Exception e){MessageBox.Show(this,e.Message);}}),180);
        var metrics=PageRow(new[]{1.25,.85,1.1},hero,pub,system);Add(metrics);Gap();
        SectionHeader("软件清单","搜索已登记应用");
        var search=new TextBox{Style=(Style)FindResource("GlassSearchStyle"),MinWidth=250,MaxLength=128,FontSize=14};AutomationProperties.SetName(search,"搜索软件、发布者或路径");
        var searchIcon=ImageIcon("search",17,Token("Muted"));searchIcon.Margin=new Thickness(4,0,8,0);
        var searchRow=new Grid();searchRow.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});searchRow.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});Put(searchRow,searchIcon,0);Put(searchRow,search,1);
        var placeholder=Txt("搜索软件、发布者或路径",13,false,true);placeholder.Margin=new Thickness(7,0,0,0);placeholder.VerticalAlignment=VerticalAlignment.Center;placeholder.IsHitTestVisible=false;placeholder.Opacity=.65;Put(searchRow,placeholder,1);
        var searchShell=new Border{Background=Token("InsetSurface"),CornerRadius=new CornerRadius(19),Padding=new Thickness(9,3,10,3),BorderBrush=Token("Outline"),BorderThickness=new Thickness(1),Child=searchRow};
        var stats=Txt("正在读取…",12,false,true);stats.VerticalAlignment=VerticalAlignment.Center;stats.HorizontalAlignment=HorizontalAlignment.Right;
        searchShell.Tag="SoftwareSearch";Add(PageRow(new[]{2.25,1.0},searchShell,stats));Gap(11);
        var grid=new DataGrid{Height=365,SelectionUnit=DataGridSelectionUnit.FullRow,SelectionMode=DataGridSelectionMode.Single};
        GridCol(grid,"软件","Name",2);GridCol(grid,"版本","Version",.8);GridCol(grid,"发布者","Publisher",1.3);GridCol(grid,"安装位置","InstallLocation",1.8);
        var details=V();var detailHeader=Rows(33,-1);Row(detailHeader,CardHeading("应用详情","archive",strong:true),0);Row(detailHeader,new ScrollViewer{Content=details,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},1);
        void Describe(InstalledApp? app){
            details.Children.Clear();if(app==null){details.Children.Add(T("选中软件",21));details.Children.Add(Sub("查看 Windows 登记信息。"));return;}
            details.Children.Add(T(app.Name,21,null,true));
            foreach(var pair in new[]{("版本",app.Version),("发布者",app.Publisher),("安装位置",app.InstallLocation)}){
                var h=Txt(pair.Item1,12,true,true);h.Margin=new Thickness(0,15,0,4);details.Children.Add(h);details.Children.Add(T(string.IsNullOrWhiteSpace(pair.Item2)?"未登记":pair.Item2,13));
            }
        }
        Describe(null);grid.SelectionChanged+=(_,_)=>Describe(grid.SelectedItem as InstalledApp);
        var detailCard=PanelGlass(detailHeader,18,DesignTokens.Radius);detailCard.Height=391;
        var softwareTable=PanelGlass(grid,12,DesignTokens.Radius);softwareTable.Tag="SoftwareTable";Add(PageRow(new[]{2.25,1.0},softwareTable,detailCard));Gap(12);
        InstalledApp[] apps=Array.Empty<InstalledApp>();
        void Filter(){var q=search.Text.Trim();var filtered=q.Length==0?apps:apps.Where(a=>new[]{a.Name,a.Version,a.Publisher,a.InstallLocation}.Any(s=>s?.Contains(q,StringComparison.OrdinalIgnoreCase)==true)).ToArray();grid.ItemsSource=filtered;stats.Text=$"{filtered.Length:N0} / {apps.Length:N0} 条登记";}
        search.TextChanged+=(_,_)=>{placeholder.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Filter();};
        try{
            var found=await Task.Run(DiskEngine.Installed).ConfigureAwait(false);
            await Dispatcher.InvokeAsync(()=>{if(activePage!=3||!Page.Children.Contains(metrics))return;apps=found;metric.Set(CountValue(apps.LongLength),Token("HeroInk"),motion);publishValue.Set(CountValue(apps.Where(a=>!string.IsNullOrWhiteSpace(a.Publisher)).Select(a=>a.Publisher).Distinct(StringComparer.OrdinalIgnoreCase).LongCount()),Token("Ink"),motion);countLabel.Text=$"{apps.Length:N0} 条登记记录";Filter();});
        }catch(Exception ex){await Dispatcher.InvokeAsync(()=>{if(activePage==3&&Page.Children.Contains(metrics)){countLabel.Text="读取失败";stats.Text="无法读取系统登记";stats.ToolTip=ex.Message;}});}
    }
    void History(){
        Intro("磁盘与空间  /  HISTORY","历史记录","查看每次清理账单、结果与回收状态。","仅保存本地");
        if(lastCleanupNotice!=null){
            var outcome=Columns(1,.25);var status=V(T("本次清理结果",19,null,true),Sub(lastCleanupNotice));Put(outcome,status,0);
            var again=ArrowButton("重新扫描",()=>RequestPage(1),true);again.HorizontalAlignment=HorizontalAlignment.Right;Put(outcome,again,1);
            Add(PanelGlass(outcome,15,DesignTokens.Radius));Gap(12);
        }
        var history=LocalData.History().OrderByDescending(h=>h.Time).ToArray();
        var recycled=history.Sum(h=>h.Entries.LongCount(e=>e.Status=="已移入回收站"));
        var first=HeroMetric("清理账单","clock",CountValue(history.LongLength),history.Length==0?"尚无历史账单":$"最近一次 {history[0].Time:MM/dd HH:mm}","按清理操作记录",true,null,182);
        var second=HeroMetric("已移入回收站","archive",CountValue(recycled),$"{recycled:N0} 个已回收项目","并非立即释放磁盘空间",false,null,182);
        var recycle=MessageCard("系统回收站","保留恢复机会，随时查看已回收项目。","archive","archive",ArrowButton("打开回收站",()=>{try{Process.Start(new ProcessStartInfo("explorer.exe","shell:RecycleBinFolder"){UseShellExecute=true});}catch(Exception e){MessageBox.Show(this,e.Message);}}),182);
        Add(PageRow(new[]{1.0,1,1.06},first,second,recycle));Gap();
        SectionHeader("清理账单",history.Length==0?"暂无清理记录":$"{history.Length:N0} 条账单 · 时间倒序");
        if(history.Length==0){Add(MessageCard("尚无清理账单","确认并移入回收站后，可以在这里查看逐项结果。","clock","shield-inward",ArrowButton("前往扫描",()=>RequestPage(1)),190));Gap(12);return;}
        foreach(var record in history){
            var time=CardHeading(record.Time.ToString("yyyy / MM / dd   HH:mm"),"clock",strong:true);
            var status=Chip($"{record.Entries.Count(x=>x.Status=="已移入回收站")} 项已回收",true);status.HorizontalAlignment=HorizontalAlignment.Right;
            var top=Columns(1,.35);Put(top,time,0);Put(top,status,1);
            var numbers=Columns(1,1,1);var planned=V(Sub("计划分配"),T(Size(record.Planned),25));var actual=V(Sub("可用空间变化"),T(Size(record.Actual),25));var remaining=V(Sub("未完成 / 需核实"),T(record.Entries.Count(x=>x.Status!="已移入回收站").ToString("N0"),25));Put(numbers,planned,0);Put(numbers,actual,1);Put(numbers,remaining,2);numbers.Margin=new Thickness(0,14,0,14);
            var body=V(top,numbers);
            var items=HistoryEntryTable(record.Entries);items.Margin=new Thickness(0,9,0,0);items.Visibility=Visibility.Collapsed;
            bool opened=false;var expand=ArrowButton("查看逐项记录",()=>{});expand.HorizontalAlignment=HorizontalAlignment.Left;expand.Click+=(_,_)=>{opened=!opened;items.Visibility=opened?Visibility.Visible:Visibility.Collapsed;expand.Content=ArrowLabel(opened?"收起逐项记录":"查看逐项记录");AutomationProperties.SetName(expand,opened?"收起逐项记录":"查看逐项记录");if(opened)MotionKit.Enter(items,0,5);reveal?.Schedule();};
            body.Children.Add(expand);body.Children.Add(items);var card=PanelGlass(body,19,DesignTokens.Radius);card.Margin=new Thickness(0,0,0,14);Add(card);
        }
    }
    Border HistoryEntryTable(CleanupEntry[] entries){
        var grid=new DataGrid{Tag="HistoryEntryGrid",Height=Math.Clamp(40+entries.Length*42,112,294),ItemsSource=entries.Select(e=>new {e.Status,Name=System.IO.Path.GetFileName(e.Path),e.Path,e.Detail}).ToArray(),SelectionUnit=DataGridSelectionUnit.FullRow,SelectionMode=DataGridSelectionMode.Single};
        var status=GridTextStyle();var success=new DataTrigger{Binding=new Binding("Status"),Value="已移入回收站"};success.Setters.Add(new Setter(TextBlock.ForegroundProperty,Token("RiskLow")));status.Triggers.Add(success);
        grid.Columns.Add(new DataGridTextColumn{Header="状态",Binding=new Binding("Status"),ElementStyle=status,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        GridCol(grid,"文件名","Name",1.5);GridCol(grid,"完整路径","Path",2.8);GridCol(grid,"执行结果","Detail",1.8);
        return PanelGlass(grid,8,18,Token("InsetSurface"));
    }
    void Settings(){
        Intro("轻语  /  PREFERENCES","设置","调整外观、材质及交互反馈。","个性化");
        var settings=V(CardHeading("外观与交互","settings",strong:true),new Border{Height=9});
        void ControlRow(string glyph,string label,string hint,bool checkedValue,Action<bool> change){
            var icon=ImageIcon(glyph,22,Token("Accent"));var well=new Border{Width=46,Height=46,CornerRadius=new CornerRadius(15),Background=Token("InsetSurface"),Child=icon,VerticalAlignment=VerticalAlignment.Center};
            var title=T(label,15,null,true);var caption=Sub(hint);var text=V(title,caption);text.Margin=new Thickness(12,0,10,0);text.VerticalAlignment=VerticalAlignment.Center;
            var toggle=new GlassSwitch{IsChecked=checkedValue,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};AutomationProperties.SetName(toggle,label);toggle.Checked+=(_,_)=>change(true);toggle.Unchecked+=(_,_)=>change(false);
            var row=new Grid{Height=81};row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});Put(row,well,0);Put(row,text,1);Put(row,toggle,2);
            settings.Children.Add(row);settings.Children.Add(new Border{Height=1,Background=Token("Outline"),Opacity=.5});
        }
        ControlRow("moon","深色外观","在柔和的深色背景中工作",dark,Theme);
        ControlRow("motion","动态效果","页面转场、弹簧与磁场点阵",motion,v=>SetMotion(v));
        ControlRow("cache","玻璃材质","弥散渐变、层次与透光",glass,v=>{glass=v;Theme(dark);});
        var appearance=PanelGlass(settings,20,DesignTokens.HeroRadius,Token("Surface"),true);appearance.Tag="AppearanceControls";
        var preview=Rows(30,-1,43);Row(preview,CardHeading("外观预览","chart",strong:true),0);
        var swatches=Columns(1,1);var green=PanelGlass(new Grid(),0,21,DesignTokens.Hero(true,dark,glass),true);var orange=PanelGlass(new Grid(),0,21,DesignTokens.Hero(false,dark,glass),true);green.Margin=new Thickness(0,0,9,0);Put(swatches,green,0);Put(swatches,orange,1);
        var previews=Rows(88,12,-1);Row(previews,swatches,0);
        var miniature=PageRow(new[]{1.0,1,1},PanelGlass(new Grid(),0,16,Token("Surface")),PanelGlass(new Grid(),0,16,DesignTokens.Pink(dark,glass)),PanelGlass(new Grid(),0,16,Token("Surface")));Row(previews,miniature,2);
        var previewFrame=PanelGlass(previews,13,21,Token("InsetSurface"));previewFrame.Margin=new Thickness(0,13,0,14);Row(preview,previewFrame,1);
        var label=V(T(dark?"深色 · 轻语":"浅色 · 轻语",15,null,true),Sub(glass?"半透明玻璃材质":"纯色表面"));Row(preview,label,2);
        // Preview draws only illustrative material, never fabricated data.
        var previewCard=PanelGlass(preview,20,DesignTokens.HeroRadius,Token("Surface"),true);previewCard.Tag="MaterialPreview";
        Add(PageRow(new[]{1.36,1},appearance,previewCard));Gap();
        SectionHeader("隐私与保护");
        var privacy=MessageCard("本地运行","只读检查，不自动清理；操作前逐项复核文件身份。","shield","shield-inward",null,159);
        var about=MessageCard("轻语 · "+typeof(MainWindow).Assembly.GetName().Version!.ToString(3),"QINGYU / Windows 原生磁盘管家","settings","disk",null,159);
        Add(PageRow(new[]{1.3,1},privacy,about));Gap(12);
    }
}

/// <summary>Native CheckBox semantics, visually a spring-driven capsule. No bitmap scaling of labels.</summary>
public sealed class GlassSwitch : CheckBox {
    TranslateTransform? thumb;
    public GlassSwitch(){Style=(Style)Application.Current.Resources["GlassSwitchStyle"];Cursor=System.Windows.Input.Cursors.Hand;}
    public override void OnApplyTemplate(){base.OnApplyTemplate();if(GetTemplateChild("ThumbDot") is FrameworkElement item){thumb=new TranslateTransform();item.RenderTransform=thumb;Update(false);}}
    protected override void OnChecked(RoutedEventArgs e){base.OnChecked(e);Update(true);}
    protected override void OnUnchecked(RoutedEventArgs e){base.OnUnchecked(e);Update(true);}
    void Update(bool animate){
        if(thumb==null)return;double x=IsChecked==true?22:0;
        if(animate)MotionKit.Tween(thumb,TranslateTransform.XProperty,x,170);else{thumb.BeginAnimation(TranslateTransform.XProperty,null);thumb.X=x;}
    }
}

/// <summary>Quiet ruler for the fraction of logical bytes whose identity could be measured.</summary>
public sealed class MeasurementTicks : FrameworkElement {
    double? ratio;
    public void SetRatio(double? value){ratio=value.HasValue?Math.Clamp(value.Value,0,1):null;ToolTip=ratio.HasValue?"已核实逻辑大小比例 "+ratio.Value.ToString("P1"):"暂无测量数据";AutomationProperties.SetName(this,(string)ToolTip);InvalidateVisual();}
    protected override void OnRender(DrawingContext dc){
        if(ActualWidth<4||ActualHeight<4)return;double w=ActualWidth-4,y=ActualHeight-2;
        var strong=new Pen(DesignTokens.Resource("HeroInk"),1.4);strong.Freeze();var quiet=new Pen(DesignTokens.Resource("HeroTrack"),.8);quiet.Freeze();
        const int n=64;for(int i=0;i<=n;i++){double x=2+w*i/n;bool on=ratio.HasValue&&ratio.Value>0&&i/(double)n<=ratio.Value;dc.DrawLine(on?strong:quiet,new Point(x,y-(i%8==0?12:6)),new Point(x,y));}
    }
}

/// <summary>One spring-driven pill shared by all risk navigation states.</summary>
public sealed class FilterPills : Grid {
    readonly Border indicator;readonly StackPanel buttons;readonly List<Button> items=new();readonly TranslateTransform shift=new();
    int selected;
    public event Action<int>? SelectionChanged;
    public int Selected=>selected;
    public FilterPills(string[] labels,int initial){
        HorizontalAlignment=HorizontalAlignment.Left;Height=36;
        indicator=new Border{Background=DesignTokens.Resource("NavSelected"),CornerRadius=new CornerRadius(18),Height=34,Width=1,HorizontalAlignment=HorizontalAlignment.Left,IsHitTestVisible=false,RenderTransform=shift};Children.Add(indicator);
        buttons=new StackPanel{Orientation=Orientation.Horizontal};Children.Add(buttons);
        for(int i=0;i<labels.Length;i++){var ix=i;var b=new Button{Style=(Style)Application.Current.Resources["NavButtonStyle"],Content=labels[i],Padding=new Thickness(15,6,15,6),Margin=new Thickness(0,0,3,0),Height=36};AutomationProperties.SetName(b,labels[i]);b.Click+=(_,_)=>Select(ix);items.Add(b);buttons.Children.Add(b);}
        selected=Math.Clamp(initial,0,items.Count-1);Loaded+=(_,_)=>Position(false);SizeChanged+=(_,_)=>Position(false);
    }
    public void Select(int i){if(i<0||i>=items.Count||i==selected)return;selected=i;Position(true);SelectionChanged?.Invoke(i);}
    void Position(bool motion){var button=items[selected];if(button.ActualWidth<1)return;double x=button.TransformToAncestor(this).Transform(new Point()).X;
        if(motion&&MotionKit.Active){MotionKit.Tween(shift,TranslateTransform.XProperty,x,310,spring:true);MotionKit.TweenElement(indicator,WidthProperty,button.ActualWidth,310,true);}
        else{shift.BeginAnimation(TranslateTransform.XProperty,null);shift.X=x;indicator.BeginAnimation(WidthProperty,null);indicator.Width=button.ActualWidth;}
        for(int i=0;i<items.Count;i++)AutomationProperties.SetItemStatus(items[i],i==selected?"已选中":"");
    }
}
