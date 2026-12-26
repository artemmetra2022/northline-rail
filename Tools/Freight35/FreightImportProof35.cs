using System;
using System.IO;
using System.Linq;
using RailSim;
using RailSim.Editor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
internal static class FreightImportProof35
{
    static int checks;static void Q(bool ok,string s){checks++;if(!ok)throw new Exception(s);}
    public static void Main(string[] args)
    {
        foreach(string name in new[]{"Tank35","Gondola35"})
        foreach(string suf in new[]{"","Mid","Far"})
        {
            string path=Path.Combine(args[0],"Assets/Rail/Stock/Resources/RollingStock",name+suf+".railmesh");
            var ctx=new AssetImportContext{assetPath=path};new StockImporter().OnImportAsset(ctx);
            var model=ctx.Main as StockModel;int expected=name=="Tank35"?7:8;
            Q(model!=null&&model.Parts.Length==expected&&ctx.Subassets.Count==expected+1,"part count");
            long count=0,verts=0;double total=0,cos=0;
            foreach(var p in model.Parts)
            {
                var m=p.Mesh;Q(m.BoundsCalculated&&m.TangentsCalculated&&m.subMeshCount==1&& p.Materials.SequenceEqual(new[]{"Passenger"}),"import settings");
                Q(m.vertexCount<65536&&m.indexFormat==IndexFormat.UInt16,"index size");Q(m.uv.Length==m.vertexCount&&m.normals.Length==m.vertexCount,"arrays");verts+=m.vertexCount;
                for(int i=0;i<m.vertexCount;i++){var n=m.normals[i];var uv=m.uv[i];double nn=Math.Sqrt(n.x*n.x+n.y*n.y+n.z*n.z);Q(!float.IsNaN(nn==0?float.NaN:n.x)&&nn>.97&&nn<1.03&&uv.x>=0&&uv.y>=0&&uv.x<=1&&uv.y<=1,"bad vertex");}
                var idx=m.Indices(0);count+=idx.Length/3;
                for(int i=0;i<idx.Length;i+=3)
                {
                    var a=m.vertices[idx[i]];var b=m.vertices[idx[i+1]];var c=m.vertices[idx[i+2]];
                    double ux=b.x-a.x,uy=b.y-a.y,uz=b.z-a.z,vx=c.x-a.x,vy=c.y-a.y,vz=c.z-a.z;
                    double fx=uz*vy-uy*vz,fy=ux*vz-uz*vx,fz=uy*vx-ux*vy,g=Math.Sqrt(fx*fx+fy*fy+fz*fz);Q(g>1e-10,"degenerate triangle");
                    var na=m.normals[idx[i]];var nb=m.normals[idx[i+1]];var nc=m.normals[idx[i+2]];
                    double nx=na.x+nb.x+nc.x,ny=na.y+nb.y+nc.y,nz=na.z+nb.z+nc.z;
                    total+=g;cos+=(fx*nx+fy*ny+fz*nz)/Math.Max(1e-12,Math.Sqrt(nx*nx+ny*ny+nz*nz));
                }
            }
            Q(cos/total>.84,"import normals orientation");Console.WriteLine($"{name+suf}: {expected} tangent recalculated owners; {verts} vertices {count} triangles; exact imported exterior orientation {cos/total:F5}");
        }
        Console.WriteLine("PASS: "+checks+" checks through real StockImporter with UnityEditor adapter (not native Editor).");
    }
}
