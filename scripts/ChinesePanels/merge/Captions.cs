using ImGuiNET;
using System.Numerics;
using System;
namespace RewardUI;
public static class Captions
{
 public static string Label(string name) {
  if(name=="Perfect Jeweller's Orb")return "完美工匠石";
  if(name=="Greater Jeweller's Orb")return "高阶工匠石";
  if(name=="Lesser Jeweller's Orb")return "低阶工匠石";
  if(name=="Exalted Orb")return "崇高石";
  if(name=="Divine Orb")return "神圣石";
  if(name=="Vaal Orb")return "瓦尔宝珠";
  if(name=="Chaos Orb")return "混沌石";
  if(name=="Orb of Chance")return "机会石";
  if(name=="Mirror of Kalandra")return "卡兰德的魔镜";
  if(name=="Orb of Alchemy")return "点金石";
  if(name=="Regal Orb")return "富豪石";
  if(name=="5x Random Currency")return "随机通货";
  if(name=="Krillson's Bay Key")return "克里尔森海湾钥匙";
  if(name=="Rare [Rarity|Unique] Item")return "稀有传奇物品";
  if(name=="Uncut Skill Gem")return "未切割技能宝石";
  if(name=="Uncut Spirit Gem")return "未切割精神宝石";
  if(name=="Uncut Support Gem")return "未切割辅助宝石";
  if(name=="Verisium Pile")return "维里西矿堆";
  if(name=="Very Rare [Rarity|Unique] item")return "极稀有传奇物品";
  if(name=="[Rarity|Unique] Amulet")return "传奇项链";
  if(name=="[Rarity|Unique] Belt")return "传奇腰带";
  if(name=="[Rarity|Unique] Body Armour")return "传奇胸甲";
  if(name=="[Rarity|Unique] Boots")return "传奇长靴";
  if(name=="[Rarity|Unique] Bow")return "传奇弓";
  if(name=="[Rarity|Unique] Crossbow")return "传奇弩";
  if(name=="[Rarity|Unique] Focus")return "传奇法器";
  if(name=="[Rarity|Unique] Gloves")return "传奇手套";
  if(name=="[Rarity|Unique] Helmet")return "传奇头盔";
  if(name=="[Rarity|Unique] Jewellery")return "传奇首饰";
  if(name=="[Rarity|Unique] One Hand Mace")return "传奇单手锤";
  if(name=="[Rarity|Unique] Quarterstaff")return "传奇长杖";
  if(name=="[Rarity|Unique] Quiver")return "传奇箭袋";
  if(name=="[Rarity|Unique] Ring")return "传奇戒指";
  if(name=="[Rarity|Unique] Sceptre")return "传奇权杖";
  if(name=="[Rarity|Unique] Shield")return "传奇盾牌";
  if(name=="[Rarity|Unique] Spear")return "传奇长矛";
  if(name=="[Rarity|Unique] Staff")return "传奇法杖";
  if(name=="[Rarity|Unique] Sword")return "传奇剑";
  if(name=="[Rarity|Unique] Talisman")return "传奇护符";
  if(name=="[Rarity|Unique] Two Hand Mace")return "传奇双手锤";
  if(name=="[Rarity|Unique] Wand")return "传奇魔杖";
  return name;
 }

 public static float Scale() => Math.Clamp(ImGui.GetIO().DisplaySize.Y/1080f,1f,1.5f);
 public static float Width() => Math.Min(ImGui.GetIO().DisplaySize.X-20, Math.Max(384,ImGui.GetFontSize()*24)*Scale());
 public static bool BeginPanel(string title,ImGuiWindowFlags flags,bool recipes){
  var screen=ImGui.GetIO().DisplaySize;
  float width=Width();
  ImGui.SetNextWindowSizeConstraints(new Vector2(width,0),new Vector2(width,screen.Y*.82f));
  if(recipes){
   title="巨碑奖励###Monolith Recipe Rewards";
   ImGui.SetNextWindowPos(new Vector2(Math.Min(screen.X-width-10,screen.Y*.80f),44*Scale()),ImGuiCond.Always);
  }
  bool show=ImGui.Begin(title,flags);
  ImGui.SetWindowFontScale(Scale());
  return show;
 }
 public static void Right(string value){
  float pad=ImGui.GetContentRegionAvail().X-ImGui.CalcTextSize(value).X;
  if(pad>0)ImGui.SetCursorPosX(ImGui.GetCursorPosX()+pad);
  ImGui.TextUnformatted(value);
 }
 // Keep the left edge of a wide price outside the in-game item name.
 public static float PriceInset(Vector2 priceSize,float scale)=>Math.Max(88*scale,priceSize.X+24*scale);
 public static float Col(float units)=>units*ImGui.GetFontSize();
 public static void DetailName(string name){
  ImGui.PushTextWrapPos(ImGui.GetCursorPosX()+ImGui.GetContentRegionAvail().X);
  ImGui.TextUnformatted(Label(name));
  ImGui.PopTextWrapPos();
 }
 public static string Fit(string name,string suffix,float width){
  if(ImGui.CalcTextSize(name+suffix).X<=width)return name+suffix;
  float available=width-ImGui.CalcTextSize("…"+suffix).X;
  int n=Math.Min(name.Length,32);
  while(n>0 && ImGui.CalcTextSize(name.Substring(0,n)).X>available)n--;
  if(n>0 && char.IsHighSurrogate(name[n-1]))n--;
  return name.Substring(0,n)+"…"+suffix;
 }
 public static bool Header(string original,string item,int count,double amount,float distance,int anchor,bool unique,bool locked,string price,int holes){
  int k=original.LastIndexOf("###m",StringComparison.Ordinal);
  string id=k<0?"##"+original:original.Substring(k);
  string name=anchor<0 && !unique ? "符文未解析":"暂无匹配配方";
  string qty="";
  if(!string.IsNullOrEmpty(item)){
   name=(locked?"已锁定  ":"")+Label(item);
   qty=" ×"+count.ToString();
  }
  if(original.StartsWith("▶ ",StringComparison.Ordinal))name="▶ "+name;
  string cost=amount>0?"约 "+price:"暂无报价";
  string dist="距离 "+distance.ToString("0");
  string badge=holes>0?holes.ToString()+" 孔":"? 孔";
  ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,new Vector2(6,7));
  ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing,new Vector2(6,8));
  uint ink=ImGui.GetColorU32(ImGuiCol.Text);
  ImGui.PushStyleColor(ImGuiCol.Text,0xffe1d5ccu);
  bool open=ImGui.CollapsingHeader(id);
  ImGui.PopStyleColor();
  ImGui.PopStyleVar(2);
  var min=ImGui.GetItemRectMin(); var max=ImGui.GetItemRectMax();
  float em=ImGui.GetFontSize(), y=(min.Y+max.Y-em)*.5f;
  float left=min.X+1.55f*em,right=max.X-.45f*em;
  float priceWidth=ImGui.CalcTextSize(cost).X, distWidth=ImGui.CalcTextSize(dist).X;
  float mid=right-Math.Max(em*5.9f,priceWidth+.55f*em);
  var dl=ImGui.GetWindowDrawList();
  bool gold=holes==9;
  dl.AddRectFilled(new Vector2(left,min.Y+3),new Vector2(left+em*2.55f,max.Y-3),gold?0xff30edffu:0xff54463bu,em*.24f);
  dl.AddText(new Vector2(left+(2.55f*em-ImGui.CalcTextSize(badge).X)/2,y),gold?0xff102032u:0xfff8ede3u,badge);
  float x=left+3.0f*em, limit=mid-Math.Max(4.85f*em,distWidth+.4f*em);
  string caption=Fit(name,qty,limit-x);
  dl.PushClipRect(new Vector2(x,min.Y),new Vector2(Math.Max(x,limit),max.Y),true);
  dl.AddText(new Vector2(x,y),0xfff6f0ebu,caption);
  dl.PopClipRect();
  dl.AddText(new Vector2(mid-distWidth,y),0xffe1d5ccu,dist);
  dl.AddText(new Vector2(right-priceWidth,y),ink,cost);
  if(ImGui.IsItemHovered() && caption!=name+qty)ImGui.SetTooltip(name+qty);
  return open;
 }
}
