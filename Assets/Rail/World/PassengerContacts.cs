using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // One small depth-tested mesh for all ground contacts. No shadow map draw
    // calls, projectors or lights; updates only when a source actually changes.
    internal sealed class PassengerContacts
    {
        const int N=PassengerFlow.Slots,Seg=8,Stride=Seg+1;
        readonly Vector3[] vertices=new Vector3[N*Stride];readonly Color32[] colors=new Color32[N*Stride];
        readonly Vector3[] previous=new Vector3[N];readonly byte[] opacity=new byte[N];
        readonly float[] cx=new float[Seg],cz=new float[Seg];
        readonly GameObject root;readonly Mesh mesh;readonly Material mat;
        bool dirty;int visible;
        internal PassengerContacts(Transform parent)
        {
            root=new GameObject("Passenger contact shadows",typeof(MeshFilter),typeof(MeshRenderer));root.transform.SetParent(parent,false);
            var triangles=new int[N*Seg*3];for(int j=0;j<Seg;j++){float a=j*Mathf.PI*2/Seg;cx[j]=Mathf.Cos(a)*.37f;cz[j]=Mathf.Sin(a)*.31f;}
            for(int i=0;i<N;i++)for(int j=0;j<Seg;j++){int k=(i*Seg+j)*3;triangles[k]=i*Stride;triangles[k+1]=i*Stride+1+(j+1)%Seg;triangles[k+2]=i*Stride+1+j;}
            mesh=new Mesh{name="Platform contact pool"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.colors32=colors;mesh.triangles=triangles;
            root.GetComponent<MeshFilter>().sharedMesh=mesh;mat=new Material(Resources.Load<Shader>("PassengerContact"));
            var rend=root.GetComponent<MeshRenderer>();rend.sharedMaterial=mat;rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;root.SetActive(false);
        }
        internal void Begin(){visible=0;}
        internal void Put(int i,Vector3 position,Quaternion rotation,float strength)
        {
            byte alpha=(byte)(PassengerFlow.Clamp(strength)*75);
            if(alpha!=0)visible++;
            if(alpha==opacity[i] && (alpha==0 || (previous[i]-position).sqrMagnitude<.0001f))return;
            opacity[i]=alpha;previous[i]=position;int k=i*Stride;vertices[k]=position;colors[k]=new Color32(16,23,26,alpha);
            for(int j=0;j<Seg;j++){vertices[k+1+j]=position+rotation*new Vector3(cx[j],0,cz[j]);colors[k+1+j]=new Color32(16,23,26,0);}dirty=true;
        }
        internal void Drop(int i){if(opacity[i]==0)return;opacity[i]=0;colors[i*Stride]=new Color32(16,23,26,0);dirty=true;}
        internal void End(Vector3 centre)
        {
            if(dirty){mesh.vertices=vertices;mesh.colors32=colors;mesh.bounds=new Bounds(centre,new Vector3(330,18,330));dirty=false;}
            if(root.activeSelf!=(visible>0))root.SetActive(visible>0);
        }
        internal void Dispose(){UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(mat);}
    }
}
