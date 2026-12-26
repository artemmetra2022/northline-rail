using System;
using System.Collections.Generic;
using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim
{
    // Private-game dispatch set. An original low-cost loading siding beside the existing passenger platform.
    // No colliders and no edits to the real route. Everything retracts outside the vehicle envelope before movement.
    internal sealed class FleetYard35 : IDisposable
    {
        sealed class Site{internal Transform Root;internal Transform[] Arms=new Transform[FleetProfile36.Pairs],Fall=new Transform[FleetProfile36.Pairs],Jib=new Transform[FleetProfile36.Pairs],Cable=new Transform[FleetProfile36.Pairs];internal float Mark;internal bool Load;}
        readonly Site[] sites=new Site[2];readonly List<Mesh> owned=new List<Mesh>();readonly Material mat;
        readonly Transform root;readonly SceneryMesh geo;
        static readonly Color32 SteelBlue=Paint(0x476267,Steel),Wall=Paint(0x637576),Edge=Paint(0xA7B2A7),Coal=Paint(0x2F3230,Stone),Oxide=Paint(0x976749),Amber=Paint(0xCB9D58),Base=Paint(0x7B7D72,Stone),GlassBlue=Paint(0x516467,Glass);
        internal FleetYard35(Transform parent,RailRoute route,FleetSpacing35 spacing){
            root=new GameObject("Грузовые дворы • Озёрная и Мыс").transform;root.SetParent(parent,false);
            var shader=Resources.Load<Shader>("Corridor");if(!shader)throw new System.IO.InvalidDataException("Corridor");mat=new Material(shader){name="Грузовой двор 801"};
            mat.SetTexture("_Grain",Resources.Load<Texture2D>("SurfaceGrain"));geo=new SceneryMesh(owned,1300);
            for(int i=0;i<2;i++){
                var site=new Site{Mark=i==0?Line.Terminus:CapePlan.End,Load=i==0};sites[i]=site;site.Root=new GameObject(i==0?"Озёрная-грузовая":"Северный Мыс • приём угля").transform;site.Root.SetParent(root,false);
                // Alignment is evaluated separately for each wagon, not a single straight display platform.
                for(int k=0;k<FleetProfile36.Pairs;k++){
                    float at=spacing.Centre(site.Mark,FleetProfile36.GondolaIndex(k));
                    var p=route.At(at);geo.Frame(p);
                    geo.Box(-8.4f,-.015f,0,10.25f,.30f,9.5f,Base);
                    for(int end=-1;end<=1;end+=2){
                        geo.Box(-7.9f,2.38f,end*2.15f,.23f,4.7f,.23f,SteelBlue);
                        geo.Box(-4.3f,2.38f,end*2.15f,.22f,4.7f,.22f,SteelBlue);
                        geo.Beam(geo.Point(-7.85f,.55f,end*2.15f),geo.Point(-4.31f,4.4f,end*2.15f),.13f,.13f,Edge);
                        geo.Beam(geo.Point(-4.3f,.55f,end*2.15f),geo.Point(-7.85f,4.4f,end*2.15f),.13f,.13f,SteelBlue);
                    }
                    geo.Box(-6.14f,4.62f,0,4.26f,.21f,4.66f,SteelBlue);
                    if(site.Load){
                        // Folded sheet hopper, closed bin on four feet; grain only appears during station service.
                        geo.Box(-6.42f,5.67f,0,3.0f,1.58f,3.76f,Wall);
                        geo.Box(-6.42f,6.51f,0,3.14f,.10f,3.87f,Edge);
                        for(int rib=-2;rib<=2;rib++)geo.Box(-4.89f,5.68f,rib*.75f,.07f,1.52f,.065f,Edge);
                        geo.Beam(geo.Point(-6.5f,4.6f,0),geo.Point(-3.06f,4.40f,0),.40f,.38f,Oxide);
                    }else{
                        geo.Box(-6.17f,.38f,0,2.84f,.57f,3.24f,Coal);
                        for(int j=-4;j<=4;j++)geo.Box(-6.17f,.72f,j*.34f,3.01f,.10f,.075f,Edge);
                        geo.Box(-6.18f,4.87f,0,4.31f,.18f,4.72f,Wall);
                    }
                    for(int l=0;l<4;l++)geo.Box(-4.25f,.4f+l*.24f,2.15f,.26f,.11f,.27f,(l&1)==0?Amber:Coal);
                    geo.Flush(site.Root,"Эстакада "+k,mat);
                    var anchor=new GameObject("Шарнир выпускной секции").transform;anchor.SetParent(site.Root,false);anchor.SetPositionAndRotation(p.Position,p.Rotation);
                    var arm=new GameObject("Складной выпуск "+k).transform;arm.SetParent(anchor,false);arm.localPosition=new Vector3(-3.03f,4.39f,0);site.Arms[k]=arm;
                    geo.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
                    if(site.Load){
                        geo.Beam(new Vector3(0,0,0),new Vector3(2.94f,-.33f,0),.33f,.25f,Oxide);
                        geo.Box(2.89f,-.42f,0,.33f,.28f,.41f,Coal);
                    }else{
                        // Travelling grab moves from the car into the side receiving bin, independent of track colliders.
                        // Stand and folded head stay wholly outside the moving consist; the service-only horizontal jib stays below the wire.
                        geo.Frame(p);geo.Box(-6.14f,4.96f,0,.43f,.48f,.47f,SteelBlue);geo.Box(-6.14f,5.20f,0,.59f,.14f,.59f,Edge);
                        geo.Flush(site.Root,"Мост разгрузочного грейфера",mat);geo.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
                        // Keep the grab mesh in its own local frame, not baked into the static bridge.
                        geo.Box(0,0,0,.59f,.24f,.68f,Amber);geo.Beam(new Vector3(-.26f,-.12f,0),new Vector3(-.11f,-.44f,0),.14f,.57f,SteelBlue);
                        geo.Beam(new Vector3(.26f,-.12f,0),new Vector3(.11f,-.44f,0),.14f,.57f,SteelBlue);geo.Beam(new Vector3(0,.1f,0),new Vector3(0,.63f,0),.05f,.05f,SteelBlue);
                    }
                    geo.Flush(arm,site.Load?"Выпуск":"Грейфер",mat);
                    var fall=new GameObject(site.Load?"Идёт пересыпка":"Ковш: уголь").transform;fall.SetParent(site.Load?anchor:arm,false);
                    fall.localPosition=site.Load?new Vector3(-.14f,3.45f,0):new Vector3(0,-.25f,0);site.Fall[k]=fall;
                    geo.Frame(new TrackPose(Vector3.zero,Quaternion.identity));
                    if(site.Load)for(int g=0;g<6;g++){
                        float xx=(g%3-1)*.075f,zz=(g/3-.5f)*.12f;geo.Beam(new Vector3(xx,.45f,zz),new Vector3(xx*1.65f,-.21f,zz*1.5f),.055f,.065f,Coal);
                    }else geo.Box(0,0,0,.40f,.25f,.53f,Coal);
                    geo.Flush(fall,"Уголь в работе",mat,false);fall.gameObject.SetActive(false);arm.gameObject.SetActive(false);
                    if(!site.Load){
                        var jib=new GameObject("Выдвижная балка").transform;jib.SetParent(anchor,false);jib.localPosition=new Vector3(-6.14f,4.98f,0);
                        geo.Frame(new TrackPose(Vector3.zero,Quaternion.identity));geo.Box(.50f,0,0,1f,.14f,.25f,Oxide);geo.Flush(jib,"Балка крана",mat);site.Jib[k]=jib;jib.gameObject.SetActive(false);
                        var cable=new GameObject("Подвес грейфера").transform;cable.SetParent(anchor,false);
                        geo.Frame(new TrackPose(Vector3.zero,Quaternion.identity));for(int side=-1;side<=1;side+=2)geo.Box(0,-.5f,side*.12f,.025f,1f,.025f,Coal);
                        geo.Flush(cable,"Стропы",mat);site.Cable[k]=cable;cable.gameObject.SetActive(false);
                    }
                    if(k==0){
                        geo.Frame(p);geo.Box(-10.95f,1.74f,-2.62f,3.70f,3.2f,4.15f,Wall);
                        geo.Box(-10.95f,3.43f,-2.62f,3.92f,.19f,4.40f,SteelBlue);
                        geo.Box(-9.08f,2.10f,-1.84f,.07f,.88f,1.26f,GlassBlue);
                        geo.Box(-9.08f,1.18f,-3.86f,.07f,2.04f,.78f,Oxide);geo.Flush(site.Root,"Весовая",mat);
                        Sign(site.Root,p,site.Load?"ОЗЁРНАЯ  /  ПОГРУЗКА":"СЕВЕРНЫЙ МЫС  /  ПРИЁМ");
                    }
                }
                site.Root.gameObject.SetActive(false);
            }
        }
        void Sign(Transform parent,TrackPose p,string title){
            geo.Frame(p);geo.Box(-6.3f,3.98f,2.34f,3.45f,.46f,.11f,SteelBlue);geo.Flush(parent,"Табличка грузового двора",mat);
            var g=new GameObject(title);g.transform.SetParent(parent,false);g.transform.SetPositionAndRotation(p.Position+p.Rotation*new Vector3(-6.30f,3.98f,2.408f),p.Rotation*Quaternion.Euler(0,180,0));
            var tx=g.AddComponent<TextMesh>();tx.font=Art.Font;tx.fontSize=38;tx.characterSize=.047f;tx.anchor=TextAnchor.MiddleCenter;tx.alignment=TextAlignment.Center;
            tx.color=new Color(.91f,.93f,.83f);tx.text=title;g.GetComponent<MeshRenderer>().sharedMaterial=Art.Font.material;
        }
        internal void Present(FleetDrive35 run,Vector3 eye,bool ultra){
            for(int i=0;i<sites.Length;i++){
                var s=sites[i];bool on=Mathf.Abs(run.Position-s.Mark)<(ultra?300:175);if(s.Root.gameObject.activeSelf!=on)s.Root.gameObject.SetActive(on);if(!on)continue;
                float progress=Mathf.Abs(run.Target-s.Mark)<1&&run.Stopped?run.ServiceProgress:0;
                float extend=Mathf.Clamp01(progress/.17f)*Mathf.Clamp01((1-progress)/.14f);
                for(int k=0;k<FleetProfile36.Pairs;k++){
                    var a=s.Arms[k];var f=s.Fall[k];
                    bool working=progress>.001f&&progress<.999f;
                    bool arm=s.Load?extend>.002f:working;
                    if(a.gameObject.activeSelf!=arm)a.gameObject.SetActive(arm);
                    bool flow;
                    if(s.Load){
                        if(arm)a.localScale=new Vector3(extend,1,1);
                        flow=arm&&progress>=.19f&&progress<=.84f;
                        if(flow)f.localScale=new Vector3(1,.94f+.055f*Mathf.Sin(run.Elapsed*17f+k),1);
                    }else{
                        // One complete 4s return-trip of each grab. No through-floor discharge is invented.
                        float lift=Smooth(Mathf.InverseLerp(.3f,.50f,progress)),tip=Smooth(Mathf.InverseLerp(.5f,.77f,progress));
                        float approach=Smooth(Mathf.InverseLerp(.0f,.19f,progress));
                        float lower=Smooth(Mathf.InverseLerp(.19f,.3f,progress));
                        if(arm)a.localPosition=new Vector3(Mathf.Lerp(-6.14f,-.14f,approach)-6f*tip,4.52f-1.42f*lower*(1-lift)-.72f*Smooth(Mathf.InverseLerp(.77f,.92f,progress)),0);
                        var j=s.Jib[k];var c=s.Cable[k];
                        if(j.gameObject.activeSelf!=arm)j.gameObject.SetActive(arm);if(c.gameObject.activeSelf!=arm)c.gameObject.SetActive(arm);
                        if(arm){var v=a.localPosition;j.localScale=new Vector3(Mathf.Max(.08f,v.x+6.14f),1,1);
                            c.localPosition=new Vector3(v.x,4.95f,0);c.localScale=new Vector3(1,Mathf.Max(.10f,4.95f-v.y-.09f),1);}
                        flow=arm&&progress>.30f&&progress<.87f;
                    }
                    if(f.gameObject.activeSelf!=flow)f.gameObject.SetActive(flow);
                }
            }
        }
        static float Smooth(float x){x=Mathf.Clamp01(x);return x*x*(3f-2f*x);}
        public void Dispose(){if(root)UnityEngine.Object.Destroy(root.gameObject);foreach(var m in owned)if(m)UnityEngine.Object.Destroy(m);if(mat)UnityEngine.Object.Destroy(mat);}
    }
}
