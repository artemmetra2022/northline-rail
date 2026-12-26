using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEngine;
namespace RailSim.Editor {
 public static partial class AndroidBuild {
    static void ValidateEp20Cab39(){
        string[] names={"Shell","Power","Brake","Open","Close","Emergency","Sweep","Panto","Horn","Whistle","Head","Dome","Pointer0","Pointer1","Pointer2","Pointer3","Pointer4"};
        for(int i=0;i<2;i++){
            string key=i==0?"Interior":"InteriorMobile";
            var m=Need<StockModel>("Assets/Rail/Stock/Resources/Ep20Cab39/"+key+".railmesh");
            if(m.Parts==null||m.Parts.Length!=17)throw new BuildFailedException("Incomplete author EP20 cab "+key);
            var found=new HashSet<string>();ulong tris=0;int slots=0;
            foreach(var p in m.Parts){
                if(!p.Mesh||!found.Add(p.Mesh.name)||p.Mesh.vertexCount<3||p.Materials==null||p.Materials.Length!=p.Mesh.subMeshCount)throw new BuildFailedException("Invalid EP20 part "+key);
                for(int j=0;j<p.Materials.Length;j++){var s=p.Materials[j];if(!s.StartsWith("E39_",StringComparison.Ordinal)||!int.TryParse(s.Substring(4),out int id)||id<0||id>=32)throw new BuildFailedException("Missing EP20 material "+key);
                    uint ix=p.Mesh.GetIndexCount(j);if(ix<3||ix%3!=0)throw new BuildFailedException("Broken EP20 submesh "+s);tris+=ix/3;slots++;}
            }
            if(!found.SetEquals(names)||slots!=55||tris!=(ulong)(i==0?338491:125764))throw new BuildFailedException("EP20 cabin missing authored geometry or interactive part: "+key);
        }
    }
 }
}
