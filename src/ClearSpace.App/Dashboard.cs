using ClearSpace.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
namespace ClearSpace.App;

public partial class MainWindow {
    static Brush Token(string key)=>DesignTokens.Resource(key);
    static (string Digits,string Unit) DisplayValue(long? bytes,bool compact=false){
        if(bytes is null)return ("--","");double n=Math.Max(0,bytes.Value);string[] units={"B","KiB","MiB","GiB","TiB","PiB"};int u=0;
        while(n>=1024&&u<units.Length-1){n/=1024;u++;}
        return (n.ToString(compact||n>=100?"0":n>=10?"0.0":"0.00",CultureInfo.InvariantCulture),units[u]);
    }
    static string CapacitySummary(long free,long capacity){
        double scale=1;string[] units={"B","KiB","MiB","GiB","TiB"};int unit=0;
        while(capacity/scale>=1024&&unit<units.Length-1){scale*=1024;unit++;}
        return $"{free/scale:0.#} / {capacity/scale:0.#} {units[unit]}";
    }
    static (string Digits,string Unit) CountValue(long? value){
        if(!value.HasValue)return("--","");double n=value.Value;return n>=10000?((n/10000).ToString("0.0",CultureInfo.InvariantCulture),"万"):(n.ToString("0",CultureInfo.InvariantCulture),"");
    }
    Grid Columns(params double[] widths){var g=new Grid();foreach(var w in widths)g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});return g;}
    static void Put(Grid grid,UIElement el,int col,int span=1){Grid.SetColumn(el,col);Grid.SetColumnSpan(el,span);grid.Children.Add(el);}
    static void Row(Grid g,UIElement e,int row){Grid.SetRow(e,row);g.Children.Add(e);}
    static Grid Rows(params double[] heights){var g=new Grid();foreach(var h in heights)g.RowDefinitions.Add(new RowDefinition{Height=h<0?new GridLength(1,GridUnitType.Star):new GridLength(h)});return g;}
    Border PanelGlass(UIElement child,double padding=12,double radius=DesignTokens.MiniRadius,Brush? fill=null,bool strong=false,bool flow=false){
        // Shadow and optical finish sit on separate siblings; text is never rendered through an effect.
        var corner=new CornerRadius(radius);var layers=new Grid();
        double depth=radius<20?.08:strong?DesignTokens.HeroDepthOpacity:DesignTokens.DepthOpacity;
        var caster=new Border{Tag="CardDepth",CornerRadius=corner,IsHitTestVisible=false,Opacity=glass?depth:depth*.65,
            Background=DesignTokens.BrushOf(dark?"#6B7D75":"#EAF0E6"),
            Effect=new DropShadowEffect{Color=DesignTokens.ColorOf(dark?"#050D11":"#53635E"),BlurRadius=DesignTokens.DepthBlur,ShadowDepth=DesignTokens.DepthOffset,Direction=270,Opacity=.80,RenderingBias=RenderingBias.Quality}};
        layers.Children.Add(caster);
        var material=fill??Token("Surface");
        if(flow&&glass&&material is DrawingBrush)layers.Children.Add(new FlowField(material,corner));
        else layers.Children.Add(new Border{CornerRadius=corner,Background=material,IsHitTestVisible=false});
        if(glass)layers.Children.Add(new Border{Tag="CardLight",CornerRadius=corner,Margin=new Thickness(1),IsHitTestVisible=false,
            Background=DesignTokens.Linear(dark?"#11FFFFFF":"#16FFFFFF",dark?"#0A000000":"#08414E45")});
        layers.Children.Add(new Border{Child=child,Padding=new Thickness(padding),BorderThickness=new Thickness(strong?1.2:1),BorderBrush=Token(strong?"HeroRim":"Outline"),CornerRadius=corner});
        var shell=new Border{Child=layers,CornerRadius=corner};MotionKit.SetCard(shell,true);return shell;
    }
    TextBlock Txt(string value,double size=11,bool medium=false,bool muted=false){
        var t=T(value,Math.Max(12,size),null,medium);if(muted)t.Foreground=Token("Muted");t.TextWrapping=TextWrapping.NoWrap;t.TextTrimming=TextTrimming.CharacterEllipsis;return t;
    }
    Border Chip(string value,bool highlighted=false){
        var t=Txt(value,12,false);t.Foreground=Token(highlighted?"ChipInk":"Ink");t.VerticalAlignment=VerticalAlignment.Center;
        return new Border{Child=t,Padding=new Thickness(8,3,8,3),CornerRadius=new CornerRadius(12),Background=Token(highlighted?"Chip":"ControlGlass"),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
    }
    GeneratedIcon ImageIcon(string kind,double size,Brush? ink=null)=>new(kind,size,ink);
    Grid ActionHeader(){var g=Columns(1,1);g.ColumnDefinitions[1].Width=GridLength.Auto;return g;}
    Button RoundAction(string symbol,string label,Action action){
        var b=Btn("",action);b.Content=ImageIcon(symbol=="+"?"plus":"chevron",symbol=="+"?13:11,Token("Ink"));
        b.Width=32;b.Height=32;MotionKit.SetButtonRadius(b,new CornerRadius(16));b.Padding=new Thickness(0);b.Margin=new Thickness(0);b.Background=Token("ControlGlass");b.HorizontalContentAlignment=HorizontalAlignment.Center;AutomationProperties.SetName(b,label);return b;
    }
    UIElement ArrowLabel(string label,double size=13){
        var text=T(label,size);text.VerticalAlignment=VerticalAlignment.Center;
        var arrow=ImageIcon("chevron",10,Token("Ink"));arrow.Margin=new Thickness(6,0,0,0);
        return H(text,arrow);
    }
    static readonly Dictionary<string,ImageSource> ArtworkCache=new();
    static ImageSource LoadArt(string key){
        if(ArtworkCache.TryGetValue(key,out var cached))return cached;
        var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.UriSource=new Uri($"pack://application:,,,/Qingyu;component/Assets/{key}.png",UriKind.Absolute);bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.EndInit();bitmap.Freeze();ArtworkCache[key]=bitmap;return bitmap;
    }
    static Image Artwork(string key,double width,double height){
        var image=new Image{Source=LoadArt(key),Width=width,Height=height,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);return image;
    }
    sealed class DotValue {
        public readonly DotMatrixDisplay Dots;public readonly TextBlock Unit;public readonly Grid Clip;
        public readonly StackPanel Root;readonly TextBlock Empty;
        readonly int slots;readonly double height;
        public DotValue(int slots,double height,Brush ink,bool centered=false,double unitSize=11.5){
            this.slots=slots;this.height=height;Dots=new DotMatrixDisplay(slots,height){HorizontalAlignment=HorizontalAlignment.Left};
            Clip=new Grid{Width=(slots*31-4)*height/42,Height=height,ClipToBounds=true};Clip.Children.Add(Dots);
            Empty=new TextBlock{Text="—",Foreground=ink,FontSize=height*.72,FontWeight=FontWeights.Light,VerticalAlignment=VerticalAlignment.Center,Visibility=Visibility.Collapsed};
            Unit=new TextBlock{Text="",Foreground=ink,FontSize=unitSize,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(4,0,0,2),TextWrapping=TextWrapping.NoWrap};
            Root=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=centered?HorizontalAlignment.Center:HorizontalAlignment.Left};Root.Children.Add(Clip);Root.Children.Add(Empty);Root.Children.Add(Unit);
        }
        public void Set((string Digits,string Unit) value,Brush color,bool motion){
            bool unknown=value.Digits=="--";Clip.Visibility=unknown?Visibility.Collapsed:Visibility.Visible;Empty.Visibility=unknown?Visibility.Visible:Visibility.Collapsed;Empty.Foreground=color;
            Clip.Width=(Math.Clamp(value.Digits.Length,1,slots)*31-4)*height/42;Dots.SetValue(value.Digits,color,motion);Unit.Text=value.Unit;Unit.Foreground=color;
        }
    }
    sealed record MiniMetric(TextBlock Label,Border Badge,DotValue Value,TextBlock Detail,MicroUsageChart Chart,GeneratedIcon Icon,Border Shell);
    MiniMetric CreateMini(){
        var icon=ImageIcon("disk",17,Token("Ink"));var title=Txt("",13,false);
        var header=new Grid();header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(18)});header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});header.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        Put(header,icon,0);title.Margin=new Thickness(5,0,4,0);title.VerticalAlignment=VerticalAlignment.Center;Put(header,title,1);
        var badge=Chip("可用",true);badge.Padding=new Thickness(6,3,6,3);Put(header,badge,2);
        var value=new DotValue(5,32,Token("Ink"));var detail=Txt("",12,false,true);var chart=new MicroUsageChart{Height=30,VerticalAlignment=VerticalAlignment.Bottom};
        var grid=Rows(29,-1,38,23,10,32);Row(grid,header,0);Row(grid,value.Root,2);Row(grid,detail,3);Row(grid,chart,5);
        return new(title,badge,value,detail,chart,icon,PanelGlass(grid,15,DesignTokens.MiniRadius));
    }
    void SetMini(MiniMetric m,string title,string badge,bool highlight,(string Digits,string Unit) value,string detail,string kind,double[] history,bool actual=true){
        m.Label.Text=title;m.Label.ToolTip=title;
        var text=(TextBlock)m.Badge.Child;text.Text=badge;text.Foreground=Token(highlight?"ChipInk":"Ink");m.Badge.Background=Token(highlight?"Chip":"ControlGlass");
        m.Value.Set(value,Token("Ink"),motion);m.Detail.Text=detail;m.Detail.ToolTip=detail;m.Icon.SetKind(kind);m.Chart.SetValues(history,actual,kind=="shield"?"人工确认":"已用");
    }
    sealed record CategoryCard(TextBlock Title,TextBlock Caption,Border Badge,GeneratedIcon Icon,Image Watermark,Button Open,Border Shell);
    CategoryCard MakeCategory(){
        var content=new Grid{ClipToBounds=true};
        var watermark=Artwork("archive",108,108);watermark.Opacity=.11;watermark.HorizontalAlignment=HorizontalAlignment.Right;watermark.VerticalAlignment=VerticalAlignment.Center;watermark.Margin=new Thickness(0,0,-3,0);watermark.Visibility=Visibility.Collapsed;content.Children.Add(watermark);
        var row=Rows(50,-1,31,30);content.Children.Add(row);
        var header=new Grid();Row(row,header,0);var badge=Chip("待扫描",false);badge.HorizontalAlignment=HorizontalAlignment.Right;badge.VerticalAlignment=VerticalAlignment.Top;header.Children.Add(badge);
        var icon=ImageIcon("cache",31,Token("Accent"));
        var iconWell=new Border{Background=Token("InsetSurface"),CornerRadius=new CornerRadius(18),Width=49,Height=49,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Child=icon};header.Children.Add(iconWell);
        var title=Txt("",15,true);title.VerticalAlignment=VerticalAlignment.Center;title.TextWrapping=TextWrapping.Wrap;Row(row,title,2);
        var caption=Txt("",12,false,true);caption.VerticalAlignment=VerticalAlignment.Center;caption.TextWrapping=TextWrapping.Wrap;caption.TextTrimming=TextTrimming.None;caption.Margin=new Thickness(0,0,6,0);
        var open=RoundAction("›","查看清理线索",()=>{});open.Width=29;open.Height=29;MotionKit.SetButtonRadius(open,new CornerRadius(14.5));open.FontSize=17;open.VerticalAlignment=VerticalAlignment.Center;
        var info=new Grid();info.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});info.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});Put(info,caption,0);Put(info,open,1);Row(row,info,3);
        return new(title,caption,badge,icon,watermark,open,PanelGlass(content,15,DesignTokens.MiniRadius));
    }
    string CategoryIcon(string category)=>category.Contains("视频")||category.Contains("录像")?"video":category.Contains("压缩")||category.Contains("安装")?"archive":category.Contains("模型")?"model":category.Contains("缓存")?"cache":"file";
    FrameworkElement LayeredDisk(){
        var g=new Grid{Width=100,Height=77,IsHitTestVisible=false,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        // A restrained outline mark is the functional icon; faint art is ambient only.
        var glow=Artwork("disk",90,72);glow.Opacity=.10;glow.HorizontalAlignment=HorizontalAlignment.Right;g.Children.Add(glow);
        g.Children.Add(ImageIcon("disk",38,Token("Accent")));return g;
    }
    Grid HeroBody(string title,DotValue value,TextBlock description,FrameworkElement chart,TextBlock foot){
        var grid=Rows(34,-1,23,19,34);
        var label=Txt(title,13,false);label.Foreground=Token("HeroHeader");label.HorizontalAlignment=HorizontalAlignment.Center;
        Row(grid,label,0);value.Root.Margin=new Thickness(0,7,0,0);Row(grid,value.Root,1);
        description.HorizontalAlignment=HorizontalAlignment.Center;description.Foreground=Token("HeroInk");description.TextAlignment=TextAlignment.Center;Row(grid,description,2);
        foot.HorizontalAlignment=HorizontalAlignment.Center;foot.Foreground=Token("HeroInk");foot.FontSize=11;Row(grid,foot,3);Row(grid,chart,4);
        return grid;
    }
    void Overview(){
        drives=DiskEngine.Drives();var current=DashboardSnapshot.Capture(scan,drives,DateTime.Now);
        var history=LocalData.Snapshots().Where(s=>s.Drives!=null&&s.Groups!=null).OrderBy(s=>s.Time).TakeLast(6).ToArray();
        var snapshots=history.Append(current).ToArray();int selected=snapshots.Length-1;
        const double topHeight=196,heroHeight=216,miniHeight=218;
        Action GoScan=()=>RequestPage(1);
        // Left title, compact counters and a slim ruler; right action pair.
        var top=Columns(2,.88);top.Height=topHeight;
        bool? topCompact=null;top.SizeChanged+=(_,_)=>{bool compact=top.ActualWidth<1180;if(topCompact==compact)return;topCompact=compact;top.ColumnDefinitions[0].Width=new GridLength(compact?1.68:2,GridUnitType.Star);top.ColumnDefinitions[1].Width=new GridLength(compact?1.0:.88,GridUnitType.Star);};
        var left=Rows(70,45,-1);left.Margin=new Thickness(0,0,DesignTokens.Space,0);
        var intro=V(Txt("空间概览  /  SPACE",10,false,true),new Border{Height=1});
        var title=T("让空间，轻一点。",42);title.FontWeight=DesignTokens.Headline;TextOptions.SetTextFormattingMode(title,TextFormattingMode.Ideal);TextOptions.SetTextRenderingMode(title,TextRenderingMode.Grayscale);title.TextWrapping=TextWrapping.NoWrap;intro.Children.Add(title);
        Row(left,intro,0);
        var stats=Columns(1,1,1,1);
        var topValues=new DotValue[4];var statTitles=new[]{"磁盘","已用比例","已查文件","跳过"};
        for(int i=0;i<4;i++){
            var stat=new DotValue(5,29,Token("Ink"));topValues[i]=stat;
            var chip=Chip(statTitles[i],i==0);chip.Margin=new Thickness(7,0,0,1);
            var group=H(stat.Root,chip);group.VerticalAlignment=VerticalAlignment.Center;Put(stats,group,i);
        }Row(left,stats,1);
        var labels=history.Select(s=>s.Time.ToString("MM/dd HH:mm")).Append("当前").ToArray();
        var timeline=new TimelineStrip(labels,motion);var rail=PanelGlass(timeline,6,DesignTokens.RailRadius,Token("Surface"),true);rail.VerticalAlignment=VerticalAlignment.Bottom;Row(left,rail,2);Put(top,left,0);
        var topRight=Columns(1,1);
        var a=Rows(35,-1,50);var scanTitle=Txt("智能扫描",12,false);var topAHeader=ActionHeader();Put(topAHeader,scanTitle,0);Put(topAHeader,RoundAction("+","打开智能扫描",GoScan),1);
        Row(a,topAHeader,0);Row(a,new ScanPulse(dark),1);
        var scopeDetail=Txt("",10,false,true);var scope=PanelGlass(V(Txt("扫描范围",12,false),scopeDetail),6,18,Token("InsetSurface"));Row(a,scope,2);
        var first=PanelGlass(a,15,DesignTokens.TileRadius,Token("Surface"),true);first.Margin=new Thickness(0,0,DesignTokens.Space,0);Put(topRight,first,0);
        var b=Rows(35,-1,48);var bHead=ActionHeader();var safeTitle=Txt("清理建议",12,false);safeTitle.Foreground=glass?DesignTokens.BrushOf("#FFFDF6"):Token("Ink");Put(bHead,safeTitle,0);
        Put(bHead,RoundAction("›","查看清理建议",()=>{candidateFilter="全部";purposeFilters.Clear();typeFilters.Clear();candidateQuery="";scanSetupOpen=false;GoScan();}),1);Row(b,bHead,0);
        var safetyState=Txt("尚未扫描",11,true);var safetyHint=Txt("等待扫描结果",11);safetyState.Foreground=glass?DesignTokens.BrushOf("#FFFDF6"):Token("Ink");safetyHint.Foreground=safetyState.Foreground;safetyState.HorizontalAlignment=HorizontalAlignment.Center;safetyHint.HorizontalAlignment=HorizontalAlignment.Center;Row(b,V(safetyState,safetyHint),2);
        var pinkCard=new Grid();pinkCard.Children.Add(new BreathingHalo(DesignTokens.TileRadius));b.Margin=new Thickness(15);pinkCard.Children.Add(b);Put(topRight,PanelGlass(pinkCard,0,DesignTokens.TileRadius,DesignTokens.Pink(dark,glass),true,flow:true),1);Put(top,topRight,1);
        Add(top);Add(new Border{Height=18});

        // Hero charts: center-aligned digits; separate low-profile dot blocks and vertical rule marks.
        var hero=Columns(1,1,.88);hero.Height=heroHeight;
        var freeValue=new DotValue(6,46,Token("HeroInk"),true,12);var lowValue=new DotValue(6,46,Token("HeroInk"),true,12);
        var freeDetail=Txt("",11);var lowDetail=Txt("",11);var freeFoot=Txt("",9.5);var lowFoot=Txt("",9.5);
        var freeGraph=new CapacityDotChart{Height=27,Width=246,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom};
        var lowGraph=new RiskTickChart{Height=32,Margin=new Thickness(17,0,17,0),VerticalAlignment=VerticalAlignment.Bottom};
        var green=PanelGlass(HeroBody("可用空间",freeValue,freeDetail,freeGraph,freeFoot),14,DesignTokens.HeroRadius,DesignTokens.Hero(true,dark,glass),true,flow:true);green.Margin=new Thickness(0,0,DesignTokens.Space,0);Put(hero,green,0);
        var orange=PanelGlass(HeroBody("建议删除",lowValue,lowDetail,lowGraph,lowFoot),14,DesignTokens.HeroRadius,DesignTokens.Hero(false,dark,glass),true,flow:true);orange.Margin=new Thickness(0,0,DesignTokens.Space,0);Put(hero,orange,1);
        var task=Rows(33,-1,42);var taskHeading=ActionHeader();var taskGlyph=ImageIcon("shield",17,Token("Accent"));taskGlyph.Margin=new Thickness(0,0,6,0);var taskLabel=Txt("下一步磁盘任务",13,true);taskLabel.VerticalAlignment=VerticalAlignment.Center;var heading=H(taskGlyph,taskLabel);heading.VerticalAlignment=VerticalAlignment.Center;Put(taskHeading,heading,0);Put(taskHeading,RoundAction("›","查看任务",GoScan),1);Row(task,taskHeading,0);
        var taskMiddle=Columns(1,.20);var state=T("",30);state.FontWeight=DesignTokens.Headline;state.Margin=new Thickness(0,0,0,5);var taskDetail=T("",12);taskDetail.Foreground=Token("Muted");taskDetail.TextWrapping=TextWrapping.Wrap;var stateArea=V(state,taskDetail);stateArea.VerticalAlignment=VerticalAlignment.Center;Put(taskMiddle,stateArea,0);
        Row(task,taskMiddle,1);
        var taskBottom=Columns(1,.70);var taskRail=new TaskUsageRail{Height=29,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,16,0)};Put(taskBottom,taskRail,0);
        var action=Btn("开始扫描",()=>{if(selected!=snapshots.Length-1)timeline.Select(snapshots.Length-1);else GoScan();});action.Margin=new Thickness(0);action.FontSize=13;action.Padding=new Thickness(14,8,14,8);action.HorizontalContentAlignment=HorizontalAlignment.Center;Put(taskBottom,action,1);Row(task,taskBottom,2);
        var taskArt=new Grid{ClipToBounds=true};
        var shieldBackground=Artwork("shield-inward",152,152);shieldBackground.HorizontalAlignment=HorizontalAlignment.Right;shieldBackground.VerticalAlignment=VerticalAlignment.Center;shieldBackground.Margin=new Thickness(0,0,13,0);shieldBackground.Opacity=.145;
        taskArt.Children.Add(shieldBackground);taskArt.Children.Add(task);
        Put(hero,PanelGlass(taskArt,18,DesignTokens.HeroRadius,Token("Surface"),true),2);
        Add(hero);Add(new Border{Height=20});

        // Four narrow measured indicators and three category cards. Fixed visual baselines.
        var bottom=Columns(1.34,1);bottom.Tag="ResponsiveOverview";
        for(int r=0;r<4;r++)bottom.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var leftHead=V(Txt("磁盘与空间",18,true),Txt("真实磁盘容量与扫描指标",12,false,true));leftHead.Height=44;leftHead.Margin=new Thickness(0,0,0,9);Put(bottom,leftHead,0);
        var rightHead=Columns(1,.35);Put(rightHead,V(Txt("清理线索",18,true),Txt("查看用途再决定是否清理",12,false,true)),0);
        var all=Btn("全部",GoScan);all.Content=ArrowLabel("全部",12);AutomationProperties.SetName(all,"查看全部清理线索");all.Margin=new Thickness(0);all.Padding=new Thickness(12,0,12,0);all.Height=28;all.MinWidth=64;MotionKit.SetButtonRadius(all,new CornerRadius(14));all.FontSize=12;all.HorizontalAlignment=HorizontalAlignment.Right;all.VerticalAlignment=VerticalAlignment.Top;Put(rightHead,all,1);rightHead.Height=44;rightHead.Margin=new Thickness(0,0,0,9);Put(bottom,rightHead,1);
        var miniGrid=Columns(1,1,1,1);miniGrid.Height=miniHeight;miniGrid.Margin=new Thickness(0,0,DesignTokens.Space,0);
        var mini=new MiniMetric[4];for(int i=0;i<4;i++){mini[i]=CreateMini();mini[i].Shell.Margin=new Thickness(0,0,i<3?14:0,0);Put(miniGrid,mini[i].Shell,i);}Put(bottom,miniGrid,0);Grid.SetRow(miniGrid,1);
        var catGrid=Columns(1,1,1);catGrid.Height=miniHeight;var cats=new CategoryCard[3];for(int i=0;i<3;i++){int ix=i;var card=MakeCategory();cats[i]=card;card.Shell.Margin=new Thickness(0,0,i<2?14:0,0);card.Open.Click+=(_,_)=>{if(selected!=snapshots.Length-1)return;var s=snapshots[selected];candidateFilter="全部";purposeFilters.Clear();if(ix<s.Groups.Length)purposeFilters.Add(s.Groups[ix].Category);typeFilters.Clear();candidateQuery="";scanSetupOpen=false;GoScan();};Put(catGrid,card.Shell,i);}Put(bottom,catGrid,1);Grid.SetRow(catGrid,1);Add(bottom);
        bool? compactBottom=null;
        void ReflowBottom(){
            if(bottom.ActualWidth<=0)return;
            bool compact=bottom.ActualWidth<1240;
            if(compactBottom==compact)return;compactBottom=compact;
            Grid.SetColumn(leftHead,0);Grid.SetColumnSpan(leftHead,compact?2:1);
            Grid.SetColumn(miniGrid,0);Grid.SetColumnSpan(miniGrid,compact?2:1);miniGrid.Margin=new Thickness(0,0,compact?0:DesignTokens.Space,compact?22:0);
            Grid.SetRow(rightHead,compact?2:0);Grid.SetColumn(rightHead,compact?0:1);Grid.SetColumnSpan(rightHead,compact?2:1);
            Grid.SetRow(catGrid,compact?3:1);Grid.SetColumn(catGrid,compact?0:1);Grid.SetColumnSpan(catGrid,compact?2:1);
        }
        bottom.SizeChanged+=(_,_)=>ReflowBottom();
        var further=new WrapPanel{Margin=new Thickness(0,10,0,0)};Add(further);
        void Update(int index){
            selected=index;var s=snapshots[index];bool live=index==snapshots.Length-1;bool has=s.LowBytes.HasValue;var capacity=s.Drives.Sum(d=>d.Capacity);var available=s.Drives.Sum(d=>d.Free);double used=capacity>0?Math.Clamp((double)(capacity-available)/capacity,0,1):0;
            string context=live?(has?"最近扫描 "+scan?.Time.ToString("HH:mm"):"当前容量 · 未扫描"):(s.Time.ToString("MM/dd HH:mm")+(s.Incomplete?" · 部分快照":" · 历史快照"));
            intro.Children[0].SetValue(TextBlock.TextProperty,"空间概览  /  "+context);
            topValues[0].Set((s.Drives.Length.ToString(),""),Token("Ink"),motion);topValues[1].Set(capacity>0?((used*100).ToString("0",CultureInfo.InvariantCulture),"%"):("--",""),Token("Ink"),motion);topValues[2].Set(CountValue(has?s.Files:null),Token("Ink"),motion);topValues[3].Set(CountValue(has?s.Skipped:null),Token("Ink"),motion);
            scopeDetail.Text=s.Drives.Length+" 个本地磁盘";safetyState.Text=has?(live?"候选已测量":"历史快照"):"尚未扫描";safetyHint.Text=live?(has?"查看候选项目":"等待扫描结果"):"历史快照";
            freeValue.Set(DisplayValue(available),Token("HeroInk"),motion);freeValue.Root.ToolTip=Size(available);freeDetail.Text="可用 "+Size(available)+" / "+Size(capacity);freeGraph.SetDrives(s.Drives);freeFoot.Text="磁盘已用 "+used.ToString("P0")+" · 按容量分段";
            lowValue.Set(DisplayValue(s.LowBytes),Token("HeroInk"),motion);lowValue.Root.ToolTip=has?Size(s.LowBytes!.Value):"未扫描";lowDetail.Text=has?(s.Incomplete?"部分扫描 · 仅已测候选":"已测 "+Size(s.LowBytes!.Value)+" · 待复核"):"完成扫描后显示真实空间";
            long low=s.LowBytes??0,review=s.ReviewBytes??0;lowGraph.SetRatio(has&&low+review>0?(double)low/(low+review):null,motion);lowFoot.Text=has?"另有 "+Size(review)+" 人工确认":"建议删除占比 · 暂无数据";
            state.Text=!live?(s.Incomplete?"部分快照":"历史快照"):scanning!=null?"扫描中":cleaning!=null?"正在核验":has?(s.Incomplete?"部分结果":"扫描完成"):"尚未扫描";
            taskDetail.Text=has?$"{s.Files:N0} 个文件 · 跳过 {s.Skipped:N0} 项":live?"快速检查常见缓存与安装残留":"历史快照只读";
            var actionText=live?(scanning!=null?"查看扫描":"开始扫描"):"返回当前";action.Content=ArrowLabel(actionText);AutomationProperties.SetName(action,actionText);taskRail.SetRatio(capacity>0?used:null);
            int driveCount=Math.Min(s.Drives.Length,4);
            double[] Trend(string drive)=>snapshots.Take(index+1).Select(a=>a.Drives.FirstOrDefault(d=>d.Name.Equals(drive,StringComparison.OrdinalIgnoreCase))).Where(d=>d!=null&&d.Capacity>0).Select(d=>Math.Clamp((double)(d!.Capacity-d.Free)/d.Capacity,0,1)).ToArray();
            if(driveCount>0)for(int i=0;i<driveCount;i++){
                var d=s.Drives[i];var name=d.Name.TrimEnd('\\')+" 盘";SetMini(mini[i],name,"可用",true,DisplayValue(d.Free,true),CapacitySummary(d.Free,d.Capacity),"disk",Trend(d.Name),d.Capacity>0);mini[i].Shell.ToolTip=d.Name+" "+d.Label+" · "+Size(d.Free)+" 可用";
            }
            for(int i=driveCount;i<4;i++){
                int k=i-driveCount;
                if(k==0)SetMini(mini[i],"已用比例",capacity>0?"实测":"待发现",false,capacity>0?((used*100).ToString("0",CultureInfo.InvariantCulture),"%"):("--",""),Size(capacity-available)+" 已用","chart",snapshots.Take(index+1).Where(a=>a.Drives.Sum(d=>d.Capacity)>0).Select(a=>1-a.Drives.Sum(d=>(double)d.Free)/a.Drives.Sum(d=>(double)d.Capacity)).ToArray(),capacity>0);
                else if(k==1)SetMini(mini[i],"人工确认",has?"复核":"待扫描",false,DisplayValue(s.ReviewBytes,true),has?Size(review)+" 已测":"等待扫描结果","shield",has&&low+review>0?new[]{(double)review/(low+review)}:Array.Empty<double>(),has&&low+review>0);
                else if(k==2)SetMini(mini[i],"扫描文件",has?"已测":"待扫描",false,CountValue(has?s.Files:null),has?s.Files.ToString("N0")+" 个已查文件":"未扫描","search",Array.Empty<double>(),false);
                else SetMini(mini[i],"候选类别",has?"已测":"待扫描",false,CountValue(has?s.Groups.Length:null),has?"按候选组统计":"扫描后显示","cache",Array.Empty<double>(),false);
                mini[i].Shell.ToolTip=null;
            }
            further.Children.Clear();
            foreach(var d in s.Drives.Skip(4)){
                var card=CreateMini();card.Shell.Width=174;card.Shell.Height=miniHeight;card.Shell.Margin=new Thickness(0,0,10,10);SetMini(card,d.Name+" 盘","可用",true,DisplayValue(d.Free,true),CapacitySummary(d.Free,d.Capacity),"disk",Trend(d.Name),d.Capacity>0);further.Children.Add(card.Shell);
            }
            further.Visibility=further.Children.Count>0?Visibility.Visible:Visibility.Collapsed;
            string[] placeholders={"应用缓存","旧安装包","视频与录像"};
            for(int i=0;i<3;i++){
                var c=cats[i];var exists=i<s.Groups.Length;var g=exists?s.Groups[i]:null;var name=g?.Category??placeholders[i];c.Title.Text=name;c.Title.ToolTip=name;var kind=CategoryIcon(name);c.Icon.SetKind(kind);
                bool hasArt=kind is "cache" or "archive" or "video";
                if(hasArt)c.Watermark.Source=LoadArt(kind);
                c.Watermark.Visibility=hasArt?Visibility.Visible:Visibility.Collapsed;
                string label=g?.Risk switch{"低风险"=>"建议删除","需确认"=>"人工确认",null=>has?"无项目":"待扫描",_=>g.Risk};bool emphasized=label=="建议删除";var bt=(TextBlock)c.Badge.Child;bt.Text=label;bt.Foreground=Token(emphasized?"ChipInk":"Ink");c.Badge.Background=Token(emphasized?"Chip":"ControlGlass");
                c.Caption.Text=g!=null?Size(g.Bytes)+" · "+g.Count+" 项":has?"未发现候选":"等待实际扫描";c.Caption.ToolTip=c.Caption.Text;
                c.Open.IsEnabled=live&&(!has||exists);AutomationProperties.SetName(c.Open,"查看 "+name);c.Shell.ToolTip=g!=null?g.Category+" · "+g.Risk+" · "+Size(g.Bytes):"未扫描，不提供虚构数据";
            }
        }
        timeline.SelectionChanged+=Update;timeline.Select(selected);
    }
}
