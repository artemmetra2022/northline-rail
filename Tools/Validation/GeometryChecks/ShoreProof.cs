// Offline production geometry proof; does not claim renderer screenshots.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace RailSim
{
    internal static class ShoreProof
    {
        static void Test(bool ok,string why){if(!ok)throw new InvalidOperationException("Shore geometry: "+why);}
        internal static void Run(RailRoute route)
        {
            var meshes=new List<Mesh>();var material=new Material();
            var coast=new CoastDressing(meshes,material);
            int total=0,chunks=0,lake=0,inlet=0;int tn=0,tm=0,tf=0,maxNear=0;
            int[] model=new int[3];long gpuBytes=0,peakBytes=0;
            var nearByChunk=new Dictionary<int,int>();
            for(int start=-350;start<6050;start+=100)
            {
                var plan=CoastDressing.Plan(route,start);var repeated=CoastDressing.Plan(route,start);
                Test(plan.Count==repeated.Count,"deterministic count");
                var parent=new GameObject("ShoreProof "+start);int prior=meshes.Count;coast.Build(parent.transform,route,start);
                Test(parent.transform.children.Count==(plan.Count>0?1:0),"per-rock game objects or empty batch");
                if(plan.Count==0){Test(meshes.Count==prior,"empty batch");continue;}chunks++;
                for(int k=0;k<plan.Count;k++)
                {
                    var rock=plan[k];var r2=repeated[k];
                    Test(rock.D==r2.D&&rock.X==r2.X&&rock.Base.y==r2.Base.y&&rock.Width==r2.Width,"deterministic transforms");
                    float radius=rock.Width*.72f;
                    Test(rock.X-radius>=13.399f&&rock.X+radius<=115f,"rail clearance/side");
                    Test((rock.D-radius>2292&&rock.D+radius<2742)||(rock.D-radius>4810&&rock.D+radius<5205)||(rock.D-radius>5470&&rock.D+radius<5940),"station and boat exclusion");
                    Test(rock.D-radius>=start&&rock.D+radius<=start+100,"section footprint");
                    float y=Countryside.Surface(route,rock.X,rock.D).y;
                    Test(rock.Base.y<=y+.001f&&rock.Base.y>=y-rock.Height*.24f-.201f,"anchored into terrain");
                    Test(float.IsFinite(rock.Base.y),"invalid placement");
                    model[rock.Model]++;total++;if(start<3000)lake++;else inlet++;
                }
                Test(meshes.Count==prior+3,"LOD mesh allocation");
                var ren=parent.transform.children[0].GetComponent<MeshRenderer>();var filter=parent.transform.children[0].GetComponent<MeshFilter>();
                Test(ren.sharedMaterial==material,"shared corridor material");
                var a=meshes[prior];var b=meshes[prior+1];var c=meshes[prior+2];
                int n=a.triangles.Length/3,m=b.triangles.Length/3,f=c.triangles.Length/3;
                Test(n>m*2&&m>f*2&&n<50000,"LOD detail budget");
                tn+=n;tm+=m;tf+=f;maxNear=Math.Max(n,maxNear);nearByChunk[start]=n;long chunkBytes=0;
                foreach(var mesh in new[]{a,b,c})
                {
                    // float3 position + float3 normal + color RGBA8: 28 bytes. UInt16/UInt32 indices.
                    chunkBytes+=mesh.positions.Length*28L+mesh.triangles.Length*(mesh.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32?4L:2L);
                    Test(mesh.positions.Length==mesh.colors.Length&&mesh.positions.Length==mesh.normals.Length,"vertex attributes");
                    Test(mesh.triangles.All(i=>i>=0&&i<mesh.positions.Length),"index range");
                    Test(mesh.normals.All(norm=>norm.sqrMagnitude>.8f&&norm.sqrMagnitude<1.2f),"unit normals");
                    Test(mesh.colors.All(col=>col.a==SceneryMesh.Stone)&&mesh.colors.Select(col=>col.r).Distinct().Count()>16,"photographic diffuse and corridor finish");
                }
                gpuBytes+=chunkBytes;peakBytes=Math.Max(peakBytes,chunkBytes);
                coast.Update(start+50,true,0);Test(filter.sharedMesh==a&&ren.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.On,"near mesh");
                coast.Update(start+50+300,true,0);Test(filter.sharedMesh==b&&ren.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,"mid mesh");
                coast.Update(start+50+800,true,0);Test(filter.sharedMesh==c,"far mesh");
                coast.Update(start+50+120,true,2);Test(filter.sharedMesh==b,"pressure reduced detail");
                Test(meshes.Count==prior+3,"update allocated mesh");
                coast.Update(start+50,false,0);coast.Update(start+50+105,false,0);
                Test(filter.sharedMesh==a,"near hysteresis retains geometry while creeping");
                coast.Update(start+50+113,false,0);coast.Update(start+50+94,false,0);
                Test(filter.sharedMesh==b,"near hysteresis prevents repeat swap on reverse");
                coast.Update(start+50+87,false,0);Test(filter.sharedMesh==a,"near hysteresis eventually returns");
            }
            Test(chunks>=9&&lake>=30&&inlet>=80&&model.All(n=>n>20),"coverage of both existing wet areas and all 3 scans");
            int peakStandard=0;
            for(int start=-350;start<6050;start+=100)
            {int n=0;for(int z=-100;z<=100;z+=100)if(nearByChunk.TryGetValue(start+z,out int tri))n+=tri;peakStandard=Math.Max(peakStandard,n);}
            Test(peakStandard<=150000&&gpuBytes<=25L*1024*1024,"Android shoreline resident GPU geometry or three near-chunk budget");
            coast.Dispose();
            Console.WriteLine($"PASS: shoreline scanned terrain anchors {total} placements ({lake} lake, {inlet} inlet), {chunks} renderers, 3 meshes/chunk, triangles total near/mid/far {tn}/{tm}/{tf}, peak near/chunk {maxNear}; deterministic placement, terrain embedding, stations/rail clearance, actual indexed mesh/LOD/shadow/pressure; resident vertex+index buffer estimate {gpuBytes/1048576d:F2} MiB ({gpuBytes} bytes), peak chunk {peakBytes/1048576d:F2} MiB, peak standard 3-chunk near triangles {peakStandard}.");
        }
    }
}
