using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
namespace ClearSpace.App;

// The reference proportions are measured at ~1000 x 580 and scaled to this desktop frame.
internal static class DesignTokens {
    public const string FontName="HarmonyOS Sans SC, Microsoft YaHei UI";
    public const double WindowRadius=36, Radius=28, HeroRadius=30, TileRadius=30, MiniRadius=23, RailRadius=32, ControlRadius=19, Space=18, PagePadding=30;
    public const double DepthBlur=17, DepthOffset=4, DepthOpacity=.16, HeroDepthOpacity=.20;
    public const int MotionFast=150, MotionPage=280, MotionDot=340, MotionTimeline=360;
    public static readonly FontWeight Headline=FontWeights.Light, Body=FontWeights.Normal, Emphasis=FontWeights.Medium;
    public static Color ColorOf(string s)=>(Color)ColorConverter.ConvertFromString(s);
    public static SolidColorBrush BrushOf(string s){var b=new SolidColorBrush(ColorOf(s));b.Freeze();return b;}
    public static Brush Resource(string key)=>(Brush)Application.Current.Resources[key];
    public static void Apply(bool dark,bool glass,Grid ambient,Border shell){
        var r=Application.Current.Resources;
        var colors=dark
          ? new Dictionary<string,string>{{"Ink","#F6F4EF"},{"Muted","#C3CCC7"},{"Accent","#B5E4B8"},{"AccentInk","#102B1E"},{"Surface","#88303B3A"},{"ButtonSurface","#684D6260"},{"NavSelected","#8F52625E"},{"PopupSurface","#F037433F"},{"ChartTrack","#456878"},{"ChartActive","#A9D5A8"},{"RiskLow","#A8E0B5"},{"RiskReview","#F8CF91"},{"RiskProtected","#BDC8D3"},{"RiskUnknown","#B6B8C1"},{"HeroInk","#FFFDF4"},{"HeroHeader","#FFFDF4"},{"HeroTrack","#38FFFFFF"},{"ControlGlass","#584D6260"},{"Chip","#80DCE6B3"},{"ChipInk","#142B1D"},{"IconTile","#544D6260"}}
          : new Dictionary<string,string>{{"Ink","#202623"},{"Muted","#42544A"},{"Accent","#385E4D"},{"AccentInk","#FFFFFF"},{"Surface","#8AFFFFFF"},{"ButtonSurface","#9EFFFFFF"},{"NavSelected","#F5FFFFFF"},{"PopupSurface","#F7FCFCFA"},{"ChartTrack","#28616F6C"},{"ChartActive","#516D55"},{"RiskLow","#357957"},{"RiskReview","#986127"},{"RiskProtected","#65778B"},{"RiskUnknown","#767E7A"},{"HeroInk",glass?"#FFFDF5":"#243D31"},{"HeroHeader",glass?"#FFFDF5":"#243D31"},{"HeroTrack",glass?"#42FFFFFF":"#28616F6C"},{"ControlGlass","#A6FFFFFF"},{"Chip","#E0E95F"},{"ChipInk","#373E17"},{"IconTile","#8EFFFFFF"}};
        foreach(var v in colors)r[v.Key]=BrushOf(v.Value);
        r["SwitchOn"]=BrushOf(dark?"#DEE8DF":"#282828");
        r["SwitchOff"]=BrushOf(dark?"#52615B":"#B8BDB9");
        r["SwitchThumb"]=BrushOf("#FFFEFC");r["SwitchOnThumb"]=BrushOf(dark?"#202A25":"#FFFFFF");
        r["Outline"]=Rim(dark,false);r["HeroRim"]=Rim(dark,true);r["WindowEdge"]=Rim(dark,true);
        r["Surface"]=glass?Glass(dark):BrushOf(dark?"#34403C":"#F3F4F1");
        r["TableHeaderSurface"]=glass?Linear(dark?"#6A52635F":"#87FFFFFF",dark?"#38323E39":"#34FFFFFF"):BrushOf(dark?"#3A4843":"#E8ECE7");
        r["InsetSurface"]=glass?Linear(dark?"#5D4E5F5A":"#B5FFFFFF",dark?"#30303B3A":"#8AFFFFFF"):BrushOf(dark?"#3D4845":"#FFFFFF");
        ambient.Background=BrushOf(dark?"#263132":"#DFDFDD");ambient.Children.Clear();
        if(glass){
            if(dark){Wash(ambient,"#A4526650",.13,.76,.70,.80);Wash(ambient,"#8F505B73",.94,.89,.74,.85);Wash(ambient,"#80775848",.55,.05,.55,.66);}
            else{
                Wash(ambient,"#E3DCC4AA",.54,.05,.64,.64);
                Wash(ambient,"#C9E7C0CA",.98,.08,.59,.70);
                Wash(ambient,"#DDB1C0AB",.03,.86,.74,.74);
                Wash(ambient,"#DCBDC9D9",.96,.87,.75,.78);
                Wash(ambient,"#53E9E2D7",.40,.35,.60,.58);
                Wash(ambient,"#4FF4F5F0",.03,.02,.40,.45);
            }
        }
        shell.Background=Brushes.Transparent;shell.BorderBrush=Brushes.Transparent;
    }
    public static Brush Linear(string top,string bottom){var b=new LinearGradientBrush(ColorOf(top),ColorOf(bottom),new Point(.1,0),new Point(.9,1));b.Freeze();return b;}
    static Brush Glass(bool dark)=>dark?Linear("#8B53605C","#61303D3A"):Linear("#9CFFFFFF","#75FFFFFF");
    static Brush Rim(bool dark,bool bright){
        var b=new LinearGradientBrush{StartPoint=new Point(.05,0),EndPoint=new Point(.84,1)};
        b.GradientStops.Add(new GradientStop(ColorOf(dark?"#80FFFFFF":bright?"#FAFFFFFF":"#F1FFFFFF"),0));
        b.GradientStops.Add(new GradientStop(ColorOf(dark?"#51FFFFFF":bright?"#DBFFFFFF":"#B9FFFFFF"),.55));
        b.GradientStops.Add(new GradientStop(ColorOf(dark?"#32FFFFFF":bright?"#BAFFFFFF":"#A0FFFFFF"),1));b.Freeze();return b;
    }
    static RadialGradientBrush Radial(string center,double x,double y,double rx,double ry,double plateau=.86){
        var c=ColorOf(center);
        var b=new RadialGradientBrush{Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=rx,RadiusY=ry,MappingMode=BrushMappingMode.RelativeToBoundingBox};
        b.GradientStops.Add(new GradientStop(c,0));b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(c.A*plateau),c.R,c.G,c.B),.38));b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(c.A*.48),c.R,c.G,c.B),.67));b.GradientStops.Add(new GradientStop(Color.FromArgb(0,c.R,c.G,c.B),1));b.Freeze();return b;
    }
    static void Wash(Grid g,string center,double x,double y,double rx,double ry)=>g.Children.Add(new Rectangle{Fill=Radial(center,x,y,rx,ry),IsHitTestVisible=false});
    static Brush Layers(params Brush[] brushes){
        var rect=new RectangleGeometry(new Rect(0,0,1,1));var group=new DrawingGroup();
        foreach(var b in brushes)group.Children.Add(new GeometryDrawing(b,null,rect));
        var drawing=new DrawingBrush(group){Stretch=Stretch.Fill};drawing.Freeze();return drawing;
    }
    public static Brush Hero(bool green,bool dark,bool glass){
        if(!glass)return BrushOf(dark?(green?"#305441":"#59483C"):(green?"#DCE8D4":"#F4D9C4"));
        if(green){
            return Layers(BrushOf(dark?"#66674E":"#D7C28C"),
                Radial("#EDE6AD5B",.16,.03,.70,.50),
                Radial("#C8A7B979",.67,.96,.82,.70),
                Radial("#FC42783E",.31,.75,.69,.62,.95),
                Radial("#CC285D2F",.37,.67,.51,.48,.90),
                Linear("#20FFFFFF","#08FFFFFF"));
        }
        return Layers(BrushOf(dark?"#575A62":"#BFC3CA"),
            Radial("#F2D5A273",.14,.96,.64,.67),
            Radial("#D5E9B98D",.52,.60,.68,.73),
            Radial("#FCEE893C",.52,.59,.58,.66,.96),
            Radial("#B0EA7C35",.55,.57,.44,.47,.92),
            Linear("#0DFFFFFF","#05FFFFFF"));
    }
    public static Brush Pink(bool dark,bool glass)=>!glass?BrushOf(dark?"#61464B":"#EAD1D5"):Layers(BrushOf(dark?"#77565F":"#EAC8CF"),Radial("#E9E98096",.52,.54,.72,.70,.91),Radial("#E6E76288",.52,.49,.45,.55,.85),Linear("#28FFFFFF","#18FFFFFF"));
}
