using System;
using System.Collections.Generic;
using UnityEngine;
namespace RailSim
{
    internal static class VegProof29
    {
        static void Check(bool ok,string detail){if(!ok)throw new InvalidOperationException("Flora29: "+detail);}
        internal static void Run(RailRoute route)
        {
            var parent=new GameObject("Flora headless proof").transform;
            using(var assets=new VegAsset())
            {
                for(int spec=0;spec<VegAsset.Species;spec++)
                for(int l=0;l<VegAsset.Levels;l++)
                {
                    var m=assets.Meshes[spec,l];
                    Check(m.vertices.Length>0&&m.uv.Length==m.vertices.Length,"mesh stream");
                    foreach(var coord in m.uv){
                        float u=coord.x*8f,vv=(1f-coord.y)*8f;
                        Check(u>=0&&u<8&&vv>=0&&vv<8&&u-(int)u>=.0029f&&u-(int)u<=.9971f&&
                            vv-(int)vv>=.0029f&&vv-(int)vv<=.9971f,"atlas gutter");
                    }
                    Check(assets.TriangleCount(spec,l)==(l==1?6:l==2?4:m.triangles.Length/3),"triangle budget");
                    if(l==0)Check(assets.TriangleCount(spec,l)<=new[]{2520,1646,1942,3562,4598,360,304,72}[spec],"hard near budget");
                    var box=VegPlan.Envelope(new VegPlan.Plant(0,20,1,0,1,spec),Vector3.zero);
                    // Envelope is independent of per-tree yaw and covers every LOD template.
                    foreach(var v in m.vertices)
                        Check(Mathf.Sqrt(v.x*v.x+v.z*v.z)<=box.size.x*.5f+.001f&&v.y>=-.05f&&v.y<=1.05f,"crown envelope "+m.name);
                }
            }
            int positions=0,casts=0,checkedPlacements=0,discarded=0;
            foreach(JourneyId j in Enum.GetValues(typeof(JourneyId)))
            {
                int end=CapePlan.Coastal(j)?VegPlan.CoastEnd:VegPlan.BaseEnd;
                for(int chunk=VegPlan.Start;chunk<end;chunk+=VegPlan.Chunk)
                {
                    var rays=VegPlan.SightRays(route,chunk);casts+=rays.Count;
                    foreach(var p in VegPlan.Build(chunk))
                    {
                        if(!VegPlan.Clear(p.D,p.X,p.Shrub,j)||!VegPlan.Dry(route,p))continue;
                        var root=Countryside.Surface(route,p.X,p.D)-Vector3.up*(p.Shrub?.035f:.18f);
                        if(!VegPlan.FootprintClear(p,j))continue;
                        if(!VegPlan.SightSafe(p,root,rays)){discarded++;continue;}
                        checkedPlacements++;
                        float radius=VegPlan.Envelope(p,root).size.x*.5f;
                        foreach(var site in WorkerSites34.Sites)
                            Check(Mathf.Abs(p.D-site.S)>=radius+3.0f||Mathf.Abs(p.X-site.X)>=radius+2.5f,"worker tool envelope");

                        foreach(var ray in rays)Check(!VegPlan.Blocks(ray,VegPlan.Envelope(p,root)),"occupied signal sightline");
                    }
                }
                using(var draw=new VegRender(route,parent,new Material()))
                {
                    Check(draw.Ready,"resource load failed");
                    // Restore/switch on both routes, including local halt and reverse siding.
                    var sites=CapePlan.Coastal(j)?new[]{48,1250,1500,1940,3050,3550,4020,5450}:new[]{48,1250,1500,1940,3050};
                    foreach(int s in sites)
                    {
                        SceneryInstances29.Reset();
                        var eyeFrame=route.At(s-60);var eye=eyeFrame.Position+eyeFrame.Rotation*new Vector3(.75f,3.59f,9.35f);
                        draw.Update(s-60,eye,j,true,0);positions++;
                        Check(draw.Ready&&draw.Instances>0&&draw.DrawCalls==SceneryInstances29.Submitted.Count,"empty submissions");
                        Check(draw.ActiveChunks<=26,"unbounded chunks");
                        foreach(var d in SceneryInstances29.Submitted)
                        {
                            Check(d.Matrices.Length>0&&d.Matrices.Length<=1023,"GPU batch capacity");
                            Check(d.Params.material.enableInstancing,"instancing material");
                            var b=d.Params.worldBounds;var low=b.center-b.size*.5f;var high=b.center+b.size*.5f;
                            foreach(var x in d.Matrices)
                            {
                                // Actual near/far template extrema, transformed by submitted matrix, are bounded.
                                var mb=d.Mesh.bounds;var c=mb.center;var ext=mb.size*.5f;
                                for(int u=-1;u<=1;u+=2)for(int v=-1;v<=1;v+=2)for(int w=-1;w<=1;w+=2)
                                {
                                    var p=x.MultiplyPoint3x4(c+new Vector3(u*ext.x,v*ext.y,w*ext.z));
                                    Check(p.x>=low.x-.05f&&p.x<=high.x+.05f&&p.y>=low.y-.05f&&p.y<=high.y+.05f&&p.z>=low.z-.05f&&p.z<=high.z+.05f,"submission outside tight aggregate bounds");
                                }
                            }
                        }
                    }
                }
            }
            foreach(int pressure in new[]{0,1,2})foreach(bool ultra in new[]{false,true})
            {
                int minB=int.MaxValue,maxB=0,minI=int.MaxValue,maxI=0;long minT=long.MaxValue,maxT=0,minS=long.MaxValue,maxS=0;
                foreach(float d in new[]{48f,750f,1500f,1940f,3050f,4020f,5200f})
                {
                    using(var draw=new VegRender(route,parent,new Material()))
                    {
                        var e=route.At(d);var eye=e.Position+e.Rotation*new Vector3(.75f,3.59f,9.35f);
                        for(int warm=0;warm<12;warm++){SceneryInstances29.Reset();draw.Update(d,eye,JourneyId.Meet707,ultra,pressure);}
                        Check(draw.DrawCalls>0&&draw.Instances>0,"pressure mode lost forest");
                        long tris=0,shadow=0;
                        foreach(var submission in SceneryInstances29.Submitted)
                        {
                            long n=(long)submission.Mesh.triangles.Length*submission.Matrices.Length;
                            tris+=n;if(submission.Params.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.On)shadow+=n;
                        }
                        minB=Math.Min(minB,draw.DrawCalls);maxB=Math.Max(maxB,draw.DrawCalls);minI=Math.Min(minI,draw.Instances);maxI=Math.Max(maxI,draw.Instances);
                        minT=Math.Min(minT,tris);maxT=Math.Max(maxT,tris);minS=Math.Min(minS,shadow);maxS=Math.Max(maxS,shadow);
                    }
                }
                Console.WriteLine("Flora29 budget ultra="+ultra+" pressure="+pressure+" batches="+minB+".."+maxB+" instances="+minI+".."+maxI+" submitted indices="+minT+".."+maxT+" shadow indices="+minS+".."+maxS);
            }
            // Unsupported device path retains the legacy world.
            SystemInfo.supportsInstancing=false;
            using(var fallback=new VegRender(route,parent,new Material()))Check(!fallback.Ready,"unsupported instancing fallback");
            SystemInfo.supportsInstancing=true;
            SceneryInstances29.Reset();
            Console.WriteLine("PASS flora35: eight authored CC0 models, all three LODs, "+checkedPlacements+" retained placement envelopes, "+discarded+" conservative sight removals across five journeys, "+casts+" chunk ray sets, "+positions+" actual warm-start captures; instancing fallback checked.");
        }
    }
}

