using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // Private experimental data is optional. This adapter may compile in an
    // asset-free edition; no playable double-deck schedule should be offered
    // there. Source model geometry contains one side entrance at its forward
    // end per side. Only the right leaf opens for this route.
    internal sealed class DoubleDeckRig35 : IDisposable
    {
        const string ResourcePath = "Double35/";
        const float WheelRadius = .45f, HalfBase = 9.79617f, HalfAxle = 1.24609f;
        const float Pitch = 27.45f;
        const float EntranceZ = 12.42859f;
        static readonly string[] Names = { "Body", "Interior", "Front", "Rear", "Axle0", "Axle1", "Axle2", "Axle3", "DoorR", "DoorL", "UpperInterior" };
        static readonly string[] Suffix = { "", "Mid", "Far" };
        static readonly Vector3 Threshold = new Vector3(1.56562f,1.17501f,EntranceZ);
        static Material surface, interior, glass;
        static StockModel[] source;
        readonly GameObject root;
        readonly Transform[] nodes = new Transform[Names.Length];
        readonly MeshFilter[] filters = new MeshFilter[Names.Length];
        readonly MeshRenderer[] renderers = new MeshRenderer[Names.Length];
        readonly StockModel[] models;
        int detail = -1;
        float lastDoor=float.NaN, lastRoll=float.NaN;
        bool interiorVisible;
        bool disposed;
        internal Transform Body => nodes[0];
        internal float Length => Pitch;
        internal float DoorZ => EntranceZ;
        internal Vector3 ThresholdLocal => Threshold;
        internal static bool Available => GetModels() != null;
        static StockModel[] GetModels()
        {
            if(source!=null && source[0] && source[1] && source[2])return source;
            if(!Resources.Load<Texture2D>(ResourcePath+"Exterior")||!Resources.Load<Texture2D>(ResourcePath+"Interior"))return null;
            var all=new StockModel[3];
            for(int lod=0;lod<3;lod++)
            {
                var md=Resources.Load<StockModel>(ResourcePath+"DoubleDeck"+Suffix[lod]);
                if(!md || md.Parts==null || md.Parts.Length!=Names.Length)return null;
                for(int i=0;i<Names.Length;i++)
                {
                    var p=md.Parts[i];if(!p.Mesh || p.Mesh.name!=Names[i] || p.Materials==null || p.Materials.Length!=p.Mesh.subMeshCount || p.Materials.Length<1)return null;
                    foreach(string slot in p.Materials)if(slot!="DoubleSkin"&&slot!="DoubleInterior"&&slot!="DoubleGlass")return null;
                    if(lod>0){var a=all[0].Parts[i].Materials;if(a.Length!=p.Materials.Length)return null;for(int k=0;k<a.Length;k++)if(a[k]!=p.Materials[k])return null;}
                }
                all[lod]=md;
            }
            source=all;return all;
        }
        static void BuildMaterials()
        {
            if(surface && interior && glass)return;
            surface=Art.Surface("Двухэтажный · окрашенный кузов",Color.white,0f,.23f);
            surface.SetTexture("_BaseMap",Resources.Load<Texture2D>(ResourcePath+"Exterior"));surface.SetFloat("_Cull",(float)CullMode.Off);
            interior=Art.Surface("Двухэтажный · салон",Color.white,0f,.18f);
            interior.SetTexture("_BaseMap",Resources.Load<Texture2D>(ResourcePath+"Interior"));interior.SetFloat("_Cull",(float)CullMode.Off);
            glass=Art.Surface("Двухэтажный · стеклопакет",new Color(.25f,.37f,.40f,.48f),0f,.57f);
            surface.enableInstancing=interior.enableInstancing=glass.enableInstancing=true;glass.SetFloat("_Surface",1f);glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite",0f);glass.SetFloat("_Cull",(float)CullMode.Off);glass.SetOverrideTag("RenderType","Transparent");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=(int)RenderQueue.Transparent;glass.SetShaderPassEnabled("ShadowCaster",false);
        }
        static Material Finish(string key) => key=="DoubleSkin"?surface:key=="DoubleInterior"?interior:glass;
        internal DoubleDeckRig35(Transform parent)
        {
            models=GetModels();
            if(models==null)throw new InvalidOperationException("Private double-deck assets unavailable or incomplete.");
            BuildMaterials();
            root=new GameObject("Двухэтажный вагон (личный прототип)");
            root.transform.SetParent(parent,false);
            for(int i=0;i<Names.Length;i++)
            {
                var go=new GameObject(Names[i]);nodes[i]=go.transform;nodes[i].SetParent(root.transform,false);
                var part=models[0].Parts[i];filters[i]=go.AddComponent<MeshFilter>();filters[i].sharedMesh=part.Mesh;
                renderers[i]=go.AddComponent<MeshRenderer>();var finishes=new Material[part.Materials.Length];
                for(int g=0;g<finishes.Length;g++)finishes[g]=Finish(part.Materials[g]);renderers[i].sharedMaterials=finishes;
                // Interior has no exterior shadow contribution. The exterior
                // covers it; the rule also avoids unnecessary mobile draw passes.
                if(i==1||i==10)renderers[i].shadowCastingMode=ShadowCastingMode.Off;
            }
            nodes[1].SetParent(Body,false);nodes[10].SetParent(Body,false);nodes[8].SetParent(Body,false);nodes[9].SetParent(Body,false);
            for(int k=0;k<4;k++)
            {
                nodes[4+k].SetParent(nodes[k<2?2:3],false);
                nodes[4+k].localPosition=new Vector3(0,WheelRadius,(k%2==0?1f:-1f)*HalfAxle);
            }
            // Static shared source resources; release readable CPU arrays once
            // in actual Player. Editor/host tests can inspect vertices.
            if(!Application.isEditor)foreach(var md in models)foreach(var part in md.Parts)
                if(part.Mesh.isReadable)part.Mesh.UploadMeshData(true);
        }
        static float Ease(float x){x=Mathf.Clamp01(x);return x*x*(3f-2f*x);}
        internal static Vector3 LeafTravel(float doorValue)
        {
            float u=Mathf.Clamp01(doorValue);
            // Plug first, slide only after the leaf is fully clear of the wall.
            return new Vector3(.230f*Ease(u/.26f),0,-1.12f*Ease((u-.26f)/.74f));
        }
        // Run after camera placement, so a camera cut restores the current absolute
        // wheel angle in the first visible frame. Door and body poses stay live.
        internal void Roll67(float rollMetres,Plane[] planes){
            if(disposed || !root.activeSelf || lastRoll==rollMetres)return;
            if(planes!=null && !GeometryUtility.TestPlanesAABB(planes,
                new Bounds(Body.position,Vector3.one*34f)))return;
            Quaternion spin=RollingStock.WheelSpin(rollMetres,WheelRadius);
            for(int k=0;k<4;k++)nodes[4+k].localRotation=spin;
            lastRoll=rollMetres;
        }
        internal void Present(Func<float,TrackPose> track,float centre,float rollMetres,Vector3 eye,bool ultra,float door01,bool cameraPass=false)
        {
            if(disposed)return;
            TrackPose f=track(centre+HalfBase),r=track(centre-HalfBase);
            var up=f.Rotation*Vector3.up+r.Rotation*Vector3.up;
            Body.SetPositionAndRotation((f.Position+r.Position)*.5f,Quaternion.LookRotation(f.Position-r.Position,up));
            nodes[2].SetPositionAndRotation(f.Position,f.Rotation);
            nodes[3].SetPositionAndRotation(r.Position,r.Rotation);
            Vector3 p=Body.InverseTransformPoint(eye);
            float distance=new Vector3(Mathf.Max(0,Mathf.Abs(p.x)-1.9f),Mathf.Max(0,Mathf.Abs(p.y-2.7f)-2.9f),Mathf.Max(0,Mathf.Abs(p.z)-13.8f)).magnitude;
            bool visible=distance<(ultra?950f:680f);
            if(root.activeSelf!=visible)root.SetActive(visible);
            if(!visible)return;
            // Standalone callers can still present immediately.
            if(!cameraPass)Roll67(rollMetres,null);
            if(lastDoor!=door01){nodes[8].localPosition=LeafTravel(door01);lastDoor=door01;}
            bool interiorNow=distance<(ultra?180f:102f);
            if(detail<0 || interiorVisible!=interiorNow){
                interiorVisible=interiorNow;
                renderers[1].enabled=renderers[10].enabled=interiorNow;
            }
            int next=VisualPlan.StockDetail(distance,detail,ultra,0);
            if(next!=detail){
                for(int k=0;k<Names.Length;k++)filters[k].sharedMesh=models[next].Parts[k].Mesh;detail=next;
            }
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;root.SetActive(false);UnityEngine.Object.Destroy(root);
        }
    }
}
