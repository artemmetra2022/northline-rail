using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // Private user-supplied data; all seven stock services remain functional without this overlay.
    internal sealed class SosnovayaPack37 : IDisposable
    {
        internal const string Path37="Sosnovaya37/";
        readonly StockModel[] station=new StockModel[3],signal=new StockModel[3];
        internal readonly StockModel Walk;
        internal readonly Vector3[] Trail;internal readonly float[] TrailMetres;
        readonly Material palette,paving,signs;
        readonly Dictionary<string,Material> author=new Dictionary<string,Material>();
        internal readonly Material[] lensOff=new Material[4],lensOn=new Material[4];
        static readonly string[] lensNames={"Green","Yellow","Red","Moon"};
        readonly List<Unit> live=new List<Unit>(32);
        sealed class Unit{internal MeshFilter filter;internal MeshRenderer renderer;internal Mesh[] levels;internal Vector3 centre;internal float half;internal bool mast;internal int current=-1;}
        internal static SosnovayaPack37 Open(){
            if(!Resources.Load<Texture2D>(Path37+"Palette"))return null;
            try{return new SosnovayaPack37();}catch(Exception e)when(e is InvalidDataException||e is IOException||e is ArgumentException){Debug.LogWarning("Сосновая: комплект недоступен: "+e.Message);return null;}
        }
        SosnovayaPack37(){
            var al=Resources.Load<Texture2D>(Path37+"Palette");var pav=Resources.Load<Texture2D>(Path37+"Paving");
            var letters=Resources.Load<Texture2D>(Path37+"Signs");if(!al||!pav||!letters)throw new InvalidDataException("материалы");
            var skin=Resources.Load<Texture2D>(Path37+"SignalSkin37");var nrm=Resources.Load<Texture2D>(Path37+"SignalNormal37");
            if(!skin||!nrm)throw new InvalidDataException("оригинальные материалы светофора");
            for(int i=0;i<3;i++){string post=i==0?"":i==1?"Mid":"Far";
                station[i]=Resources.Load<StockModel>(Path37+"Station"+post);signal[i]=Resources.Load<StockModel>(Path37+"Signal"+post);
                Check(station[i],8);Check(signal[i],5);
                for(int j=0;j<8;j++){
                    var a=station[0].Parts[j];var b=station[i].Parts[j];if(a.Mesh.name!=b.Mesh.name||a.Materials.Length!=b.Materials.Length)throw new InvalidDataException("порядок LOD станции");
                    for(int k=0;k<a.Materials.Length;k++)if(a.Materials[k]!=b.Materials[k])throw new InvalidDataException("материал LOD");}
            }
            for(int lod=0;lod<3;lod++){int at=0;foreach(string expected in new[]{"Mast","Yellow","Green","Red","Moon"}){
                var p=signal[lod].Parts[at++];if(p.Mesh.name!=expected)throw new InvalidDataException("оригинальные секции "+expected);
                if(expected=="Mast"){if(p.Materials.Length!=5)throw new InvalidDataException("материалы мачты");}
                else if(p.Materials.Length!=1||p.Materials[0]!="Glass"+expected)throw new InvalidDataException("линза "+expected);}
            }
            Walk=Resources.Load<StockModel>(Path37+"Walk");if(!Walk||Walk.Parts.Length!=1||!Walk.Parts[0].Mesh)throw new InvalidDataException("поверхности");
            var data=Resources.Load<TextAsset>(Path37+"BridgeWalk");if(!data)throw new InvalidDataException("путь перехода");
            using(var r=new BinaryReader(new MemoryStream(data.bytes,false))){
                if(r.ReadUInt32()!=0x37305742)throw new InvalidDataException("путь заголовок");int count=r.ReadInt32();
                if(count<10||count>1200||data.bytes.Length!=8+12*count)throw new InvalidDataException("путь длина");
                Trail=new Vector3[count];TrailMetres=new float[count];for(int i=0;i<count;i++){
                    var p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());if(!(p.x>=-16&&p.x<=11&&p.y>=.9f&&p.y<=10&&p.z>=12&&p.z<=35))throw new InvalidDataException("выход за переход");
                    if(i>0){float step=(p-Trail[i-1]).magnitude;if(step<=.0001f||step>.38f||Math.Abs(p.y-Trail[i-1].y)>.23f)throw new InvalidDataException("разрыв перехода");TrailMetres[i]=TrailMetres[i-1]+step;}Trail[i]=p;}
            }
            palette=Finish("Окрашенная сталь и дерево",al);paving=Finish("Мощение Сосновой",pav);signs=Finish("Таблички платформ",letters);
            // Exact source roughness/metallic scalars and Blender-baked Geometry.Position colour/noise/bump.
            AuthorMat("Black",.20f,.42f,skin,nrm);AuthorMat("Concrete",0,.90f,skin,nrm);AuthorMat("Steel",.60f,.45f,skin,nrm);
            AuthorMat("Rust",.50f,.75f,skin,nrm);AuthorMat("White",0,.50f,skin,nrm);
            var active=new[]{new Color(0,.85f,.36f),new Color(1,.30f,0),new Color(1,.012f,.004f),new Color(.73f,.84f,1)};
            var dark=new[]{new Color(.002f,.070f,.045f),new Color(.11f,.055f,.002f),new Color(.09f,.003f,.002f),new Color(.057f,.069f,.081f)};
            for(int i=0;i<4;i++){lensOff[i]=Art.Surface("Авторская линза · "+lensNames[i]+" · выкл",dark[i].gamma,0,.92f);
                lensOn[i]=Art.Surface("Авторская линза · "+lensNames[i]+" · вкл",active[i].gamma,0,.88f);
                lensOff[i].enableInstancing=lensOn[i].enableInstancing=true;lensOn[i].EnableKeyword("_EMISSION");lensOn[i].SetColor("_EmissionColor",active[i]*(i==0?2.2f:i==1?2.6f:2.4f));}
        }
        void AuthorMat(string key,float metal,float rough,Texture2D tex,Texture2D normal){
            var m=Art.Surface("svetofor_4 / "+key,Color.white,metal,1-rough);m.SetTexture("_BaseMap",tex);m.SetTexture("_BumpMap",normal);
            m.EnableKeyword("_NORMALMAP");m.enableInstancing=true;author.Add("Author"+key,m);
        }
        static void Check(StockModel model,int count){if(!model||model.Parts==null||model.Parts.Length!=count)throw new InvalidDataException("модель");
            foreach(var p in model.Parts){if(!p.Mesh||p.Materials==null||p.Materials.Length!=p.Mesh.subMeshCount)throw new InvalidDataException("сетка");foreach(var s in p.Materials)if(s!="Palette"&&s!="Paving"&&s!="Signs"&&!s.StartsWith("Author",StringComparison.Ordinal)&&!s.StartsWith("Glass",StringComparison.Ordinal))throw new InvalidDataException("палитра");}}
        static Material Finish(string n,Texture2D t){var m=Art.Surface(n,Color.white,.04f,.25f);m.SetTexture("_BaseMap",t);m.enableInstancing=true;return m;}
        internal MeshRenderer[] Place(Transform parent,TrackPose pose,bool mast){
            MeshRenderer[] optics=mast?new MeshRenderer[4]:null;
            var model=mast?signal:station;
            for(int j=0;j<model[0].Parts.Length;j++){var p=model[0].Parts[j];var o=new GameObject((mast?"Светофор · ":"Сосновая · ")+p.Mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                var tr=o.transform;tr.SetParent(parent,false);tr.SetPositionAndRotation(pose.Position,pose.Rotation);var a=new Unit{filter=o.GetComponent<MeshFilter>(),renderer=o.GetComponent<MeshRenderer>(),mast=mast,levels=new Mesh[3]};
                for(int k=0;k<3;k++)a.levels[k]=model[k].Parts[j].Mesh;
                a.filter.sharedMesh=a.levels[2];a.current=2;var ms=new Material[p.Materials.Length];for(int k=0;k<ms.Length;k++){string slot=p.Materials[k];if(!mast)ms[k]=slot=="Paving"?paving:slot=="Signs"?signs:palette;
                    else if(p.Mesh.name=="Mast"){if(!author.TryGetValue(slot,out ms[k]))throw new InvalidDataException(slot);}
                    else{int ix=Array.IndexOf(lensNames,p.Mesh.name);if(ix<0)throw new InvalidDataException(slot);optics[ix]=a.renderer;ms[k]=lensOff[ix];}}
                a.renderer.sharedMaterials=ms;
                var bb=p.Mesh.bounds;a.centre=pose.Position+pose.Rotation*bb.center;a.half=bb.extents.magnitude;live.Add(a);}
            return optics;
        }
        internal Vector3 TrailPoint(float metres,out Vector3 direction){
            metres=Mathf.Clamp(metres,0,TrailMetres[TrailMetres.Length-1]);int lo=0,hi=Trail.Length-1;
            while(hi-lo>1){int m=(hi+lo)/2;if(TrailMetres[m]<=metres)lo=m;else hi=m;}
            direction=Trail[hi]-Trail[lo];return Vector3.Lerp(Trail[lo],Trail[hi],(metres-TrailMetres[lo])/(TrailMetres[hi]-TrailMetres[lo]));
        }
        internal void Update(Vector3 eye,bool high,int pressure){
            float gain=pressure>=2?.68f:pressure==1?.84f:1;
            foreach(var a in live){
                if(!a.renderer.gameObject.activeInHierarchy)continue;
                float d=Mathf.Max(0,(a.centre-eye).magnitude-a.half);bool visible=d<(a.mast?(high?840:575):(high?855:540))*gain;
                if(a.renderer.enabled!=visible)a.renderer.enabled=visible;if(!visible)continue;
                float near=(a.mast?(high?45:24):(high?85:55))*gain,far=(a.mast?(high?120:75):(high?225:145))*gain;
                int next=d<near+(a.current==0?4:-3)?0:d<far+(a.current==2?-6:6)?1:2;
                if(a.current!=next){a.filter.sharedMesh=a.levels[next];a.renderer.shadowCastingMode=next==2?ShadowCastingMode.Off:ShadowCastingMode.On;a.current=next;}
            }
        }
        public void Dispose(){
            UnityEngine.Object.Destroy(palette);UnityEngine.Object.Destroy(paving);UnityEngine.Object.Destroy(signs);
            foreach(var material in author.Values)UnityEngine.Object.Destroy(material);
            foreach(var material in lensOn)UnityEngine.Object.Destroy(material);
            foreach(var material in lensOff)UnityEngine.Object.Destroy(material);
            author.Clear();live.Clear();
        }
    }
}
