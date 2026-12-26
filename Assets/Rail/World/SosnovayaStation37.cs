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
        void NewStation37(SceneryMesh m){
            var root=Area("СОСНОВАЯ",-105,160);stationParent37=root;var pos=route.At(0);pack37.Place(root,pos,false);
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
                m.Frame(p);m.Box(0,-.492f,25,4.35f,.48f,50,Paint(0x746C60,Gravel));m.Box(0,-.30f,25,3.3f,.11f,50,Paint(0x7D7467,TrackScan35.Bed));
                for(int i=0;i<80;i++)m.Box(0,-.224f,(i+.5f)*.625f,2.71f,.108f,.25f,Paint(0x99958C,TrackScan35.Tie));
                var end=StationTrack37(begin+50);PassingWay.StationRail37(m,p,end,-.797f);PassingWay.StationRail37(m,p,end,.797f);
                float x=(begin%100==0?.21f:-.21f);var a=p.Position+p.Rotation*new Vector3(x,6.1f,0);var b=end.Position+end.Rotation*new Vector3(-x,6.1f,0);m.Beam(a,b,.022f,.022f,Paint(0x3B3730,Steel));
                m.Beam(a+Vector3.up*1.14f,b+Vector3.up*1.14f,.025f,.025f,Paint(0x3B3730,Steel));
                for(int j=0;j<5;j++){var at=Vector3.Lerp(a,b,j*.2f);m.Beam(at,at+Vector3.up*1.14f,.014f,.014f,Paint(0x3B3730,Steel));}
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
