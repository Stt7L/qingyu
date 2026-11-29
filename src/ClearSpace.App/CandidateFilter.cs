using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace ClearSpace.App;

public partial class MainWindow {
    sealed record FacetChoice(string Label,int Count,string Kind);
    Border? candidateFilterSurface;
    Button? candidateFilterAnchor;
    ScrollViewer? candidateFilterScroll;
    void WireCandidateFilter(){
        CandidateFilterLayer.PreviewMouseDown+=(_,e)=>{
            if(candidateFilterSurface?.IsMouseOver!=true){CloseCandidateFilter(true);e.Handled=true;}
        };
        CandidateFilterLayer.SizeChanged+=(_,_)=>PositionCandidateFilter();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape&&candidateFilterSurface!=null){CloseCandidateFilter(true);e.Handled=true;}};
        Deactivated+=(_,_)=>CloseCandidateFilter();
    }
    void PositionCandidateFilter(){
        if(candidateFilterAnchor==null||candidateFilterSurface==null||candidateFilterScroll==null||!candidateFilterAnchor.IsLoaded)return;
        var p=candidateFilterAnchor.TranslatePoint(new Point(0,candidateFilterAnchor.ActualHeight),Canvas);
        double width=candidateFilterSurface.Width;
        double below=Canvas.ActualHeight-p.Y-27,above=p.Y-candidateFilterAnchor.ActualHeight-27;
        bool lower=below>=250||below>=above;
        double maxHeight=Math.Min(455,Math.Max(170,lower?below:above));
        candidateFilterScroll.MaxHeight=Math.Max(72,maxHeight-140);
        candidateFilterSurface.Margin=new Thickness(0);candidateFilterSurface.Measure(new Size(width,maxHeight));
        var height=Math.Min(maxHeight,candidateFilterSurface.DesiredSize.Height);
        // Prefer a scrollable list immediately below the trigger, move above only when there is insufficient room.
        double x=Math.Clamp(p.X+candidateFilterAnchor.ActualWidth-width,18,Math.Max(18,Canvas.ActualWidth-width-18));
        double y=lower?p.Y+9:p.Y-candidateFilterAnchor.ActualHeight-height-9;
        y=Math.Clamp(y,18,Math.Max(18,Canvas.ActualHeight-height-18));
        candidateFilterSurface.Margin=new Thickness(x,y,0,0);
    }
    void CloseCandidateFilter(bool focus=false){
        var anchor=candidateFilterAnchor;
        candidateFilterAnchor=null;candidateFilterSurface=null;candidateFilterScroll=null;
        CandidateFilterLayer.Visibility=Visibility.Collapsed;CandidateFilterLayer.Children.Clear();
        if(focus&&anchor?.IsLoaded==true)anchor.Focus();
    }
    void OpenCandidateFilter(Button anchor,string title,bool types,FacetChoice[] options,HashSet<string> selected,Action update){
        if(ReferenceEquals(candidateFilterAnchor,anchor)){CloseCandidateFilter(true);return;}
        CloseCandidateFilter();HideQuickMenu(true);candidateFilterAnchor=anchor;
        var heading=T(title,18,null,true);heading.Margin=new Thickness(0,0,0,3);
        var caption=Sub("可同时选择多个分类");
        var header=V(heading,caption);
        var list=new StackPanel{Margin=new Thickness(0,2,3,0)};
        var choices=new Dictionary<string,CheckBox>();
        bool syncing=false;
        var reset=Btn("全部",()=>{});reset.Margin=new Thickness(0);reset.MinHeight=33;
        AutomationProperties.SetName(reset,types?"显示全部文件类型":"显示全部用途");
        var done=Btn("完成",()=>CloseCandidateFilter(true),true);done.Margin=new Thickness(0);done.MinWidth=76;done.MinHeight=36;
        var selectedText=Txt("",12,false,true);selectedText.VerticalAlignment=VerticalAlignment.Center;
        void Sync(){
            syncing=true;try{foreach(var option in choices)option.Value.IsChecked=selected.Contains(option.Key);reset.IsEnabled=selected.Count>0;selectedText.Text=selected.Count==0?"全部":$"已选 {selected.Count} 类";}
            finally{syncing=false;}
        }
        reset.Click+=(_,_)=>{selected.Clear();Sync();update();};
        foreach(var option in options){
            var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(26)});row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            FrameworkElement icon=types?new Image{Source=FileTypeIcons.Get(FileKinds.Representative(option.Label),option.Label),Width=21,Height=21,VerticalAlignment=VerticalAlignment.Center}:ImageIcon(option.Kind,18,Token("Accent"));
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);Put(row,icon,0);
            var label=Txt(option.Label,13);label.Margin=new Thickness(6,0,5,0);label.VerticalAlignment=VerticalAlignment.Center;label.ToolTip=option.Label;Put(row,label,1);
            var n=Txt(option.Count.ToString("N0"),12,false,true);n.VerticalAlignment=VerticalAlignment.Center;Put(row,n,2);
            var toggle=new CheckBox{Style=(Style)FindResource("CandidateFacetStyle"),Content=row,Margin=new Thickness(0,2,0,2),IsChecked=selected.Contains(option.Label)};
            AutomationProperties.SetName(toggle,(types?"文件类型 ":"文件用途 ")+option.Label);
            choices.Add(option.Label,toggle);
            toggle.Checked+=(_,_)=>{if(syncing)return;selected.Add(option.Label);Sync();update();};
            toggle.Unchecked+=(_,_)=>{if(syncing)return;selected.Remove(option.Label);Sync();update();};
            list.Children.Add(toggle);
        }
        if(options.Length==0)list.Children.Add(Sub("该筛选没有候选项"));
        var listScroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=330};
        candidateFilterScroll=listScroll;
        var top=new Grid();top.ColumnDefinitions.Add(new ColumnDefinition());top.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});Put(top,header,0);Put(top,reset,1);reset.VerticalAlignment=VerticalAlignment.Top;
        var footer=new Grid{Margin=new Thickness(0,9,0,0)};footer.ColumnDefinitions.Add(new ColumnDefinition());footer.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});Put(footer,selectedText,0);Put(footer,done,1);
        var body=V(top,new Border{Height=8},listScroll,footer);
        var layers=new Grid();
        layers.Children.Add(new Border{CornerRadius=new CornerRadius(25),Background=DesignTokens.BrushOf(dark?"#192822":"#CDD6CB"),Opacity=.72,IsHitTestVisible=false,
            Effect=new DropShadowEffect{Color=DesignTokens.ColorOf(dark?"#000C0A":"#53635E"),BlurRadius=28,ShadowDepth=8,Direction=270,Opacity=.7,RenderingBias=RenderingBias.Quality}});
        layers.Children.Add(new Border{Tag="CandidateFacetGlass",Padding=new Thickness(15),CornerRadius=new CornerRadius(25),BorderBrush=Token("HeroRim"),BorderThickness=new Thickness(1),Background=Token("PopupSurface"),Child=body});
        candidateFilterSurface=new Border{Width=318,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Child=layers};
        CandidateFilterLayer.Children.Add(candidateFilterSurface);CandidateFilterLayer.Visibility=Visibility.Visible;Sync();PositionCandidateFilter();
        MotionKit.Enter(candidateFilterSurface,0,5);Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>choices.Values.FirstOrDefault()?.Focus()));
    }
}
