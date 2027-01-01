using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace RailSim {
 internal sealed class Ep20Interior39:IDisposable {
    internal readonly Transform Root;readonly RectTransform captions;
    readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
    readonly Transform[] targets=new Transform[12],pts=new Transform[5];
    readonly Vector3[] rests=new Vector3[12],localGrip=new Vector3[12];
    readonly static CabControl[] K={CabControl.Power,CabControl.Brake,CabControl.DoorOpen,CabControl.DoorClose,CabControl.Direction,CabControl.Emergency,CabControl.Horn,CabControl.Wipers,CabControl.Headlamps,CabControl.CabLamp,CabControl.Pantograph,CabControl.Whistle};
    readonly List<Mesh> owned=new List<Mesh>();readonly WetPane39 pane;readonly Text[] readout=new Text[11];
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();readonly MeshRenderer[] capRender=new MeshRenderer[12];
    readonly bool[] lit=new bool[12];int lastPower=-1,lastSpeed=-999,lastLimit=-1,lastBar=-1,lastCylinder=-1,lastDistance=-1,lastDir=-9,lastAsp=-9,lastDc=-9;
    static readonly Vector3 seat=new Vector3(.73f,1.485f,-.265f);
    static readonly Vector3 dialAxis=new Vector3(0,-.3746066f,.9271839f);
    static Material[] mats;
    readonly Dictionary<string,MeshFilter> filters=new Dictionary<string,MeshFilter>();bool detailed;
    internal Ep20Interior39(Transform cab){
        detailed=PlayerPrefs.GetInt("Ultra",1)!=0;var model=Resources.Load<StockModel>(detailed?"Ep20Cab39/Interior":"Ep20Cab39/InteriorMobile");
        if(!model || model.Parts==null || model.Parts.Length!=17)throw new InvalidOperationException("EP20-Duo2.glb: неполный пакет кабины.");
        if(mats==null||!mats[0])mats=Ep20Catalog39.Palette();
        Root=new GameObject("ЭП20 • новая авторская кабина").transform;Root.SetParent(cab,false);Root.localPosition=-seat;
        var board=new GameObject("Динамические надписи • общий атлас",typeof(RectTransform),typeof(Canvas));
        captions=(RectTransform)board.transform;captions.SetParent(Root,false);captions.localScale=Vector3.one/3200;
        board.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        foreach(var part in model.Parts){var p=new GameObject(part.Mesh.name).transform;p.SetParent(Root,false);p.localPosition=Ep20Catalog39.Pivot(p.name);nodes.Add(p.name,p);
            var mf=p.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=part.Mesh;filters.Add(part.Mesh.name,mf);var rd=p.gameObject.AddComponent<MeshRenderer>();var pal=new Material[part.Materials.Length];
            for(int j=0;j<pal.Length;j++){var s=part.Materials[j];if(!s.StartsWith("E39_",StringComparison.Ordinal))throw new InvalidOperationException(s);pal[j]=mats[int.Parse(s.Substring(4),System.Globalization.CultureInfo.InvariantCulture)];}
            rd.sharedMaterials=pal;rd.shadowCastingMode=ShadowCastingMode.Off;rd.receiveShadows=false;rd.lightProbeUsage=LightProbeUsage.Off;
            if(!Application.isEditor&&part.Mesh.isReadable)part.Mesh.UploadMeshData(true);
        }
        // Duo2 has no separate reverser key.
        var rev=Extra("Direction",new Vector3(.78f,.953f,.69f));
        string[] names={"Power","Brake","Open","Close","Direction","Emergency","Horn","Sweep","Head","Dome","Panto","Whistle"};
        for(int i=0;i<K.Length;i++){targets[i]=i==4?rev:nodes[names[i]];rests[i]=targets[i].localPosition;capRender[i]=targets[i].GetComponent<MeshRenderer>();}
        localGrip[0]=localGrip[1]=new Vector3(0,.129f,-.039f);localGrip[2]=localGrip[3]=localGrip[7]=localGrip[10]=new Vector3(0,.048f,0);
        for(int i=0;i<5;i++)pts[i]=nodes["Pointer"+i];
        Label("ДВЕРИ +",new Vector3(1.214f,.939f,.429f),.09f,.012f,90);
        Label("ДВЕРИ −",new Vector3(1.214f,.939f,.503f),.09f,.012f,90);
        Label("ЩЁТКИ",new Vector3(1.214f,.939f,.577f),.09f,.012f,90);
        Label("ПАНТ.",new Vector3(1.214f,.939f,.651f),.09f,.012f,90);
        Label("РЕВЕРС",new Vector3(.78f,.939f,.738f),.111f,.016f,90);
        Label("ЭКСТР.",new Vector3(1.215f,.939f,.307f),.09f,.012f,90);
        readout[0]=ScreenLabel(.603f,.170f,.079f,.020f,.060f);
        readout[1]=ScreenLabel(.723f,.245f,.092f,.012f);
        readout[2]=ScreenLabel(.723f,.170f,.093f,.012f);
        readout[3]=ScreenLabel(.723f,.145f,.093f,.012f);
        readout[4]=ScreenLabel(.723f,.120f,.093f,.012f);
        readout[5]=ScreenLabel(-.65f,.156f,.081f,.019f,.060f);
        readout[6]=ScreenLabel(.409f,.239f,.09f,.014f);
        readout[7]=ScreenLabel(.646f,.273f,.22f,.012f);
        readout[8]=ScreenLabel(.34f,.273f,.22f,.012f);
        readout[9]=ScreenLabel(.723f,.195f,.09f,.012f);
        readout[10]=ScreenLabel(.34f,.108f,.22f,.012f);
        SideVent72.Install(Root,1.419f,1.08f,1.91f,-.40f,.11f,.478f,0,.046f,.046f)
            .AssistantSeat(new Vector3(-.73f,0,-.265f));
        Extinguisher39.Put(Root,new Vector3(-1.28f,.045f,-.69f),Quaternion.Euler(0,68,0),.64f);
        pane=new WetPane39(Root,1.178f,1.156f,1.083f,1.153f,.683f);
    }
    internal void Detail(bool ultra){if(detailed==ultra)return;
        var model=Resources.Load<StockModel>(ultra?"Ep20Cab39/Interior":"Ep20Cab39/InteriorMobile");
        if(!model || model.Parts==null || model.Parts.Length!=17)return;
        foreach(var part in model.Parts){filters[part.Mesh.name].sharedMesh=part.Mesh;if(!Application.isEditor&&part.Mesh.isReadable)part.Mesh.UploadMeshData(true);}detailed=ultra;
    }
    Transform Extra(string name,Vector3 where){
        var g=new CabGeometry(owned);var m=mats[3];g.Plate(m,Vector3.zero,new Vector3(.086f,.024f,.052f),.008f,.003f);
        return g.Build(Root,name,where);
    }
    Text Label(string s,Vector3 where,float w,float h,float angle){
        var o=new GameObject("Панель: "+s,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));var rt=(RectTransform)o.transform;
        rt.SetParent(captions,false);rt.localPosition=where*3200;rt.localRotation=Quaternion.Euler(angle,0,0);
        rt.sizeDelta=new Vector2(w,h*1.35f)*3200;
        var t=o.GetComponent<Text>();t.font=Art.Font;t.fontSize=Mathf.RoundToInt(h*3200);t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.text=s;return t;
    }
    // Distances along the inclined display and out from its face, in metres.
    Text ScreenLabel(float x,float up,float w,float h,float depth=.048f){
        var pos=new Vector3(x,.949f,.735f)+Quaternion.Euler(22,0,0)*new Vector3(0,up,-depth);
        var t=Label("",pos,w,h,22);t.color=new Color(.65f,.99f,.85f);return t;
    }
    internal bool Display69(Camera eye,Vector2 point,out Vector3 target){
        var ray=eye.ScreenPointToRay(point);
        var tilt=Quaternion.Euler(22,0,0);
        Vector3 origin=Root.TransformPoint(new Vector3(0,.949f,.735f)+tilt*Vector3.back*.05f);
        var plane=new Plane(Root.rotation*tilt*Vector3.forward,origin);
        target=default;
        if(!plane.Raycast(ray,out float distance))return false;
        Vector3 local=Quaternion.Inverse(Root.rotation*tilt)*(ray.GetPoint(distance)-origin);
        if(local.y<.05f||local.y>.32f||Mathf.Abs(local.x)>.87f)return false;
        float x=local.x<-.45f?-.65f:local.x<.18f?local.x:local.x<.51f?.36f:.666f;
        target=origin+Root.rotation*tilt*new Vector3(x,.183f,0);
        return true;
    }
    internal Vector3 Grip69(int slot)=>targets[slot].TransformPoint(localGrip[slot]);
    internal bool Project(int slot,Camera eye,float scale,out CabControl kind,out DeskPatch30 patch){
        kind=CabControl.None;patch=default;if(slot<0||slot>=targets.Length||!Root.gameObject.activeInHierarchy||!eye||!(scale>0))return false;
        Vector3 c=targets[slot].TransformPoint(localGrip[slot]);Vector3 sp=eye.WorldToScreenPoint(c);if(sp.z<=eye.nearClipPlane||!Screen.safeArea.Contains(new Vector2(sp.x,sp.y)))return false;
        // Project the cap or handle grip itself. Keep small touch targets usable; choose nearest centre in overlaps.
        float w=slot<2?.060f:slot==4||slot==5?.043f:.020f,h=slot<2?.027f:.018f;
        Vector3 a=eye.WorldToScreenPoint(c+Root.right*w),b=eye.WorldToScreenPoint(c-Root.right*w);
        Vector3 v=slot<2?Root.up:Root.forward,lo=eye.WorldToScreenPoint(c-v*h),hi=eye.WorldToScreenPoint(c+v*h);
        if(lo.z<=eye.nearClipPlane||hi.z<=eye.nearClipPlane)return false;
        kind=K[slot];return DeskPatch30.Create(sp.x,sp.y,(a.x-b.x)*.5f,(a.y-b.y)*.5f,(hi.x-lo.x)*.5f,(hi.y-lo.y)*.5f,scale,out patch);
    }
    internal bool PhysicalHit(int slot,Camera eye,Vector2 point,out Vector3 hit,out float distance){
        hit=default;distance=0;if(!eye||slot<2||slot>=targets.Length||!Root.gameObject.activeInHierarchy||!Screen.safeArea.Contains(point))return false;
        Vector3 centre=targets[slot].TransformPoint(localGrip[slot])+Root.up*(slot==5?.016f:.008f);
        Ray ray=eye.ScreenPointToRay(new Vector3(point.x,point.y,0));float dp=Vector3.Dot(ray.direction,Root.up);
        if(dp>=-.00001f)return false;float d=Vector3.Dot(centre-ray.origin,Root.up)/dp;if(!(d>0))return false;
        var pos=ray.origin+ray.direction*d;var off=pos-centre;float a=Vector3.Dot(off,Root.right),b=Vector3.Dot(off,Root.forward);
        bool inFace=slot==4?Mathf.Abs(a)<=.042f&&Mathf.Abs(b)<=.025f:a*a+b*b<=(slot==5?.029f*.029f:.016f*.016f);
        if(!inFace)return false;hit=pos;distance=d;return true;
    }
    internal CabControl Pick(Camera eye,Vector2 pt,float scale){CabControl best=CabControl.None;float least=1.00021f;
        CabControl physical=CabControl.None;float nearest=float.MaxValue;
        for(int i=0;i<K.Length;i++){if(PhysicalHit(i,eye,pt,out _,out float d)&&d<nearest){nearest=d;physical=K[i];}
            if(Project(i,eye,scale,out var k,out var p)){var cost=p.Cost(pt.x,pt.y);if(cost<least){best=k;least=cost;}}}
        return best==CabControl.Power||best==CabControl.Brake||physical==CabControl.None?best:physical;
    }
    internal void Instruments(float kmh,float power,float brake,int direction,int limit,bool emergency,float cylinder,DoorPhase doors,Aspect aspect,bool night,float metresToStop,FleetDrive35 motion76=null){
        if(!Root.gameObject.activeInHierarchy)return;
        float pc=Mathf.Clamp01(power),bc=emergency?1:Mathf.Clamp01(brake),cy=Mathf.Clamp01(cylinder);
        targets[0].localRotation=Quaternion.Euler(pc*46f,0,0);targets[1].localRotation=Quaternion.Euler(bc*48f,0,0);
        int speed=Mathf.RoundToInt(Mathf.Abs(kmh));int bar=Mathf.RoundToInt((1-bc)*50f),cyl=Mathf.RoundToInt(cy*58f);
        if(speed!=lastSpeed){string s=speed.ToString("000");readout[0].text=readout[5].text=s;lastSpeed=speed;}
        if(limit!=lastLimit){readout[1].text="ОГР "+limit;lastLimit=limit;}
        if(lastBar!=bar){readout[2].text="ТМ "+(bar*.1f).ToString("0.0");readout[3].text="УР "+(bar*.1f).ToString("0.0");lastBar=bar;}
        if(lastCylinder!=cyl){readout[4].text="ТЦ "+(cyl*.1f).ToString("0.0");lastCylinder=cyl;}
        int percent=Mathf.RoundToInt(pc*100);
        if(percent!=lastPower){readout[6].text=percent+" %";lastPower=percent;}
        float speedFrac=Mathf.Clamp01(Mathf.Abs(kmh)/200f);
        for(int i=0;i<5;i++){float frac=(i==0||i==2)?bar/100f:i==3?cyl/100f:speedFrac;pts[i].localRotation=Quaternion.AngleAxis(135f-270f*frac+RideMotion48.Dial76(motion76,i),dialAxis);}
        int dist=Mathf.RoundToInt(Mathf.Max(0,metresToStop));if(lastDistance!=dist){lastDistance=dist;readout[7].text="ЦЕЛЬ   "+dist+" м";}
        if(lastDir!=direction){readout[8].text="ЭП20  •  "+(direction>0?"ВПЕРЁД":direction<0?"НАЗАД":"НЕЙТРАЛЬ");lastDir=direction;}
        if(lastAsp!=(int)aspect){lastAsp=(int)aspect;readout[9].text=aspect==Aspect.Clear?"СВОБ.":aspect==Aspect.Caution?"ВНИМ.":"СТОП";readout[9].color=aspect==Aspect.Stop?new Color(1,.38f,.25f):aspect==Aspect.Caution?new Color(1,.77f,.31f):new Color(.57f,1,.75f);}
        if(lastDc!=(int)doors){lastDc=(int)doors;readout[10].text=doors==DoorPhase.Locked?"КД  ●":"КД  ○";}
    }
    internal void Buttons(CabGestures g,bool light,bool head,bool wipers,bool emergency,bool panto){
        if(!Root.gameObject.activeInHierarchy)return;
        for(int i=2;i<K.Length;i++){bool down=g.Down(K[i]);var t=targets[i];t.localPosition=rests[i]+Vector3.down*(down?.004f:0);
            bool state=down||(i==5&&emergency)||(i==7&&wipers)||(i==8&&head)||(i==9&&light)||(i==10&&panto);
            if(i==2||i==3||i==7||i==10)t.localRotation=Quaternion.Euler(state?14:-6,0,0);
            if(lit[i]==state)continue;lit[i]=state;block.Clear();if(state)block.SetColor("_BaseColor",i==5?new Color(.98f,.15f,.08f):new Color(.38f,.82f,.62f));capRender[i].SetPropertyBlock(block);
        }
    }
    internal void Weather(float dt,float wet,bool snow,bool on)=>pane.Advance(dt,wet,snow,on);
    public void Dispose(){pane.Dispose();foreach(var m in owned)if(m)UnityEngine.Object.Destroy(m);if(Root)UnityEngine.Object.Destroy(Root.gameObject);}
 }
 public sealed partial class DriverCab {
    internal const string Cab39ChoiceKey="Northline.EP20.CabDesign.v1";
    internal bool NewCab39{get;private set;}
    Ep20Interior39 ep39;Transform legacy39;
    void InitCab39(){
        legacy39=new GameObject("ЭП20 • классическая кабина").transform;legacy39.SetParent(transform,false);
        for(int i=transform.childCount-1;i>=0;i--){var c=transform.GetChild(i);if(c!=legacy39&&c!=cabinLight.transform)c.SetParent(legacy39,false);}
        var side=SideVent72.Install(legacy39,1.415f,-.234f,.343f,-.226f,.33f,.50f,-.75f);
        side.Fixed(.33f,.91f);
        side.AssistantSeat(new Vector3(-1.48f,-1.485f,0));
        Extinguisher39.Put(legacy39,new Vector3(-2.01f,-1.47f,-.65f),Quaternion.Euler(0,70,0),.64f);
        SetCab39(PlayerPrefs.GetInt(Cab39ChoiceKey,0)==1,false);
    }
    internal void SetCab39(bool modern,bool save){
        if(modern&&ep39==null)ep39=new Ep20Interior39(transform);
        ClearDirectInput();NewCab39=modern;if(legacy39)legacy39.gameObject.SetActive(!modern);if(ep39!=null)ep39.Root.gameObject.SetActive(modern);
        if(save){PlayerPrefs.SetInt(Cab39ChoiceKey,modern?1:0);PlayerPrefs.Save();}
    }
    internal void Weather39(float dt,float wet,bool snow,bool ultra){if(NewCab39&&ep39!=null){ep39.Detail(ultra);ep39.Weather(dt,wet,snow,wipers);}}
 }
 public sealed partial class NorthLine {
    internal bool ModernEp39=>cab.NewCab39;
    internal void NextEp39()=>cab.SetCab39(!cab.NewCab39,true);
 }
}
