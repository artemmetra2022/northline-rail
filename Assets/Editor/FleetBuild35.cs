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
        const string Way71="Assets/Rail/World/Resources/Track71/";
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
            ValidateSosnovaya37();ValidateEp20Cab39();
            if(File.Exists(PrivateMarker35))ValidateCab38();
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
            ValidateTrack71();
        }
        static void ValidateTrack71(){
            // Catch a manual overlay that forgot to delete superseded assets.
            if(Directory.Exists(World+"TrackScan35")
               ||Directory.Exists(World+"Forest70")&&Directory.GetFiles(World+"Forest70","*.bytes").Length!=0
               ||File.Exists("Assets/StreamingAssets/forest70.pak"))
                throw new BuildFailedException("Mixed railway assets. Install Track71 in a fresh working copy.");
            Need<Shader>(World+"Forest70/ForestSurface.shader");
            // Both station decks, all three rail maps, both procedural atlases
            // and every station texture belong in a normal offline player.
            foreach(string name in new[]{"Quarry","Tooling","RailBed","RailSlope","RailFinish"})
                Map35(Way71+name,1024,1024);
            foreach(string site in new[]{"Oak","Fir"}){
                var packet=Need<TextAsset>(Way71+site+".bytes");
                var bytes=packet.bytes;
                if(bytes.Length<64||bytes[0]!=31||bytes[1]!=139)
                    throw new BuildFailedException("Invalid track packet: "+site);
                using(var file=new MemoryStream(bytes,false))
                using(var zip=new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionMode.Decompress))
                using(var reader=new BinaryReader(zip)){
                    if(reader.ReadUInt32()!=0x31374c4e || reader.ReadByte()!=(site=="Oak"?13:12))
                        throw new BuildFailedException("Incorrect track resource version: "+site);
                }
                for(int i=0;i<(site=="Oak"?7:6);i++){
                    bool signs=i==(site=="Oak"?2:1);
                    Need<Texture2D>(Way71+site+i+(signs?".png":".jpg"));
                }
            }
        }
        static void ValidateCab38(){
            const string dir="Assets/Rail/Stock/Resources/Vl85Cab38/";
            var ready=Need<TextAsset>(dir+"Cab038Ready.bytes");if(!ready.bytes.SequenceEqual(System.Text.Encoding.ASCII.GetBytes("VL85-CAB-v3/038")))throw new BuildFailedException("VL85 CAB 038 marker");
            foreach(var key in new[]{"Desk","DeskMobile"}){
                var m=Need<StockModel>(dir+key+".railmesh");if(m.Parts.Length!=28)throw new BuildFailedException("Incomplete VL85 cabin "+key);
                var names=new HashSet<string>();foreach(var p in m.Parts){if(!p.Mesh||!names.Add(p.Mesh.name)||p.Materials.Length!=p.Mesh.subMeshCount||p.Mesh.vertexCount<3||p.Materials.Any(x=>!x.StartsWith("Cab38_",StringComparison.Ordinal)))throw new BuildFailedException("VL85 cabin role/material: "+key);}
                if(!new[]{"Shell","Wheel","Brake","Aux","Reverse","Gauge8","WipeL","WipeR","Emergency","PantoA","PantoB"}.All(names.Contains))throw new BuildFailedException("VL85 interactive cab incomplete");
            }
            foreach(var x in new[]{"ResinNormalN","ResinFinishS0","RubberNormalN","RubberFinishS0","PaintNormalN","PaintFinishS0","EnamelNormalN","EnamelFinishS0","SteelNormalN","SteelFinishS87","HideNormalN","HideFinishS0"})Map35(dir+x,512,512);
        }
        static void ValidateSosnovaya37(){
            const string dir="Assets/Rail/World/Resources/Sosnovaya37/";if(!Directory.Exists(dir))return;
            foreach(string k in new[]{"Palette","Paving","Signs"}){var t=Need<Texture2D>(dir+k+".png");if(t.width>1024||t.height>1024)throw new BuildFailedException("Station atlas exceeds budget: "+k);}
            foreach(string k in new[]{"SignalSkin37","SignalNormal37"}){var t=Need<Texture2D>(dir+k+".png");if(t.width!=2048||t.height!=2048)throw new BuildFailedException("Native signal texture budget: "+k);}
            var walk=Need<StockModel>(dir+"Walk.railmesh");if(walk.Parts.Length!=1||walk.Parts[0].Mesh.name!="Walkable"||walk.Parts[0].Mesh.GetIndexCount(0)!=818*3)throw new BuildFailedException("Station collision mesh incomplete");
            var p=Need<TextAsset>(dir+"BridgeWalk.bytes");if(p.bytes.Length!=8+431*12||BitConverter.ToUInt32(p.bytes,0)!=0x37305742)throw new BuildFailedException("Station walkway incomplete");
            foreach(string group in new[]{"Station","Signal"}){ulong last=ulong.MaxValue;foreach(var lod in Lod35){var m=Need<StockModel>(dir+group+lod+".railmesh");var names=new HashSet<string>();
                ulong total=0;foreach(var part in m.Parts){if(!part.Mesh||!names.Add(part.Mesh.name)||part.Materials.Length!=part.Mesh.subMeshCount||part.Materials.Any(x=>x!="Palette"&&x!="Paving"&&x!="Signs"&&!x.StartsWith("Author",StringComparison.Ordinal)&&!x.StartsWith("Glass",StringComparison.Ordinal)))throw new BuildFailedException("Station material/mesh contract: "+group+lod);
                    for(int i=0;i<part.Mesh.subMeshCount;i++)total+=part.Mesh.GetIndexCount(i)/3;}
                if(!names.SetEquals(group=="Station"?new[]{"Base","Bridge","Cell0","Cell1","Cell2","Cell3","Cell4","Cell5"}:new[]{"Mast","Yellow","Green","Red","Moon"})||total<1000||total>=last)throw new BuildFailedException("Station LOD contract: "+group+lod);last=total;
            }}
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
