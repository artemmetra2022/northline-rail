using System;
using UnityEngine;
using static RailSim.SceneryMesh;
namespace RailSim
{
    public sealed partial class RailWorld
    {
        internal const float Side37=-4.64f;internal const int SideMark37=-33;
        SosnovayaPack37 pack37;SignalOptics34 yardHead37;TextMesh board37a,board37b;string savedBoard37;Transform stationParent37;
        internal bool HasStation37=>pack37!=null;
        internal SosnovayaPack37 StationPack37=>pack37;
        internal TrackPose StationTrack37(float s){var p=route.At(s);return new TrackPose(p.Position+p.Rotation*Vector3.right*Side37,p.Rotation);}
        internal bool TramOnDuty;
        ChizhikController tram018;

        // In the station prefab the interior submeshes follow the complete shell and roof.
        // Leave the recovery tram and its shared meshes untouched.
        readonly System.Collections.Generic.List<(MeshRenderer renderer,Material[] full,Material[] shell)> tramSections=
            new System.Collections.Generic.List<(MeshRenderer,Material[],Material[])>(3);
        bool tramInterior=true;
        void PlaceChizhik()
        {
            // Track II: the shunter reaches 41.44 m, the buffer stop is at 94 m.
            var pose = StationTrack37(67f);
            var prefab = Resources.Load<GameObject>("Chizhik018");
            if (!prefab)
            {
                Debug.LogWarning("Не найден Chizhik018. Сосновая загружена без трамвая.");
                return;
            }
            var tram = Instantiate(prefab, pose.Position,
                pose.Rotation * Quaternion.Euler(0,180,0), stationParent37);
            tram.name = "Чижик №018 · маршрут 59";
            tram018 = tram.GetComponent<ChizhikController>();
            tram018.SetLights(true,true,false);
            foreach(var renderer in tram.GetComponentsInChildren<MeshRenderer>(true)){
                var filter=renderer.GetComponent<MeshFilter>();
                if(!filter||!filter.sharedMesh)continue;
                var mesh=filter.sharedMesh;
                int count=mesh.name=="Section_C"&&mesh.subMeshCount==31?19:
                    (mesh.name=="Section_A"||mesh.name=="Section_B")&&mesh.subMeshCount==42?29:0;
                if(count==0)continue;
                var full=renderer.sharedMaterials;
                if(full.Length!=mesh.subMeshCount)continue;
                var shell=new Material[count];Array.Copy(full,shell,count);
                tramSections.Add((renderer,full,shell));
            }
        }

        void UpdateChizhik(Vector3 eye,float metres)
        {
            if (!tram018) return;
            var tram = tram018.gameObject;
            float distance2=(eye-tram.transform.position).sqrMagnitude;
            float limit=tram.activeSelf?180f:165f;
            bool visible=!TramOnDuty&&distance2<limit*limit;
            float near=tramInterior?72f:60f;
            bool interior=visible&&distance2<near*near;
            if(interior!=tramInterior){
                tramInterior=interior;
                foreach(var part in tramSections)part.renderer.sharedMaterials=interior?part.full:part.shell;
                tram018.SetLights(true,interior,false);
            }
            if (tram.activeSelf != visible) tram.SetActive(visible);
            if (!visible) return;
            // A short greeting as the locomotive passes the tram.
            bool greet = Mathf.Abs(metres-67f)<22f;
            tram018.SetIndicators(greet,greet);
        }

        void NewStation37(SceneryMesh m){
            var root=Area("СОСНОВАЯ",-105,160);stationParent37=root;var pos=route.At(0);pack37.Place(root,pos,false);
            PlaceChizhik();
            var col=new GameObject("Физические платформы, ступени и переход");col.transform.SetParent(root,false);col.transform.SetPositionAndRotation(pos.Position,pos.Rotation);
            col.AddComponent<MeshCollider>().sharedMesh=pack37.Walk.Parts[0].Mesh;
            // Keep the rear apron flush to the donor slab and directly under the bridge's real landings.
            foreach(float x in new[]{7.19f,-11.835f}){
                m.Frame(pos);m.Box(x,.517f,-105,2.44f,1.098f,300,Paint(0x909795,Stone));
                var g=new GameObject("Подход к лестнице");g.transform.SetParent(col.transform,false);
                var b=g.AddComponent<BoxCollider>();b.center=new Vector3(x,.517f,-105);b.size=new Vector3(2.44f,1.098f,300);
            }
            m.Flush(root,"Подходы к переходу",corridor);
            // Isolated, buffer-ended station shunting track. Existing running rail and main contact remain untouched.
            for(int begin=-300;begin<100;begin+=50){
                var site=Area("Путь II · Сосновая "+begin,begin+25,32);var p=StationTrack37(begin);
                m.Frame(p);m.Box(0,-.492f,25,4.35f,.48f,50,Paint(0x7F7871,TrackFinish71.Bed));m.Box(0,-.30f,25,3.3f,.11f,50,Paint(0x7D7467,TrackFinish71.Bed));
                for(int i=0;i<80;i++)m.Box(0,-.224f,(i+.5f)*.625f,2.71f,.108f,.25f,Paint(0xA09C95,TrackFinish71.Tie));
                var end=StationTrack37(begin+50);PassingWay.StationRail37(m,p,end,-.797f);PassingWay.StationRail37(m,p,end,.797f);
                float x=begin%100==0 ? .21f : -.21f;
                const float height=PantographGeometry35.WireHeight;
                Catenary.Wires(m,p.Position+p.Rotation*new Vector3(x,height,0),
                    end.Position+end.Rotation*new Vector3(-x,height,0));
                m.Flush(site,"Второй путь 1520 мм и контактный провод",corridor);
            }
            foreach(int end in new[]{-294,94}){var p=StationTrack37(end);m.Frame(p);m.Box(0,1.02f,0,2.48f,.24f,.28f,Paint(0x9E3D35,Steel));
                for(int k=-1;k<=1;k+=2)m.Beam(m.Point(k*.80f,-.04f,end>0?1.8f:-1.8f),m.Point(k*.80f,1.09f,0),.17f,.19f,Paint(0x454947,Steel));}
            m.Flush(root,"Тупиковые упоры пути II",corridor);
            var sp=StationTrack37(SideMark37);var face=new TrackPose(sp.Position,sp.Rotation*Quaternion.Euler(0,180,0));var sg=Area("М2 · маневровый",SideMark37,6);
            yardHead37=SignalOptics34.Build(m,sg,face,corridor,signalPalette,meshes,5.45f,4.25f,false,null,pack37,true);yardHead37.SetYard37(false);
            SignalFoundation37.Install(meshes,sg,corridor,route,SideMark37,face,true);
            // Genuine station signage, no donor departure time baked into distant billboards.
            // The twenty bilingual-numbered station signs now use the genuine donor glyph outlines baked to one shared atlas.
            board37a=Sign37(root,m,route.At(-20),5.94f);board37b=Sign37(root,m,route.At(-148),5.94f);
            StationMessage37("СОСНОВАЯ  /  ПУТЬ I",false);
        }
        TextMesh Sign37(Transform parent,SceneryMesh m,TrackPose q,float x){
            m.Frame(q);m.Box(x,3.28f,0,5.0f,.65f,.14f,Paint(0x22343F));m.Box(x+2.35f,2.2f,0,.12f,2.26f,.13f,Paint(0x647071,Steel));m.Flush(parent,"Табло платформы",corridor);
            return Label(parent,q,x,3.28f,-.081f,"",.049f,new Color(1,.79f,.38f));
        }
        internal void StationMessage37(string text,bool shunt){
            if(pack37==null)return;yardHead37?.SetYard37(shunt);
            if(savedBoard37==text)return;savedBoard37=text;if(board37a)board37a.text=text;if(board37b)board37b.text=text;
        }
    }
}
