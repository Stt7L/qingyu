using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;

namespace ClearSpace.App;

public partial class MainWindow {
    DispatcherTimer? menuTimer;
    Border? menuSurface;
    int menuGeneration;
    bool menuPinned;
    bool MenuOpen=>QuickMenuLayer.Visibility==Visibility.Visible;
    bool PointerInSettings(){
        var pt=Mouse.GetPosition(SettingsButton);
        return pt.X>=0&&pt.Y>=0&&pt.X<=SettingsButton.ActualWidth&&pt.Y<=SettingsButton.ActualHeight;
    }
    void WireQuickMenu(){
        menuTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
        menuTimer.Tick+=(_,_)=>{
            menuTimer.Stop();
            if(MenuOpen){if(!menuPinned&&menuSurface?.IsMouseOver!=true&&!PointerInSettings())HideQuickMenu();}
            else if(SettingsButton.IsMouseOver&&IsActive)ShowQuickMenu();
        };
        void Schedule(int ms){menuTimer.Stop();menuTimer.Interval=TimeSpan.FromMilliseconds(ms);menuTimer.Start();}
        SettingsButton.MouseEnter+=(_,_)=>Schedule(160);
        SettingsButton.MouseLeave+=(_,_)=>Schedule(260);
        QuickMenuLayer.MouseMove+=(_,_)=>{if(MenuOpen&&!menuPinned&&menuSurface?.IsMouseOver!=true&&!PointerInSettings()){if(!menuTimer.IsEnabled)Schedule(240);}else menuTimer.Stop();};
        SettingsButton.Click+=(_,_)=>{menuTimer.Stop();ShowQuickMenu(true);};
        QuickMenuLayer.PreviewMouseDown+=(_,e)=>{if(menuSurface?.IsMouseOver!=true){HideQuickMenu(true);e.Handled=true;}};
        QuickMenuLayer.SizeChanged+=(_,_)=>PositionQuickMenu();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape&&MenuOpen){HideQuickMenu(true);SettingsButton.Focus();e.Handled=true;}};
        Deactivated+=(_,_)=>HideQuickMenu(true);
        Closed+=(_,_)=>{menuTimer.Stop();HideQuickMenu(true);};
        AutomationProperties.SetHelpText(SettingsButton,"点击或悬停显示外观快捷菜单；全部设置位于菜单底部");
    }
    void PositionQuickMenu(){
        if(menuSurface==null||Canvas.ActualWidth<=0)return;
        var position=SettingsButton.TransformToAncestor(Canvas).Transform(new Point(0,SettingsButton.ActualHeight));
        double right=Math.Max(24,Canvas.ActualWidth-position.X-SettingsButton.ActualWidth);
        menuSurface.Margin=new Thickness(0,position.Y+9,right,0);
    }
    void ShowQuickMenu(bool keyboard=false){
        if(cleanupConfirmation!=null)return;
        if(keyboard){menuPinned=true;menuTimer?.Stop();}
        if(MenuOpen&&menuSurface!=null){menuGeneration++;MotionKit.Fade(menuSurface,1,150);if(menuSurface.RenderTransform is TranslateTransform existing)MotionKit.Tween(existing,TranslateTransform.YProperty,0,200);return;}
        var heading=T("快捷设置",16,null,true);heading.Margin=new Thickness(2,0,0,4);
        var desc=Sub("外观与交互");desc.Margin=new Thickness(2,0,0,10);
        var p=V(heading,desc);
        Grid ChoiceContent(string title,string symbol,UIElement control){
            var content=new Grid();content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(25)});content.ColumnDefinitions.Add(new ColumnDefinition());content.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var glyph=ImageIcon(symbol,17);glyph.SetResourceReference(Border.BackgroundProperty,"Accent");Put(content,glyph,0);
            var label=T(title,13);label.VerticalAlignment=VerticalAlignment.Center;label.Margin=new Thickness(7,0,0,0);Put(content,label,1);
            Put(content,control,2);return content;
        }
        void AddToggle(string title,string symbol,bool current,Action<bool> action){
            var toggle=new GlassSwitch{IsChecked=current,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
            AutomationProperties.SetName(toggle,title);
            var row=new Border{Child=ChoiceContent(title,symbol,toggle),CornerRadius=new CornerRadius(20),Padding=new Thickness(12,8,12,8),MinHeight=44,Margin=new Thickness(0,4,0,4),Cursor=Cursors.Hand};
            row.SetResourceReference(Border.BackgroundProperty,"ButtonSurface");
            // The row label is also clickable without double-toggling a direct switch click.
            row.MouseLeftButtonUp+=(_,e)=>{if(!toggle.IsMouseOver){toggle.IsChecked=toggle.IsChecked!=true;e.Handled=true;}};
            toggle.Checked+=(_,_)=>action(true);toggle.Unchecked+=(_,_)=>action(false);p.Children.Add(row);
        }
        AddToggle("深色外观","moon",dark,Theme);
        AddToggle("减少动态效果","motion",!motion,v=>{SetMotion(!v);RefreshMotionVisuals();});
        AddToggle("玻璃材质","cache",glass,v=>{glass=v;Theme(dark);});
        var arrow=ImageIcon("chevron",11);arrow.SetResourceReference(Border.BackgroundProperty,"Muted");
        var all=Btn("",()=>RequestPage(5));all.Content=ChoiceContent("全部设置","settings",arrow);all.HorizontalContentAlignment=HorizontalAlignment.Stretch;all.Padding=new Thickness(12,8,12,8);all.MinHeight=44;all.Margin=new Thickness(0,4,0,4);all.SetResourceReference(Button.BackgroundProperty,"ButtonSurface");AutomationProperties.SetName(all,"全部设置");p.Children.Add(all);
        var layers=new Grid();
        var caster=new Border{Tag="MenuDepth",CornerRadius=new CornerRadius(28),Background=DesignTokens.BrushOf(dark?"#17221E":"#D6DAD2"),IsHitTestVisible=false,Opacity=.63,
            Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=DesignTokens.ColorOf(dark?"#000C0A":"#4F6059"),BlurRadius=27,ShadowDepth=9,Direction=270,Opacity=.68,RenderingBias=System.Windows.Media.Effects.RenderingBias.Quality}};
        layers.Children.Add(caster);
        var face=new Border{Padding=new Thickness(18),CornerRadius=new CornerRadius(28),BorderThickness=new Thickness(1.2),Child=p};face.SetResourceReference(Border.BackgroundProperty,"PopupSurface");face.SetResourceReference(Border.BorderBrushProperty,"HeroRim");layers.Children.Add(face);
        menuSurface=new Border{Width=284,CornerRadius=new CornerRadius(28),Child=layers,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top};
        menuSurface.MouseEnter+=(_,_)=>{menuTimer?.Stop();menuGeneration++;MotionKit.Fade(menuSurface,1,150);};
        menuSurface.MouseLeave+=(_,_)=>{if(!menuPinned&&menuTimer!=null){menuTimer.Stop();menuTimer.Interval=TimeSpan.FromMilliseconds(240);menuTimer.Start();}};
        QuickMenuLayer.Children.Clear();QuickMenuLayer.Children.Add(menuSurface);PositionQuickMenu();
        QuickMenuLayer.Visibility=Visibility.Visible;menuGeneration++;
        menuSurface.Opacity=MotionKit.Active?0:1;var t=new TranslateTransform(0,MotionKit.Active?-6:0);menuSurface.RenderTransform=t;
        MotionKit.Fade(menuSurface,1,180);MotionKit.Tween(t,TranslateTransform.YProperty,0,260,spring:true);
        if(keyboard)Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>p.Children.OfType<Border>().Select(b=>b.Child).OfType<Grid>().SelectMany(g=>g.Children.OfType<GlassSwitch>()).FirstOrDefault()?.Focus()));
    }
    async void HideQuickMenu(bool immediate=false){
        menuTimer?.Stop();menuPinned=false;int generation=++menuGeneration;if(!MenuOpen)return;
        if(!immediate&&MotionKit.Active&&menuSurface!=null){
            MotionKit.Fade(menuSurface,0,140);
            if(menuSurface.RenderTransform is TranslateTransform t)MotionKit.Tween(t,TranslateTransform.YProperty,-5,140);
            await Task.Delay(155);if(generation!=menuGeneration)return;
        }
        QuickMenuLayer.Visibility=Visibility.Collapsed;QuickMenuLayer.Children.Clear();menuSurface=null;
    }
}
