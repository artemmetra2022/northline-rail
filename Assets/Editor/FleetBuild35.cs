using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
namespace RailSim.Editor
{
    public static partial class AndroidBuild
    {
        const string OptionalStock35="Assets/Rail/Stock/Resources/";
        const string PrivateMarker35="Assets/Rail/Resources/PrivateFleet035Ready.txt";
        static readonly string[] Lod35={"","Mid","Far"};
        static readonly string[] FreightMaps35={"Tank35Color","Tank35Metal","Gondola35Color","Gondola35Metal","Gondola35Normal"};
        const string Scan35="Assets/Rail/World/Resources/TrackScan35/";
        static readonly string[] TankRoles35={"Body","Front","Rear","Axle0","Axle1","Axle2","Axle3"};
        static readonly string[] DoubleRoles35={"Body","Interior","Front","Rear","Axle0","Axle1","Axle2","Axle3","DoorR","DoorL","UpperInterior"};
        static readonly string[] VlRoles35={"BodyA","BodyB","BogieA0","BogieA1","BogieA2","BogieB0","BogieB1","BogieB2","AxleA0_0","AxleA0_1","AxleA1_0","AxleA1_1","AxleA2_0","AxleA2_1","AxleB0_0","AxleB0_1","AxleB1_0","AxleB1_1","AxleB2_0","AxleB2_1","PantBaseA","PantBaseB","ShoeA","ShoeB","WhiteLampA","RedLampA","WhiteLampB","RedLampB"};
        static bool Any35(params string[] paths)=>paths.Any(File.Exists);
        static bool ModelPresent35(string key)=>Lod35.Any(s=>File.Exists(OptionalStock35+key+s+".railmesh"));
        static string[] DoubleSlots35(string role)=>role=="Body"||role=="DoorR"||role=="DoorL"?new[]{"DoubleSkin","DoubleGlass"}:role=="Interior"||role=="UpperInterior"?new[]{"DoubleInterior"}:new[]{"DoubleSkin"};
        static string[] VlSlots35(string role)=>role=="BodyA"||role=="BodyB"?new[]{"Glass","Painted"}:new[]{"Painted"};
        // A partial packet is not an absent optional packet. Never silently omit a broken personal asset.
        static partial void ValidateAdditionalFleet35()
        {
            bool all=File.Exists(PrivateMarker35);
            if(all){
                var marker=Need<TextAsset>(PrivateMarker35);
                if(!System.Text.Encoding.UTF8.GetString(marker.bytes).StartsWith("northline-rail/0.3.5/private-complete\n",StringComparison.Ordinal))
                    throw new BuildFailedException("Invalid PrivateFleet035Ready marker");
            }
            const string freight=OptionalStock35+"RollingStock/";
            if(all||File.Exists(freight+"Freight35Ready.bytes")||ModelPresent35("RollingStock/Tank35")||ModelPresent35("RollingStock/Gondola35")||FreightMaps35.Any(k=>File.Exists(freight+k+".png"))){
                var marker=Need<TextAsset>(freight+"Freight35Ready.bytes");
                var b=marker.bytes;
                if(b==null||b.Length<6||b[0]!=70||b[1]!=82||b[2]!=51||b[3]!=53||b[4]!=1||b[5]!=0)
                    throw new BuildFailedException("Invalid Freight35Ready marker");
                Stock35("RollingStock/Tank35",TankRoles35,_=>new[]{"Passenger"});
                Stock35("RollingStock/Gondola35",TankRoles35.Concat(new[]{"Coal"}).ToArray(),_=>new[]{"Passenger"});
                foreach(var k in FreightMaps35)Map35(freight+k,2048,2048);
            }
            const string doublePath=OptionalStock35+"Double35/";
            if(all||ModelPresent35("Double35/DoubleDeck")||Any35(doublePath+"Exterior.png",doublePath+"Interior.png")){
                Stock35("Double35/DoubleDeck",DoubleRoles35,DoubleSlots35);Map35(doublePath+"Exterior",2048,2048);Map35(doublePath+"Interior",2048,2048);
            }
            const string vlPath=OptionalStock35+"Vl85Private35/";
            if(all||ModelPresent35("Vl85Private35/VL85")||File.Exists(vlPath+"VL85Atlas.png")){
                Stock35("Vl85Private35/VL85",VlRoles35,VlSlots35);Map35(vlPath+"VL85Atlas",4096,2048);
            }
            if(all||Any35(Scan35+"TrackScanColour.png",Scan35+"TrackScanRelief.png")){
                Map35(Scan35+"TrackScanColour",1024,1024);Map35(Scan35+"TrackScanRelief",1024,1024);
            }
        }
        [MenuItem("Northline/Diagnostics/Validate full private fleet 0.3.5")]
        public static void ValidatePrivateFleet35(){
            if(!File.Exists(PrivateMarker35))throw new BuildFailedException("Private Fleet035 complete marker missing. This is not the personal five-model edition.");
            ValidateAssets();
        }
        static void Map35(string basePath,int width,int height){
            var t=Need<Texture2D>(basePath+".png");
            if(t.width!=width||t.height!=height)throw new BuildFailedException("Invalid fleet atlas dimensions: "+basePath);
        }
        static void Stock35(string key,string[] roles,Func<string,string[]> slots){
            ulong prev=ulong.MaxValue;
            foreach(string suffix in Lod35){
                string f=OptionalStock35+key+suffix+".railmesh";var m=Need<StockModel>(f);ulong n=0;
                if(m.Parts==null||m.Parts.Length!=roles.Length)throw new BuildFailedException("Fleet LOD layout: "+f);
                for(int i=0;i<roles.Length;i++){
                    var a=m.Parts[i];var names=slots(roles[i]);
                    if(!a.Mesh||a.Mesh.name!=roles[i]||a.Mesh.vertexCount<3||a.Materials==null||a.Materials.Length!=a.Mesh.subMeshCount||a.Materials.Length!=names.Length)
                        throw new BuildFailedException("Fleet role: "+f+" "+i);
                    for(int j=0;j<a.Materials.Length;j++){
                        uint indices=a.Mesh.GetIndexCount(j);
                        if(indices<3||indices%3!=0||a.Materials[j]!=names[j])throw new BuildFailedException("Fleet material / index: "+f);n+=indices/3;
                    }
                }
                if(n>=prev)throw new BuildFailedException("Fleet LOD budget: "+f);prev=n;
            }
        }
    }
}
