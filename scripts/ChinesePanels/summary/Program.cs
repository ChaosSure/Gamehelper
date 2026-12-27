using Mono.Cecil;
using Mono.Cecil.Cil;
using var mod=ModuleDefinition.ReadModule(args[0]);
using var self=ModuleDefinition.ReadModule(typeof(SummaryUI.Labels).Assembly.Location);
var source=self.Types.Single(t=>t.Name=="Labels");
var dest=new TypeDefinition("SummaryUI","Labels",source.Attributes,mod.TypeSystem.Object);
mod.Types.Add(dest);
foreach(var s in source.Methods){
 var t=new MethodDefinition(s.Name,s.Attributes,mod.ImportReference(s.ReturnType));
 dest.Methods.Add(t);
 foreach(var p in s.Parameters)t.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,mod.ImportReference(p.ParameterType)));
 t.Body.InitLocals=s.Body.InitLocals;
 foreach(var local in s.Body.Variables)t.Body.Variables.Add(new VariableDefinition(mod.ImportReference(local.VariableType)));
 foreach(var i in s.Body.Instructions){
  if(i.Operand is MethodReference mr)i.Operand=mr.DeclaringType.FullName==source.FullName?dest.Methods.Single(m=>m.Name==mr.Name):mod.ImportReference(mr);
  if(i.Operand is FieldReference fr)i.Operand=mod.ImportReference(fr);
  if(i.Operand is TypeReference tr)i.Operand=mod.ImportReference(tr);
  if(i.Operand is VariableDefinition vd)i.Operand=t.Body.Variables[vd.Index];
  if(i.Operand is ParameterDefinition pd)i.Operand=t.Parameters[pd.Index];
  t.Body.Instructions.Add(i);
 }
}
var labels=new Dictionary<string,string>{
 ["STASH VALUE"]="仓库估价",["BACKPACK VALUE"]="背包估价",["Backpack"]="背包",["Active tab"]="当前仓库页",["Visible tab items"]="本页可见物品",["Waiting for tab data"]="正在读取仓库物品",["Waiting for backpack data"]="正在读取背包物品",["Market data unavailable"]="市场报价尚未加载",[" · subtotal"]=" · 小计",[" priced · "]=" 已估价 · ",["MOST VALUABLE"]="高价值物品",["x "]=" × ",
 ["Container value summaries##LootValuePlus"]="仓库及背包估价##LootValuePlus",["Active stash tab"]="当前仓库页",["Enable "]="启用",["Show panel"]="显示方式",["Keybind"]="快捷键",["Search keys"]="搜索按键",["Select a key to show this panel."]="请选择显示面板的按键。",["Customize##summary"]="自定义##summary",["Exalted"]="崇高石",["Chaos"]="混沌石",["Divine"]="神圣石",["Show priced / total items"]="显示已估价数量和总数",["Show stack quantities"]="显示堆叠数量",["Top items"]="高价值物品数量",["Top item currency"]="列表计价单位",["Horizontal"]="水平",["Vertical"]="垂直",["Panel width"]="面板宽度",["Font scale"]="字体缩放",["Padding"]="内边距",["Refresh interval (ms)"]="刷新间隔（毫秒）",["Show background and border"]="显示背景及边框",["Background color"]="背景颜色",["Background alpha (0–255)"]="背景不透明度（0–255）",["Text"]="正文颜色",["Accent"]="强调色",["Reset position"]="重置位置",[" units"]="单位",["Pixels (px)"]="像素",["Percent (%)"]="百分比",[" position (%)"]="位置（%）",[" position (px)"]="位置（像素）",["Always visible"]="始终显示",["Toggle"]="按键切换",["Hold"]="按住显示"};
var core=mod.Types.Single(t=>t.Name=="LootValuePlusCore");
var panel=core.Methods.Single(m=>m.Name=="DrawSummaryPanel");
foreach(var method in core.Methods.Where(m=>m.Name is "DrawSummaryPanel" or "DrawValueSummaries" or "DrawValueSummarySettings" or "DrawSummarySettings" or "DrawPositionAxis").Concat(mod.Types.Single(t=>t.Name=="SummaryHotkey").Methods.Where(m=>m.Name==".cctor"))){
 foreach(var i in method.Body.Instructions)
  if(i.OpCode==OpCodes.Ldstr&&labels.TryGetValue((string)i.Operand,out var value))i.Operand=value;
}
var il=panel.Body.GetILProcessor();
Instruction At(int off)=>panel.Body.Instructions.Single(i=>i.Offset==off);
var first=At(0xbb);
foreach(var i in new[]{
 Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Callvirt,(MethodReference)At(0xa3).Operand),
 Instruction.Create(OpCodes.Brfalse,first),Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Callvirt,(MethodReference)At(0xbc).Operand),Instruction.Create(OpCodes.Ldlen),Instruction.Create(OpCodes.Brtrue,first),
 Instruction.Create(OpCodes.Ldloc,panel.Body.Variables[4]),Instruction.Create(OpCodes.Ldstr,"当前物品暂无匹配报价"),Instruction.Create(OpCodes.Br,At(0x178))
})il.InsertBefore(first,i);
var name=panel.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="get_Name"&&r.DeclaringType.Name=="ValuedStack");
il.InsertAfter(name,Instruction.Create(OpCodes.Call,dest.Methods.Single(m=>m.Name=="Item")));
var price=core.Methods.Single(m=>m.Name=="SummaryPrice");
var fmt=price.Body.Instructions.Single(i=>i.Operand is MethodReference r&&r.Name=="FormatValue");
// Summary totals have their own full-precision display, independent of compact loot labels.
var numbers = price.Body.Instructions;
if(fmt.Offset!=0x22 || fmt.Previous.OpCode!=OpCodes.Ldc_I4_1) throw new InvalidDataException("Unexpected summary formatter");
var instance=numbers.Single(i=>i.Offset==0x14 && i.OpCode==OpCodes.Ldarg_0);
instance.OpCode=OpCodes.Nop;
fmt.Previous.OpCode=OpCodes.Nop;
fmt.Operand=dest.Methods.Single(m=>m.Name=="Units");
foreach(var i in panel.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))i.OpCode=(OpCode)typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2]).GetValue(null);

// Keep the normal English panel checks and extend recognition for localized clients.
var identify = core.Methods.Single(m=>m.Name=="IdentifySummaryPanel");
var labelStore = identify.Body.Instructions.Single(i=>i.Offset==0x58);
identify.Body.Instructions.Single(i=>i.Offset==0xe).Operand=700;
var idIL=identify.Body.GetILProcessor();
idIL.InsertBefore(labelStore,Instruction.Create(OpCodes.Ldloc_3));
idIL.InsertBefore(labelStore,Instruction.Create(OpCodes.Call,dest.Methods.Single(m=>m.Name=="PanelTitle")));
// If the tab contains a mixture of visible and virtualized slots, require a verified
// overlap before reporting a visible-only subtotal. Never assume all slots belong to it.
var sums=core.Methods.Single(m=>m.Name=="DrawValueSummaries");
var sumIL=sums.Body.GetILProcessor();
Instruction S(int offset)=>sums.Body.Instructions.Single(i=>i.Offset==offset);
var overlap = mod.ImportReference(typeof(HashSet<IntPtr>).GetMethod("Overlaps"));
var fail=S(0x347);
foreach(var op in new[]{
 Instruction.Create(OpCodes.Ldloc,sums.Body.Variables[18]),Instruction.Create(OpCodes.Brtrue,fail),
 Instruction.Create(OpCodes.Ldloc,sums.Body.Variables[20]),Instruction.Create(OpCodes.Brfalse,fail),
 Instruction.Create(OpCodes.Ldloc,sums.Body.Variables[19]),Instruction.Create(OpCodes.Ldloc,sums.Body.Variables[20]),
 Instruction.Create(OpCodes.Callvirt,overlap),Instruction.Create(OpCodes.Brtrue,S(0x36c))
})sumIL.InsertBefore(fail,op);
foreach(var i in sums.Body.Instructions.Where(i=>i.OpCode.OperandType==OperandType.ShortInlineBrTarget))i.OpCode=(OpCode)typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2]).GetValue(null);
// Defaults apply only when a user hasn't saved these fields.
var options = mod.Types.Single(t=>t.Name=="LootValuePlusSettings");
var ctor = options.Methods.Single(x=>x.IsConstructor && !x.IsStatic);
var inventory = options.Fields.Single(f=>f.Name=="InventorySummary");
var enabled = mod.Types.Single(t=>t.Name=="ValueSummarySettings").Fields.Single(f=>f.Name=="Enabled");
var showRunes = options.Fields.Single(f=>f.Name=="ShowRuneshapeOverlay");
var ret = ctor.Body.Instructions.Last();
var init = ctor.Body.GetILProcessor();
foreach(var op in new[]{Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,inventory),
 Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Stfld,enabled),
 Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Stfld,showRunes)})
 init.InsertBefore(ret,op);
mod.Write(args[1]);
