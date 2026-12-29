using Mono.Cecil;
using Mono.Cecil.Cil;
var resolver=new DefaultAssemblyResolver();
resolver.AddSearchDirectory(args[0]);resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
using var mod=ModuleDefinition.ReadModule(Path.Combine(args[0],"Plugins/RunecraftHelper/RunecraftHelper.dll"),new ReaderParameters{AssemblyResolver=resolver});
var core=mod.Types.Single(x=>x.Name=="RunecraftHelperCore");
var opts=mod.Types.Single(x=>x.Name=="RunecraftHelperSettings");
if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(mod.FileName)))!="655EE6918629B63A423018D5BAE9390B3B29FFDDD0424B70B2658D0257DFF5D9")throw new Exception("Not the verified 1.0.8 release");
using var self=ModuleDefinition.ReadModule(typeof(RewardUI.Captions).Assembly.Location);
var source=self.Types.Single(t=>t.Name=="Captions");
var dest=new TypeDefinition("RewardUI","Captions",source.Attributes,mod.TypeSystem.Object);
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
var enabled=opts.Fields.Single(f=>f.Name=="ShowMonolithRewards");
enabled.CustomAttributes.Remove(enabled.CustomAttributes.Single(x=>x.AttributeType.Name=="JsonIgnoreAttribute"));
var settings=core.Methods.Single(m=>m.Name=="DrawSettings");
var reward=core.Methods.Single(m=>m.Name=="DrawMonolithRewardsWindow");
var ui=core.Methods.Single(m=>m.Name=="DrawUI");
var cfg=(FieldReference)ui.Body.Instructions.Single(i=>i.Offset==0x7d).Operand;
MethodReference imgui(string n,int cnt)=>mod.GetMemberReferences().OfType<MethodReference>().First(m=>m.DeclaringType.Name=="ImGui"&&m.Name==n&&m.Parameters.Count==cnt);
void Before(MethodDefinition m,Instruction original,params Instruction[] ins){
 var il=m.Body.GetILProcessor();foreach(var i in ins)il.InsertBefore(original,i);
}
var begin=settings.Body.Instructions[0];
Before(settings,begin,Instruction.Create(OpCodes.Ldstr,"显示巨碑奖励预测窗口###localMonolithRewards"),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,cfg),Instruction.Create(OpCodes.Ldflda,enabled),Instruction.Create(OpCodes.Call,imgui("Checkbox",2)),Instruction.Create(OpCodes.Pop));
var ctor=opts.Methods.Single(m=>m.IsConstructor&&!m.IsStatic);
Before(ctor,ctor.Body.Instructions.Last(),Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Stfld,enabled));
var body=reward.Body;
Instruction At(int offset)=>body.Instructions.Single(i=>i.Offset==offset);
var v=body.Variables;var view=core.NestedTypes.Single(t=>t.Name=="MonoView");
var cand=core.NestedTypes.Single(t=>t.Name=="MonoCand");
var item=new VariableDefinition(mod.TypeSystem.String);var qty=new VariableDefinition(mod.TypeSystem.Int32);
v.Add(item);v.Add(qty);
var map=new Dictionary<string,string>{
 ["Monolith Rewards"]="巨碑奖励###Monolith Rewards",["  anchor not resolved (station unavailable)"]="  未读到巨碑的基准符文，暂时无法推算奖励。",["Copy for bug report"]="复制诊断报告",["Reward"]="奖励",["Unit, "]="单价 / ",["Total, "]="合计 / ",["(nothing above threshold)"]="未达到价格门槛",["x"]="数量"};
foreach(var i in body.Instructions)
 if(i.Operand is string s && map.TryGetValue(s,out var rep))i.Operand=rep;
var vec=(MethodReference)At(0x18).Operand;
Before(reward,At(0x31),Instruction.Create(OpCodes.Ldc_R4,16f),Instruction.Create(OpCodes.Ldc_R4,70f),Instruction.Create(OpCodes.Newobj,vec),Instruction.Create(OpCodes.Ldc_I4_4),Instruction.Create(OpCodes.Call,imgui("SetNextWindowPos",2)));
Before(reward,At(0x192),Instruction.Create(OpCodes.Ldnull),Instruction.Create(OpCodes.Stloc,item),Instruction.Create(OpCodes.Ldc_I4_0),Instruction.Create(OpCodes.Stloc,qty));
Instruction L(VariableDefinition x)=>Instruction.Create(OpCodes.Ldloc,x);
Instruction Field(TypeDefinition type,string name)=>Instruction.Create(OpCodes.Ldfld,type.Fields.Single(f=>f.Name==name));
Instruction[] Capture()=>[L(v[15]),Field(cand,"Reward"),Instruction.Create(OpCodes.Stloc,item),L(v[15]),Field(cand,"Count"),Instruction.Create(OpCodes.Stloc,qty)];
Before(reward,At(0x1b6),[L(item),Instruction.Create(OpCodes.Brtrue,At(0x1b6)),..Capture()]);
Before(reward,At(0x1d1),[Instruction.Create(OpCodes.Dup),L(v[10]),Instruction.Create(OpCodes.Ble_Un,At(0x1d1)),..Capture()]);
Before(reward,At(0x4a8),L(item),L(qty),L(v[10]),L(v[9]),Field(view,"Distance"),L(v[9]),Field(view,"AnchorIdx"),L(v[9]),Field(view,"IsUnique"),L(v[9]),Field(view,"IsRerolled"),Instruction.Create(OpCodes.Ldarg_0),L(v[10]),Instruction.Create(OpCodes.Call,core.Methods.Single(m=>m.Name=="FormatPriceShort")),L(v[9]),Field(view,"HoleCount"));
MethodDefinition Helper(string name)=>dest.Methods.Single(m=>m.Name==name);
At(0x4a8).OpCode=OpCodes.Nop;
At(0x4a9).Operand=Helper("Header");
At(0x64).Operand="附近有 8 孔以上的巨碑。打开符形组合后可复制诊断报告。";
// Carry the host's existing recipe visibility flag into the panel.
var caller=core.Methods.Single(m=>m.Name=="DrawMonolithRewards");
reward.Parameters.Add(new ParameterDefinition(mod.TypeSystem.Boolean));
Before(caller,caller.Body.Instructions.Single(i=>i.Operand==reward),Instruction.Create(OpCodes.Ldarg_1));
Before(reward,At(0x38),Instruction.Create(OpCodes.Ldarg_1));
At(0x38).Operand=Helper("BeginPanel");
At(0x526).Operand=0f;
foreach(var (offset,units) in new[]{(0x551,2.6f),(0x56d,4.8f),(0x589,4.8f)}){
 At(offset).Operand=units;
 Before(reward,At(offset+5),Instruction.Create(OpCodes.Call,Helper("Col")));
}
foreach(int offset in new[]{0x66a,0x693,0x6c1,0x6e5})At(offset).Operand=Helper("Right");
// Preserve fractional ex values in the compact formatter.
var fmt=core.Methods.Single(m=>m.Name=="FormatAmountShort");
var fmtBranch=fmt.Body.Instructions.Single(i=>i.Offset==0x2b);
var whole=(Instruction)fmtBranch.Operand;
var decimalPath=fmtBranch.Next;
fmtBranch.OpCode=OpCodes.Brfalse_S;
fmtBranch.Operand=decimalPath;
Before(fmt,decimalPath,Instruction.Create(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Ldc_R8,1d),Instruction.Create(OpCodes.Bge_S,whole));
// Reserve a right-aligned price column outside the in-game reward text.
var overlay=core.Methods.Single(m=>m.Name=="DrawOverlay");
Before(overlay,overlay.Body.Instructions.Single(i=>i.Offset==0x505),
 L(overlay.Body.Variables[43]),L(overlay.Body.Variables[41]),Instruction.Create(OpCodes.Call,Helper("PriceInset")),Instruction.Create(OpCodes.Add));
At(0x602).Operand=Helper("DetailName");
foreach(var i in body.Instructions){
 if(i.OpCode.OperandType!=OperandType.ShortInlineBrTarget)continue;
 i.OpCode=(OpCode)typeof(OpCodes).GetField(i.OpCode.Code.ToString()[..^2]).GetValue(null);
}
mod.Write(args[1]);
Console.WriteLine("Built integrated RunecraftHelper 1.0.8");
