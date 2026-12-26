using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    // Model import adapter: material/part order is decoded from the six genuine
    // .railmesh files. Unity's importer/GPU is not exercised by this stand-in.
    internal static class StockFixture
    {
        static readonly Dictionary<string,StockModel> cached35=new Dictionary<string,StockModel>();
        public static StockModel Load(string dir,string key)
        {
            string root=Path.GetFullPath(Path.Combine(dir,"../../Stock/Resources"));string path=Path.Combine((key.StartsWith("Sosnovaya37/",StringComparison.Ordinal)||key.StartsWith("Pereezd38/",StringComparison.Ordinal)||key.StartsWith("Environment39/",StringComparison.Ordinal))?dir:root,key+".railmesh");if(!File.Exists(path))return null;
            if(cached35.TryGetValue(path,out var stored))return stored;
            bool loco=Path.GetFileName(path).StartsWith("EP20",StringComparison.Ordinal);
            using(var f=new BinaryReader(new GZipStream(File.OpenRead(path),CompressionMode.Decompress)))
            {
                var md=new StockModel();md.Parts=new StockModel.Part[f.ReadInt32()];
                for(int i=0;i<md.Parts.Length;i++)
                {
                    var m=new Mesh{name=f.ReadString(),sourceKey=key.Replace("RollingStock/","")};int nv=f.ReadInt32();m.positions=new Vector3[nv];m.normals=new Vector3[nv];m.uv=new Vector2[nv];
                    for(int k=0;k<nv;k++){m.positions[k]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());m.normals[k]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());if(loco){var n=m.normals[k];m.normals[k]=new Vector3(-n.y,n.z,n.x);}m.uv[k]=new Vector2(f.ReadSingle(),f.ReadSingle());}
                    var names=new string[f.ReadInt32()];for(int j=0;j<names.Length;j++){names[j]=f.ReadString();int n=f.ReadInt32();var ind=new List<int>(n);for(int k=0;k<n;k++)ind.Add(f.ReadInt32());m.SetTriangles(ind,j,false);}
                    if(loco&&m.name=="Body"){
                        RailSim.Editor.CollectorSplit35.Build(m,m.sourceKey,out var cut,out var head,out var fixedUp);
                        cut.sourceKey=m.sourceKey;m=cut;md.PlayerCollectorBody=cut;md.PlayerCollectorHead=head;md.TrafficCollectorRaised=fixedUp;
                    }
                    m.RecalculateBounds();md.Parts[i]=new StockModel.Part{Mesh=m,Materials=names};
                }
                cached35[path]=md;return md;
            }
        }
        static IEnumerable<Transform> Tree(Transform p){yield return p;foreach(var n in p.children)foreach(var a in Tree(n))yield return a;}
        static void Q(bool ok,string s){if(!ok)throw new Exception("Lighting material: "+s);}
        internal static void CheckLighting(RollingStock stock,RailRoute route)
        {
            var bodies=Tree(stock.transform).Where(t=>t.gameObject.name=="Body").ToArray();Q(bodies.Length==5,"wrong consist");
            var front=bodies[0].GetComponent<MeshRenderer>().sharedMaterials;var loco=front.Single(m=>m.name=="Фары ЭП20");var paint=front.Single(m=>m.name=="ЭП20 • эмаль");
            var coachLamps=bodies.Skip(1).Select(t=>t.GetComponent<MeshRenderer>().sharedMaterials.Single(m=>m.name=="Фары")).ToArray();
            Q(coachLamps.All(m=>m!=loco&&m.emission.r>0),"shared locomotive/saloon emission");
            var passenger=bodies[1].GetComponent<MeshRenderer>().sharedMaterials.Single(m=>m.name=="Вагон");
            Q(passenger.numbers["_Metallic"]==0f&&passenger.numbers["_Smoothness"]==1f&&passenger.emission.r==0,"dielectric/smoothness/no-emission fallback");
            Q(passenger.tex["_BaseMap"].name=="RollingStock/body_color" && passenger.tex["_BumpMap"].name=="RollingStock/nrm0" &&
              passenger.tex["_MetallicGlossMap"].name=="RollingStock/rough0","runtime coach texture bindings");
            Q(bodies.Skip(1).All(t=>t.GetComponent<MeshRenderer>().sharedMaterials.Contains(passenger)),"coach body finish shared");
            foreach(bool quality in new[]{false,true})foreach(float range in new[]{0f,65f,280f})
            {
                stock.UpdateDetail(route.At(ServicePlan.Halt).Position+new Vector3(range,1.8f,0),quality);
                stock.WeatherLights(false,1);Q(loco.emission.r==0&&coachLamps.All(m=>m.emission.r>0)&&paint.numbers["_Smoothness"]>.8f,"head switch dimmed coaches or wet enamel missing");
                stock.WeatherLights(true,0);Q(loco.emission.r>1&&paint.numbers["_Smoothness"]<.56f,"head switch didn't restore light");
            }
            Console.WriteLine("PASS: actual RollingStock assembly with six source part/material layouts: front headlight vs four coach lamps, on/off and wet/dry enamel across two quality profiles and three LOD distances.");
        }
    }
}
