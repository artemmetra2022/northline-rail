using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

namespace RailSim
{
    // Entirely cosmetic, isolated from Trip, passengers, the safety system and collision/physics.
    // Worksites are on the west verge, not among the live rails; no actor enters the right-hand siding.
    internal static class WorkerSites34
    {
        internal readonly struct Site
        {
            internal readonly int S;
            internal readonly float X,Yaw,Scale;
            internal readonly bool Coast;
            internal Site(int s,float x,float yaw,float scale,bool coast){S=s;X=x;Yaw=yaw;Scale=scale;Coast=coast;}
        }
        // Pairs are kept away from catenary foundations (every 50 m), signals/boards,
        // station decks and the old portal. Both remain on rendered land for all journeys.
        internal static readonly Site[] Sites={
            // Maintenance pair beyond the doors, between the yellow line and guard rail.
            new Site(-687,-4.30f,-95,1,false),new Site(-683,-4.76f,148,.98f,false),
            new Site(320,-5.30f,-120,1f,false),new Site(324,-5.65f,146,.99f,false),
            new Site(920,-5.35f,-109,1.02f,false),new Site(924,-5.75f,156,.98f,false),
            new Site(1730,-5.45f,-130,.99f,false),new Site(1734,-5.75f,135,1.02f,false),
            new Site(2480,-5.35f,-115,1f,false),new Site(2484,-5.75f,150,.97f,false),
            new Site(3780,-5.40f,-118,.98f,true),new Site(3784,-5.75f,148,1.01f,true),
            new Site(4680,-5.35f,-125,1.01f,true),new Site(4684,-5.70f,153,1f,true),
            new Site(5118,-17.45f,-119,1f,true),new Site(5122,-17.80f,144,.98f,true)
        };
        internal static float Range(bool ultra,int pressure)=> (ultra?128f:92f)*(pressure<=0?1f:pressure==1?.84f:.70f);
        internal static float Alpha(float distance,float range){float x=Mathf.Clamp01((range-distance)/18f);return x*x*(3-2*x);}
        internal static int Detail(float distance,int previous,bool ultra,int pressure)
        {
            float limit=(ultra?39f:30f)*(pressure<=0?1f:pressure==1?.8f:.64f);
            return distance<=limit+(previous==0?4f:previous==1?-4f:0f)?0:1;
        }
    }

    // Two independently baked work clips, each 12/6 cyclic key poses. Mesh deltas are
    // interpolated by the existing lit passenger shader, not a per-person Animator.
    internal sealed class WorkerClip34
    {
        internal readonly Material Skin;
        internal readonly Mesh[][] Clips=new Mesh[2][];
        internal WorkerClip34(string name,Shader shader)
        {
            var raw=Resources.Load<TextAsset>("TrackWorkers34/"+name+"Poses");var tex=Resources.Load<Texture2D>("TrackWorkers34/"+name);
            if(!raw||!tex||!shader||!shader.isSupported)throw new InvalidDataException("Missing track-worker asset "+name);
            Skin=new Material(shader){name="Track worker "+name};Skin.SetTexture("_MainTex",tex);
            try{
            using(var src=new MemoryStream(raw.bytes,false))using(var gz=new GZipStream(src,CompressionMode.Decompress))using(var r=new BinaryReader(gz))
            {
                if(r.ReadUInt32()!=0x3433574e || r.ReadUInt16()!=1 || r.ReadUInt16()!=2)throw new InvalidDataException("NW34 header");
                for(int lod=0;lod<2;lod++)
                {
                    int nv=r.ReadUInt16(),ni=r.ReadUInt16(),nf=r.ReadByte();
                    if(nv<16 || nv>(lod==0?3200:1100) || ni<3 || ni%3!=0 || ni>(lod==0?6300:1740) || nf!=(lod==0?12:6))throw new InvalidDataException("NW34 bounds");
                    var uv=new Vector2[nv];for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                    var ix=new int[ni];for(int i=0;i<ni;i++){ix[i]=r.ReadUInt16();if(ix[i]>=nv)throw new InvalidDataException("NW34 index");}
                    var positions=new Vector3[nf][];var normals=new Vector3[nf][];
                    for(int f=0;f<nf;f++)
                    {
                        positions[f]=new Vector3[nv];normals[f]=new Vector3[nv];
                        for(int i=0;i<nv;i++)positions[f][i]=new Vector3(r.ReadInt16()*.0001f,r.ReadInt16()*.0001f,r.ReadInt16()*.0001f);
                        for(int i=0;i<nv;i++)normals[f][i]=new Vector3(r.ReadSByte()/127f,r.ReadSByte()/127f,r.ReadSByte()/127f);
                    }
                    Clips[lod]=new Mesh[nf];var delta=new List<Vector3>(nv);
                    for(int f=0;f<nf;f++)
                    {
                        delta.Clear();for(int i=0;i<nv;i++)delta.Add(positions[(f+1)%nf][i]-positions[f][i]);
                        var mesh=Clips[lod][f]=new Mesh{name="Worker "+name+" "+lod+":"+f};mesh.vertices=positions[f];mesh.normals=normals[f];mesh.uv=uv;mesh.triangles=ix;mesh.SetUVs(1,delta);
                        // Includes every phase, all tools, helmet and delta endpoints. _Gait is always 1;
                        // unused rest stream is zero, avoiding an extra GPU vertex attribute.
                        mesh.bounds=new Bounds(new Vector3(0,.92f,.1f),new Vector3(2.5f,2.0f,1.8f));mesh.UploadMeshData(true);
                    }
                }
                if(gz.ReadByte()!=-1)throw new InvalidDataException("NW34 trailing bytes");
            }
            }catch{Dispose();throw;}
        }
        internal void Dispose(){foreach(var level in Clips)if(level!=null)foreach(var m in level)if(m)UnityEngine.Object.Destroy(m);if(Skin)UnityEngine.Object.Destroy(Skin);}
    }

    internal sealed class TrackWorkers34
    {
        static readonly int Fade=Shader.PropertyToID("_Fade"),Blend=Shader.PropertyToID("_Blend"),Gait=Shader.PropertyToID("_Gait");
        sealed class Actor
        {
            internal Transform Anchor;internal MeshFilter Mesh;internal MeshRenderer Renderer;
            internal readonly MaterialPropertyBlock Props=new MaterialPropertyBlock();
            internal int Site=-1,Lod=-1,Frame=-1;internal float Alpha=-1,Fraction=-1;
        }
        readonly GameObject root;
        readonly WorkerClip34[] assets=new WorkerClip34[2];readonly Actor[] actors=new Actor[2];
        readonly Vector3[] locations=new Vector3[WorkerSites34.Sites.Length];readonly Quaternion[] rotations=new Quaternion[WorkerSites34.Sites.Length];
        readonly PassengerContacts contacts;float clock;
        // Scenery is optional: a failed asset import must not disable the user's existing routes.
        internal static TrackWorkers34 TryCreate(RailRoute route,Transform parent){
            try{return new TrackWorkers34(route,parent);}
            catch(Exception e) when(e is IOException || e is InvalidDataException || e is ArgumentException || e is InvalidOperationException || e is NotSupportedException || e is OverflowException){
                Debug.LogWarning("Track workers not available: "+e.Message);return null;
            }
        }
        internal TrackWorkers34(RailRoute route,Transform parent)
        {
            root=new GameObject("West verge maintenance crews");root.transform.SetParent(parent,false);
            try{
            var shader=Resources.Load<Shader>("Passenger");assets[0]=new WorkerClip34("VergeBrush",shader);assets[1]=new WorkerClip34("Inspection",shader);
            // Fixed capacity, no worker GameObject/Material/Mesh allocation during streaming.
            for(int i=0;i<actors.Length;i++)
            {
                var go=new GameObject(i==0?"Worker - brushing verge":"Worker - inspection sheet",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root.transform,false);
                var a=new Actor{Anchor=go.transform,Mesh=go.GetComponent<MeshFilter>(),Renderer=go.GetComponent<MeshRenderer>()};
                a.Renderer.sharedMaterial=assets[i].Skin;a.Renderer.shadowCastingMode=ShadowCastingMode.Off;a.Renderer.receiveShadows=true;
                a.Props.SetFloat(Gait,1f);go.SetActive(false);actors[i]=a;
            }
            for(int i=0;i<locations.Length;i++)
            {
                var s=WorkerSites34.Sites[i];locations[i]=s.S<0?route.At(s.S).Position+route.At(s.S).Rotation*new Vector3(s.X,-.094f,0):Countryside.Surface(route,s.X,s.S);rotations[i]=route.At(s.S).Rotation*Quaternion.Euler(0,s.Yaw,0);
            }
            // Separate contact pool, same proven depth-tested shader; station passengers are untouched.
            contacts=new PassengerContacts(root.transform);
            }catch{Dispose();throw;}
        }
        internal void Present(float metres,Vector3 eye,JourneyId journey,bool ultra,int pressure,float visualSeconds)
        {
            // Paused game passes 0; frame step clamped after suspension. No time-based state affects physics.
            clock=(clock+Mathf.Clamp(visualSeconds,0,.1f))%2520f;
            float range=WorkerSites34.Range(ultra,pressure),nearest=range*range;int best=-1;
            for(int i=0;i<locations.Length;i+=2)
            {
                var s=WorkerSites34.Sites[i];if(s.Coast&&!CapePlan.Coastal(journey) || Mathf.Abs(metres-s.S)>range+85f)continue;
                float d=Mathf.Min((eye-locations[i]).sqrMagnitude,(eye-locations[i+1]).sqrMagnitude);if(d<nearest){nearest=d;best=i;}
            }
            contacts.Begin();
            for(int i=0;i<actors.Length;i++)
            {
                var a=actors[i];if(best<0){Hide(a);contacts.Drop(i);continue;}
                int site=best+i;var s=WorkerSites34.Sites[site];float distance=(eye-locations[site]).magnitude,alpha=WorkerSites34.Alpha(distance,range);
                if(alpha<=.002f){Hide(a);contacts.Drop(i);continue;}
                if(a.Site!=site)
                {
                    a.Anchor.SetPositionAndRotation(locations[site],rotations[site]);a.Anchor.localScale=Vector3.one*s.Scale;a.Site=site;a.Lod=-1;a.Frame=-1;
                }
                int lod=WorkerSites34.Detail(distance,a.Lod,ultra,pressure);var clip=assets[i].Clips[lod];
                // Brush cycle 3.5 s, inspection cycle 5 s; site offsets desynchronise the crews.
                float phase=clock/(i==0?3.5f:5f)+site*.173f;phase=(phase-Mathf.Floor(phase))*clip.Length;
                int frame=Mathf.Min((int)phase,clip.Length-1);float fraction=phase-frame;
                if(a.Lod!=lod || a.Frame!=frame){a.Mesh.sharedMesh=clip[frame];a.Lod=lod;a.Frame=frame;}
                if(Mathf.Abs(alpha-a.Alpha)>.002f || Mathf.Abs(fraction-a.Fraction)>.002f)
                {a.Props.SetFloat(Fade,alpha);a.Props.SetFloat(Blend,fraction);a.Renderer.SetPropertyBlock(a.Props);a.Alpha=alpha;a.Fraction=fraction;}
                if(!a.Anchor.gameObject.activeSelf)a.Anchor.gameObject.SetActive(true);
                if(distance<61)contacts.Put(i,locations[site]+Vector3.up*.016f,rotations[site],alpha*Mathf.Clamp01((61-distance)/14f));else contacts.Drop(i);
            }
            contacts.End(best<0?eye:locations[best]);
        }
        static void Hide(Actor a){if(a.Anchor.gameObject.activeSelf)a.Anchor.gameObject.SetActive(false);}
        internal void Dispose(){contacts?.Dispose();foreach(var a in assets)a?.Dispose();if(root)UnityEngine.Object.Destroy(root);}
    }
}
