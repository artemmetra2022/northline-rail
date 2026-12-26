using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    // Private user-supplied meshes. Reused across stations and cabs; no collider,
    // Animator, per-frame Update, or duplicate material per prop.
    internal static class SceneryProp39
    {
        const string Dir="Environment39/";
        static Material pigment,stainless;
        static StockModel signsN,signsF,extN,extF;
        static Material Surface(bool ext){
            if((ext?stainless:pigment)!=null)return ext?stainless:pigment;
            var m=Art.Surface(ext?"Корпус огнетушителя":"Эмаль железнодорожных знаков",Color.white,0,1);
            m.SetTexture("_BaseMap",Resources.Load<Texture2D>(Dir+(ext?"ExtColour":"SignsPigment")));
            m.SetTexture("_MetallicGlossMap",Resources.Load<Texture2D>(Dir+(ext?"ExtMask":"SignsFinish")));m.EnableKeyword("_METALLICSPECGLOSSMAP");
            if(ext){m.SetTexture("_BumpMap",Resources.Load<Texture2D>(Dir+"ExtNormal"));m.EnableKeyword("_NORMALMAP");stainless=m;}
            else pigment=m;
            m.enableInstancing=true;return m;
        }
        internal static Transform Put(bool ext,int index,Transform parent,Vector3 foot,Quaternion facing,float scale){
            if(ext){if(!extN)extN=Resources.Load<StockModel>(Dir+"Ext39Near");if(!extF)extF=Resources.Load<StockModel>(Dir+"Ext39Far");}
            else {if(!signsN)signsN=Resources.Load<StockModel>(Dir+"Signs39Near");if(!signsF)signsF=Resources.Load<StockModel>(Dir+"Signs39Far");}
            var n=ext?extN:signsN;var f=ext?extF:signsF;if(!n||!f||index<0||index>=n.Parts.Length||index>=f.Parts.Length)throw new System.IO.InvalidDataException("Missing Northline Environment39 mesh");
            var root=new GameObject(ext?"Огнетушитель":"Путевой знак: "+n.Parts[index].Mesh.name).transform;root.SetParent(parent,false);root.localPosition=foot;root.localRotation=facing;root.localScale=Vector3.one*scale;
            var group=root.gameObject.AddComponent<LODGroup>();var lods=new LOD[2];var material=Surface(ext);
            for(int i=0;i<2;i++){
                var child=new GameObject(i==0?"Ближний":"Дальний",typeof(MeshFilter),typeof(MeshRenderer));child.transform.SetParent(root,false);
                var mesh=(i==0?n:f).Parts[index].Mesh;child.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=child.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=i==0?ShadowCastingMode.On:ShadowCastingMode.Off;r.receiveShadows=true;
                lods[i]=new LOD(i==0?(ext?.060f:.067f):(ext?.0115f:.004f),new Renderer[]{r});
            }
            group.SetLODs(lods);group.RecalculateBounds();return root;
        }
    }
    internal static class Extinguisher39
    {
        // localFoot rests on the local floor; localFacing is the local rotation.
        internal static Transform Put(Transform parent,Vector3 localFoot,Quaternion localFacing,float height=.64f)
          =>SceneryProp39.Put(true,0,parent,localFoot,localFacing,height);
    }
    public sealed partial class RailWorld
    {
        void PlaceSign39(Transform root,int model,float d,float x,float yaw,bool deck=false){
            var pose=route.At(d);var ground=deck?pose.Position+pose.Rotation*new Vector3(x,1.066f,0):Countryside.Surface(route,x,d);
            var heading=pose.Rotation*Vector3.forward;heading.y=0;var face=Quaternion.LookRotation(heading,Vector3.up)*Quaternion.Euler(0,yaw,0);
            SceneryProp39.Put(false,model,root,root.InverseTransformPoint(ground),Quaternion.Inverse(root.rotation)*face,1);
        }
        void Wayside39(int model,int d,float x,float yaw){
            var root=Area("Путевой ориентир",d,6);PlaceSign39(root,model,d,x,yaw);
        }
        void ExtStation39(Transform root,float d,float x,float yaw){
            var pose=route.At(d);var p=pose.Position+pose.Rotation*new Vector3(x,1.066f,0);
            Extinguisher39.Put(root,root.InverseTransformPoint(p),Quaternion.Inverse(root.rotation)*pose.Rotation*Quaternion.Euler(0,yaw,0),.74f);
        }
        void PutEnvironment39(){
            // The supplied crossbuck faces the two ROAD approaches, not the driver.
            Wayside39(0,83,4.0f,180);Wayside39(0,263,-4.0f,0);
            Wayside39(1,169,-14.5f,-90);Wayside39(1,181,14.5f,90);
            // Red end-of-track board beside the buffer of the separate station track II only.
            Wayside39(2,94,-7.7f,180);
            Wayside39(3,2156,4.12f,180); // advance notice of existing 2220 m game speed reduction
            Wayside39(4,1000,4.35f,180); // line-kilometre boundary 12/13; distance-in-trip HUD remains unchanged
            Wayside39(5,520,4.20f,180);
            Wayside39(7,1808,4.45f,180);Wayside39(8,1818,4.45f,180);
            var origin=Area("Инвентарь Сосновой",0,110);
            PlaceSign39(origin,9,Line.LocoLength/2,4.35f,180,true);
            ExtStation39(origin,-39,5.62f,260);
            ExtStation39(Area("Инвентарь Озёрной",Line.Terminus-66,15),Line.Terminus-75,8.96f,260);
        }
    }
}
