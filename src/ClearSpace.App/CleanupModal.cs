using ClearSpace.Core;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ClearSpace.App;

public partial class MainWindow {
    TaskCompletionSource<bool>? cleanupConfirmation;
    Border? cleanupModalCard;
    IInputElement? cleanupPreviousFocus;

    void WireCleanupModal(){
        CleanupModalLayer.SizeChanged+=(_,_)=>FitCleanupModal();
        PreviewKeyDown+=(_,e)=>{if(cleanupConfirmation!=null&&e.Key==Key.Escape){e.Handled=true;DismissCleanupModal(false);}};
    }
    void FitCleanupModal(){
        if(cleanupModalCard==null)return;
        cleanupModalCard.Width=Math.Min(790,Math.Max(1,Canvas.ActualWidth-72));
        cleanupModalCard.Height=Math.Min(625,Math.Max(1,Canvas.ActualHeight-64));
    }
    Task<bool> ConfirmCleanupAsync(Candidate[] allowed){
        if(cleanupConfirmation!=null)return Task.FromResult(false);
        ++requestSerial;pendingPage=-1;ClearOutgoing();HideQuickMenu(true);CloseCandidateFilter();
        var completion=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        cleanupConfirmation=completion;cleanupPreviousFocus=Keyboard.FocusedElement;
        int reviewCount=allowed.Count(c=>c.Rule.Risk==Risk.Review);
        var heading=Rows(24,44,26);
        Row(heading,CardHeading("确认清理计划","shield",strong:true),0);
        Row(heading,T("移入回收站",30,null,true),1);
        Row(heading,Sub("清理前请检查下面全部已勾选文件（包括其他筛选中的文件）。"),2);
        var header=ActionHeader();Put(header,heading,0);
        var close=Btn("",()=>DismissCleanupModal(false));close.Content=ImageIcon("close",13,Token("Ink"));close.Width=34;close.Height=34;close.Padding=new Thickness(0);close.Margin=new Thickness(0);close.VerticalAlignment=VerticalAlignment.Top;MotionKit.SetButtonRadius(close,new CornerRadius(17));AutomationProperties.SetName(close,"关闭清理确认");Put(header,close,1);
        var summary=Columns(1,1.3,1);
        Border Summary(string label,string value){
            var tile=V(Sub(label),T(value,21,null,true));tile.Margin=new Thickness(1);
            return new Border{Background=Token("InsetSurface"),CornerRadius=new CornerRadius(16),Padding=new Thickness(13,9,13,9),Child=tile};
        }
        var total=Summary("所选项目",$"{allowed.Length:N0} 项");total.Margin=new Thickness(0,0,10,0);Put(summary,total,0);
        var bytes=Summary("已测分配",Size(allowed.Sum(c=>c.Allocated??0)));bytes.Margin=new Thickness(0,0,10,0);Put(summary,bytes,1);
        Put(summary,Summary("人工确认",$"{reviewCount:N0} 项"),2);
        var notice=Sub("移入回收站后仍可能占用空间，不会自动清空回收站。执行时会逐项复核文件身份、时间、大小及运行状态；不提权、不强制删除。");notice.TextWrapping=TextWrapping.Wrap;
        var plan=new DataGrid{Tag="CleanupPlanGrid",ItemsSource=allowed.Select(c=>new CandidateRow(c,()=>{})).ToArray(),SelectionUnit=DataGridSelectionUnit.FullRow,SelectionMode=DataGridSelectionMode.Single,RowHeight=38,ColumnHeaderHeight=38};
        GridCol(plan,"文件名","Name",1.5);RiskCol(plan);GridCol(plan,"大小","SizeText",.85,"SortSize");GridCol(plan,"完整路径","Path",2.75);
        var table=PanelGlass(plan,7,18,Token("InsetSurface"));table.Margin=new Thickness(0,9,0,10);
        var cancel=Btn("取消",()=>DismissCleanupModal(false));cancel.MinWidth=92;cancel.MinHeight=42;AutomationProperties.SetName(cancel,"取消清理");
        var confirm=Btn("确认移入回收站",()=>DismissCleanupModal(true),true);confirm.MinWidth=160;confirm.MinHeight=42;confirm.Margin=new Thickness(0);confirm.IsEnabled=reviewCount==0;AutomationProperties.SetName(confirm,"确认移入回收站");
        var footer=V();if(reviewCount>0){
            var ackText=T("我已核实需要人工确认的文件用途，允许移入回收站",13);ackText.TextWrapping=TextWrapping.Wrap;
            var ack=new CheckBox{Style=(Style)FindResource("CandidateFacetStyle"),Content=ackText,Margin=new Thickness(0,0,0,10)};
            AutomationProperties.SetName(ack,"确认需复核文件用途");ack.Checked+=(_,_)=>confirm.IsEnabled=true;ack.Unchecked+=(_,_)=>confirm.IsEnabled=false;footer.Children.Add(ack);
        }
        var footerRow=H(cancel,confirm);footerRow.HorizontalAlignment=HorizontalAlignment.Right;footer.Children.Add(footerRow);
        var layout=new Grid();foreach(var height in new[]{GridLength.Auto,GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})layout.RowDefinitions.Add(new RowDefinition{Height=height});
        summary.Margin=new Thickness(0,12,0,10);Row(layout,header,0);Row(layout,summary,1);Row(layout,notice,2);Row(layout,table,3);Row(layout,footer,4);
        var layers=new Grid();
        layers.Children.Add(new Border{Background=DesignTokens.BrushOf(dark?"#192420":"#CDD6CB"),CornerRadius=new CornerRadius(32),IsHitTestVisible=false,Effect=new DropShadowEffect{Color=DesignTokens.ColorOf(dark?"#000B08":"#34493E"),ShadowDepth=10,BlurRadius=40,Opacity=.48,Direction=270}});
        layers.Children.Add(new Border{Tag="CleanupModalGlass",CornerRadius=new CornerRadius(32),Background=Token("PopupSurface"),BorderBrush=Token("HeroRim"),BorderThickness=new Thickness(1),Padding=new Thickness(24),Child=layout});
        cleanupModalCard=new Border{Child=layers,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        KeyboardNavigation.SetTabNavigation(cleanupModalCard,KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(cleanupModalCard,KeyboardNavigationMode.Cycle);
        CleanupModalLayer.Background=DesignTokens.BrushOf(dark?"#7508100D":"#3F26372C");CleanupModalLayer.Children.Add(cleanupModalCard);
        AppBackdrop.IsHitTestVisible=false;AppBackdrop.IsEnabled=false;
        AppBackdrop.Effect=new BlurEffect{Radius=12,RenderingBias=RenderingBias.Performance};
        CleanupModalLayer.Visibility=Visibility.Visible;FitCleanupModal();MotionKit.Enter(cleanupModalCard,0,8);
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,new Action(()=>{if(ReferenceEquals(cleanupConfirmation,completion))cancel.Focus();}));
        return completion.Task;
    }
    void DismissCleanupModal(bool accepted,bool restoreFocus=true){
        if(cleanupConfirmation==null)return;
        var completion=cleanupConfirmation;cleanupConfirmation=null;
        CleanupModalLayer.Visibility=Visibility.Collapsed;CleanupModalLayer.Children.Clear();cleanupModalCard=null;
        AppBackdrop.Effect=null;AppBackdrop.IsEnabled=true;AppBackdrop.IsHitTestVisible=true;
        if(restoreFocus&&cleanupPreviousFocus is UIElement element&&element.IsVisible&&element.IsEnabled)element.Focus();
        cleanupPreviousFocus=null;completion.TrySetResult(accepted);
    }
}
