using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace RailSim {
 // Separate imagined VL85-style analogue cab. This is a game interface; scale readings
 // show game speed/power/brake commands, not real equipment measurements.
 internal sealed class Vl85Cab35:IDisposable {
 const float Pixels=3200f;readonly List<Mesh> owned=new List<Mesh>();readonly Transform root,fascia,letters;
 readonly Material green,olive,dark,steel,cream,orange,red,needleMat,body,contactA,contactB;
 readonly Transform speed,power,brake,throttle,brakeHandle,reverser;readonly Text speedText,powerText,brakeText,reverseText,pantoText;
 readonly Light dome;int oldSpeed=-1,oldPower=-1,oldBrake=-1;bool valuesReady,oldReverse,oldLamp,oldA,oldB;
 static Transform Child(Transform p,string name){var t=new GameObject(name).transform;t.SetParent(p,false);return t;}
 // The cab is created lazily and can be reopened repeatedly. Own its eleven mutable materials per cab,
 // rather than keeping them in the global Art lifetime for every trip ever started.
 readonly List<Material> cabinMaterials=new List<Material>(11);
 Material Finish(string key,Color colour,float metallic,float smoothness){
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=key,color=colour};
  m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smoothness);cabinMaterials.Add(m);return m;
 }
 Material Emitting(string key,Color colour,float amount){
  var m=Finish(key,Color.black,0,.08f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",colour.linear*amount);return m;
 }
 internal Vl85Cab35(Transform owner,bool rear){
 root=Child(owner,rear?"ВЛ85 · задняя игровая кабина":"ВЛ85 · передняя игровая кабина");
 root.localPosition=new Vector3(0,0,0);root.localRotation=Quaternion.Euler(0,rear?180:0,0);
 green=Finish("ВЛ85 кабинет · эмаль",new Color(.247f,.328f,.265f),0,.29f);
 olive=Finish("ВЛ85 кабинет · вставка",new Color(.38f,.43f,.35f),0,.29f);
 dark=Finish("ВЛ85 · бакелит",new Color(.075f,.083f,.073f),0,.18f);
 steel=Finish("ВЛ85 · канты",new Color(.55f,.56f,.49f),0,.42f);
 cream=Emitting("ВЛ85 · деления",new Color(.87f,.82f,.62f),.27f);
 orange=Finish("ВЛ85 · рукоять тормоза",new Color(.52f,.22f,.12f),0,.3f);
 red=Emitting("ВЛ85 · сектор",new Color(.74f,.235f,.12f),.55f);
 needleMat=Emitting("ВЛ85 · стрелка",new Color(1f,.77f,.31f),.74f);
 body=Finish("ВЛ85 · рабочая поверхность",new Color(.29f,.36f,.29f),0,.30f);
 contactA=Emitting("ВЛ85 · контакт секции A",new Color(.23f,.76f,.28f),0);contactB=Emitting("ВЛ85 · контакт секции Б",new Color(.23f,.76f,.28f),0);
 // Coordinates measured within actual donor cabin. No opaque overlay in window ray.
 fascia=Child(root,"Наклонная панель ВЛ85");fascia.localPosition=new Vector3(.40f,2.965f,9.945f);fascia.localRotation=Quaternion.Euler(18f,0,0);
 var shell=new CabGeometry(owned);
 shell.Plate(green,Vector3.zero,new Vector3(1.76f,.404f,.060f),.038f,.009f);
 shell.Plate(olive,new Vector3(.185f,.005f,-.034f),new Vector3(1.23f,.315f,.012f),.022f,.005f);
 shell.Plate(dark,new Vector3(-.655f,0,-.038f),new Vector3(.405f,.318f,.014f),.019f,.004f);
 for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2) shell.Disc(steel,new Vector3(x*.838f,y*.166f,-.039f),.010f,.008f,.002f);
 speed=Gauge(shell,.36f,.018f,.119f,"Скорость",12);power=Gauge(shell,-.055f,.022f,.099f,"Тяга",10);brake=Gauge(shell,.655f,.022f,.099f,"Тормоз",10);
 // Two discrete contact lenses and guarded switches, housed together in an actual raised strip.
 for(int i=0;i<2;i++){float x=-.77f+i*.205f;shell.Disc(steel,new Vector3(x,.075f,-.045f),.025f,.012f,.004f);shell.Disc(i==0?contactA:contactB,new Vector3(x,.075f,-.058f),.018f,.014f,.004f);}
 for(int i=0;i<3;i++){float x=-.77f+i*.134f;shell.Plate(steel,new Vector3(x,-.077f,-.05f),new Vector3(.079f,.064f,.021f),.011f,.004f);shell.Plate(dark,new Vector3(x,-.076f,-.067f),new Vector3(.048f,.070f,.021f),.012f,.003f);}
 shell.Build(fascia,"Стрелочные приборы, контакты, крепёж",Vector3.zero);
 // Horizontal steel desk framing and apron fitted in front of the donor original shell.
 var desk=new CabGeometry(owned);var horizontal=Quaternion.Euler(90f,0,0);
 desk.Plate(body,new Vector3(.40f,2.758f,9.83f),new Vector3(1.75f,.45f,.055f),.031f,.008f,horizontal);
 desk.Plate(green,new Vector3(.40f,2.705f,9.70f),new Vector3(1.74f,.11f,.06f),.015f,.005f);
 foreach(float x in new[]{.02f,.96f,1.23f})desk.Plate(dark,new Vector3(x,2.795f,9.76f),new Vector3(x==1.23f?.16f:.25f,.23f,.022f),.026f,.003f,horizontal);
 desk.Build(root,"Стол и основания контроллеров",Vector3.zero);
 throttle=Lever("Контроллер тяги",new Vector3(.02f,2.815f,9.76f),false);brakeHandle=Lever("Рукоять тормоза",new Vector3(.96f,2.815f,9.76f),true);
 var rev=new CabGeometry(owned);rev.Rod(steel,new Vector3(0,.01f,0),new Vector3(0,.07f,0),.017f);rev.Plate(dark,new Vector3(0,.08f,-.035f),new Vector3(.08f,.036f,.105f),.017f,.006f);reverser=rev.Build(root,"Движущийся игровой реверсор",new Vector3(1.23f,2.815f,9.76f));
 var lc=new GameObject("Бортовые надписи",typeof(RectTransform),typeof(Canvas));lc.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
 var rt=lc.GetComponent<RectTransform>();rt.SetParent(fascia,false);rt.sizeDelta=new Vector2(1.83f,.43f)*Pixels;rt.localScale=Vector3.one/Pixels;rt.localPosition=Vector3.zero;letters=rt;
 Label("ВЛ85 • ИГРОВОЙ ПУЛЬТ",.18f,.155f,.023f,.52f);
 Label("СЕКЦИИ",-.67f,.136f,.018f,.32f);Label("А",-.77f,.038f,.017f,.10f);Label("Б",-.565f,.038f,.017f,.10f);
 Label("ТЯГА",-.055f,.132f,.021f,.23f);Label("км/ч",.36f,.149f,.022f,.28f);Label("ТОРМОЗ",.655f,.132f,.019f,.26f);
 Label("0",.294f,-.07f,.014f,.06f);Label("120",.428f,-.07f,.014f,.06f);
 speedText=Label("0",.36f,-.146f,.025f,.18f);
 powerText=Label("0%",-.055f,-.116f,.023f,.18f);brakeText=Label("0%",.655f,-.116f,.023f,.18f);
 reverseText=Label("ВПЕРЁД",-.655f,-.133f,.022f,.34f);pantoText=Label("А —  Б —",-.655f,-.005f,.016f,.34f);
 // One local, shadowless optional cab light, enabled only in the currently visible cab.
 var light=Child(root,"Лампа кабины");light.localPosition=new Vector3(.44f,3.72f,9.1f);dome=light.gameObject.AddComponent<Light>();dome.type=LightType.Point;dome.range=1.55f;dome.intensity=.62f;dome.color=new Color(1f,.85f,.63f);dome.shadows=LightShadows.None;dome.enabled=false;
 Visible(false);
 }
 Transform Gauge(CabGeometry g,float x,float y,float radius,string title,int ticks){
  Vector3 p=new Vector3(x,y,-.040f);g.Disc(steel,p,radius+.013f,.024f,.008f);g.Disc(dark,p+new Vector3(0,0,-.018f),radius,.015f,.004f);
  for(int i=0;i<=ticks;i++){float a=130f-260f*i/ticks;Quaternion q=Quaternion.Euler(0,0,a);
   bool big=i%2==0;Vector3 point=p+new Vector3(0,0,-.029f)+q*new Vector3(0,radius-(big?.018f:.013f),0);
   g.Plate(i==ticks?red:cream,point,new Vector3(big?.0045f:.0025f,big?.0175f:.009f,.003f),orientation:q);
  }
  var n=new CabGeometry(owned);n.Plate(needleMat,new Vector3(0,radius*.365f,0),new Vector3(.008f,radius*.88f,.005f),.001f);
  n.Disc(steel,Vector3.zero,.012f,.009f,.003f);return n.Build(fascia,"Стрелка "+title,p+new Vector3(0,0,-.035f));
 }
 Transform Lever(string title,Vector3 p,bool stop){
  var m=new CabGeometry(owned);m.Rod(steel,Vector3.zero,new Vector3(0,.122f,-.012f),.012f);
  if(stop)m.Rod(orange,new Vector3(-.064f,.12f,-.012f),new Vector3(.064f,.12f,-.012f),.025f);
  else m.Plate(dark,new Vector3(0,.132f,-.018f),new Vector3(.108f,.055f,.073f),.024f,.007f);
  return m.Build(root,title,p);
 }
 Text Label(string text,float x,float y,float h,float w){var o=new GameObject(text,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));var rt=o.GetComponent<RectTransform>();rt.SetParent(letters,false);rt.sizeDelta=new Vector2(w,h*1.35f)*Pixels;rt.localPosition=new Vector3(x,y,-.086f)*Pixels;var t=o.GetComponent<Text>();t.raycastTarget=false;t.font=Art.Font;t.fontSize=Mathf.RoundToInt(h*Pixels);t.color=new Color(.91f,.86f,.69f);t.alignment=TextAnchor.MiddleCenter;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.text=text;return t;}
 internal void Visible(bool value){root.gameObject.SetActive(value);dome.enabled=value&&oldLamp;}
 internal void Values(float kmh,float p,float b,bool backward,bool lamp,bool a,bool c){
  int sp=Mathf.RoundToInt(Mathf.Clamp(kmh,0,140)),pp=Mathf.RoundToInt(Mathf.Clamp01(p)*100),bb=Mathf.RoundToInt(Mathf.Clamp01(b)*100);
  if(sp!=oldSpeed){oldSpeed=sp;speed.localRotation=Quaternion.Euler(0,0,130f-260f*Mathf.Clamp01(sp/120f));speedText.text=sp.ToString();}
  if(pp!=oldPower){oldPower=pp;power.localRotation=Quaternion.Euler(0,0,130f-260f*pp/100f);powerText.text=pp+"%";throttle.localRotation=Quaternion.Euler(-26f+pp*.64f,0,0);}
  if(bb!=oldBrake){oldBrake=bb;brake.localRotation=Quaternion.Euler(0,0,130f-260f*bb/100f);brakeText.text=bb+"%";brakeHandle.localRotation=Quaternion.Euler(-29f+bb*.58f,0,0);}
  if(!valuesReady||oldReverse!=backward){oldReverse=backward;reverseText.text=backward?"НАЗАД":"ВПЕРЁД";reverser.localRotation=Quaternion.Euler(0,backward?35:-35,0);}
  if(!valuesReady||oldA!=a||oldB!=c){oldA=a;oldB=c;pantoText.text=(a?"А +":"А —")+"  "+(c?"Б +":"Б —");var tone=new Color(.20f,1.7f,.28f);contactA.SetColor("_EmissionColor",a?tone:Color.black);contactB.SetColor("_EmissionColor",c?tone:Color.black);}
  if(!valuesReady||oldLamp!=lamp){oldLamp=lamp;dome.enabled=lamp&&root.gameObject.activeSelf;foreach(var m in new[]{green,olive,dark,body}){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",lamp?m.color.linear*.16f:Color.black);}}
  valuesReady=true;
 }
 public void Dispose(){foreach(var m in cabinMaterials)if(m)UnityEngine.Object.Destroy(m);cabinMaterials.Clear();foreach(var m in owned)if(m)UnityEngine.Object.Destroy(m);if(root)UnityEngine.Object.Destroy(root.gameObject);}
 }
}
