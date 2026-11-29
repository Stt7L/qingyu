using ClearSpace.Core;
using System.ComponentModel;

namespace ClearSpace.App;

/// <summary>Independent, guarded check state for a single scan snapshot.</summary>
public sealed class CandidateRow(Candidate item, Action changed) : INotifyPropertyChanged {
    public Candidate Item { get; }=item;
    public string Name=>Item.Name;
    public string FileType {get;}=FileKinds.TypeOf(item);
    public string Extension=>System.IO.Path.GetExtension(Item.Path);
    public System.Windows.Media.ImageSource FileIcon=>FileTypeIcons.Get(Extension,FileType);
    public string SizeText=>Item.Allocated.HasValue?Item.AllocatedText:Item.LogicalText+" · 未测";
    public long SortSize=>Item.Allocated??Item.Logical;
    public string SizeHint=>Item.Allocated.HasValue?"磁盘占用 "+Item.AllocatedText+" · 文件大小 "+Item.LogicalText:"文件大小 "+Item.LogicalText+" · 磁盘占用未测量";
    public string Path=>Item.Path;
    public Rule Rule=>Item.Rule;
    public string RiskLabel=>Item.RiskLabel;
    public long Logical=>Item.Logical;
    public string LogicalText=>Item.LogicalText;
    public long? Allocated=>Item.Allocated;
    public string AllocatedText=>Item.AllocatedText;
    public DateTime ModifiedUtc=>Item.ModifiedUtc;
    public string ModifiedText=>Item.ModifiedText;
    public bool CanSelect=>Item.CanRecycle;
    public string SelectHint=>CanSelect?(Rule.Risk==Risk.Review?"人工确认用途后清理":"勾选加入清理计划"):"保护项、共享文件或身份未核实，不可清理";
    bool isChecked;
    public event PropertyChangedEventHandler? PropertyChanged;
    public bool IsChecked {
        get=>isChecked;
        set { var next=value&&CanSelect;if(next==isChecked)return;isChecked=next;PropertyChanged?.Invoke(this,new(nameof(IsChecked)));changed(); }
    }
}

public sealed class CandidateSelection {
    public ScanResult Result {get;}
    public CandidateRow[] Rows {get;}
    public Candidate[] Checked=>Rows.Where(r=>r.IsChecked&&r.CanSelect).Select(r=>r.Item).ToArray();
    public event Action? Changed;
    bool batching;
    public CandidateSelection(ScanResult result){
        Result=result;
        Rows=result.Candidates.DistinctBy(c=>c.Path,StringComparer.OrdinalIgnoreCase).Select(c=>new CandidateRow(c,Notify)).ToArray();
    }
    void Notify(){if(!batching)Changed?.Invoke();}
    void Batch(Action act){batching=true;try{act();}finally{batching=false;Notify();}}
    public void SetLowRisk(IEnumerable<CandidateRow> visible)=>Batch(()=>{foreach(var row in visible.Where(r=>r.Rule.Risk==Risk.Low&&r.CanSelect))row.IsChecked=true;});
    public void SetVisible(IEnumerable<CandidateRow> visible,bool value=true)=>Batch(()=>{foreach(var row in visible.Where(r=>r.CanSelect))row.IsChecked=value;});
    public void Clear()=>Batch(()=>{foreach(var row in Rows)row.IsChecked=false;});
}
