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
  return name;
 }
 public static string Header(string original,string item,int count,double amount,float distance,int anchor,bool unique,bool locked,string price){
  int k=original.LastIndexOf("###m",StringComparison.Ordinal);
  string suffix=k<0?"":original.Substring(k);
  string title=anchor<0 && !unique ? "符文未解析，暂时无法预测":"暂无匹配配方";
  if(!string.IsNullOrEmpty(item))
   title=string.Concat(locked?"已锁定  ":"",Label(item)," ×",count.ToString())+
    (amount>0 ? "  ·  约 "+price:"  ·  暂无报价");
  if(original.StartsWith("▶ ",StringComparison.Ordinal))title="▶ "+title;
  return string.Concat(title,"  ·  距离 ",distance.ToString("0"),suffix);
 }
}
