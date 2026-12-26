using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using RailSim;
using RailSim.Editor;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal static class ImportChecks31
{
    static int n;
    const string Marker="Assets/Rail/Resources/PrivateFleet035Ready.txt", OptionalStock="Assets/Rail/Stock/Resources/", Scan= "Assets/Rail/World/Resources/TrackScan35/";
    static readonly string[] OptionalFamilies={"RollingStock/Tank35","RollingStock/Gondola35","Double35/DoubleDeck","Vl85Private35/VL85"};
    const string Generated="Assets/Generated", World="Assets/Rail/World/Resources/",
        Stock="Assets/Rail/Stock/Resources/RollingStock/", Seed=Generated+"/Resources/NorthlineFloraInstancing.mat",
        Atlas=World+"Flora29/Atlas.png", Veg=World+"Flora29/Veg.shader",
        Post="Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
    static void C(bool ok,string why){n++;if(!ok)throw new InvalidOperationException(why);}
    static void BuildMustFail(Action a,string contains)
    {
        try{a();}catch(BuildFailedException ex){C(ex.Message.Contains(contains),"unexpected build diagnostic "+ex.Message);return;}
        throw new InvalidOperationException("validator accepted invalid "+contains);
    }
    static void ImportMustFail(string path,string label,Type type)
    {
        var ctx=new AssetImportContext{assetPath=path};
        try{new StockImporter().OnImportAsset(ctx);}
        catch(Exception e){C(type.IsAssignableFrom(e.GetType())&&ctx.Main==null,"incorrect rejection "+label+": "+e.GetType());Console.WriteLine("Rejected "+label+": "+e.GetType().Name);return;}
        throw new InvalidOperationException("accepted "+label);
    }
    static uint U32(byte[] b,int p)=>((uint)b[p]<<24)|((uint)b[p+1]<<16)|((uint)b[p+2]<<8)|b[p+3];
    static Texture2D Png(string file)
    {
        byte[] b=new byte[24];
        using(var s=File.OpenRead(file))C(s.Read(b,0,b.Length)==24&&U32(b,0)==0x89504e47&&U32(b,4)==0x0d0a1a0a&&U32(b,12)==0x49484452,"PNG header "+file);
        int w=checked((int)U32(b,16)),h=checked((int)U32(b,20));C(w>0&&h>0,"PNG dimensions");
        return new Texture2D{name=Path.GetFileNameWithoutExtension(file),width=w,height=h};
    }

    // Verify the OUTPUT of the production ScriptedImporter, rather than rereading
    // the on-disk normal and merely assuming the importer used the right transform.
    static void NormalFrames32(string path, StockModel model)
    {
        using var raw = File.OpenRead(path);
        using var zipped = new GZipStream(raw,CompressionMode.Decompress);
        using var reader = new BinaryReader(zipped);
        string name=Path.GetFileNameWithoutExtension(path);
        bool loco=name.StartsWith("EP20",StringComparison.Ordinal);
        bool imported35=name.StartsWith("DoubleDeck")||name.StartsWith("Tank35")||name.StartsWith("Gondola35")||name.StartsWith("VL85");
        bool reverse=name.StartsWith("VL85");
        int partCount=reader.ReadInt32(),vertices=0,tris=0;double cosine=0,area=0;
        C(partCount==model.Parts.Length,"normal audit part count");
        foreach(var part in model.Parts)
        {
            var m=part.Mesh;int wrong=0;
            C(m.name==reader.ReadString(),"normal audit pivot");
            int count=reader.ReadInt32();
            if(loco&&m.name=="Body")
            {
                CollectorGeometryAudit35.ReadBody(reader,model,part,name,count,C,ref vertices,ref tris,ref cosine,ref area);
                continue;
            }
            C(count==m.vertexCount,"normal audit vertex count");vertices+=count;
            for(int i=0;i<count;i++){
                float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle(),nx=reader.ReadSingle(),ny=reader.ReadSingle(),nz=reader.ReadSingle(),u=reader.ReadSingle(),v=reader.ReadSingle();
                var actual=m.normals[i];var pos=m.vertices[i];var uv=m.uv[i];
                if(pos.x!=x||pos.y!=y||pos.z!=z||uv.x!=u||uv.y!=v||actual.x!=(loco?-ny:nx)||actual.y!=(loco?nz:ny)||actual.z!=(loco?nx:nz))wrong++;
                if(imported35){double len=Math.Sqrt(nx*nx+ny*ny+nz*nz);if(Math.Abs(len-1)>.0001)wrong++;}
            }
            C(wrong==0,"imported basis/position/UV mismatch "+name+"/"+m.name);
            int slots=reader.ReadInt32();C(slots==m.subMeshCount,"normal audit slot count");
            for(int j=0;j<slots;j++){
                C(reader.ReadString()==part.Materials[j],"normal audit material order");int n=reader.ReadInt32();var ids=m.Indices(j);C(n==ids.Length,"normal audit index count");
                int bad=0;for(int k=0;k<n;k++)if(reader.ReadInt32()!=ids[k])bad++;
                C(bad==0,"index topology changed");tris+=n/3;
                for(int k=0;k<n;k+=3){
                    int aa=ids[k],bb=ids[k+1],cc=ids[k+2];var a=m.vertices[aa];var b=m.vertices[bb];var c=m.vertices[cc];
                    double ux=b.x-a.x,uy=b.y-a.y,uz=b.z-a.z,vx=c.x-a.x,vy=c.y-a.y,vz=c.z-a.z;
                    double fx=uz*vy-uy*vz,fy=ux*vz-uz*vx,fz=uy*vx-ux*vy;double mag=Math.Sqrt(fx*fx+fy*fy+fz*fz);if(mag<1e-9)continue;
                    var aN=m.normals[aa];var bN=m.normals[bb];var cN=m.normals[cc];
                    double px=aN.x+bN.x+cN.x,py=aN.y+bN.y+cN.y,pz=aN.z+bN.z+cN.z,ln=Math.Sqrt(px*px+py*py+pz*pz);if(ln<1e-9)continue;
                    area+=mag;cosine+=(fx*px+fy*py+fz*pz)/ln;
                }
            }
        }
        if(imported35)foreach(var part in model.Parts)if(part.Mesh.name=="Body"||part.Mesh.name=="BodyA"||part.Mesh.name=="BodyB")Outer35(name,part.Mesh);
        C(zipped.ReadByte()==-1,"unexpected trailing geometry");double align=cosine/area;
        // Existing calculation is -RH cross (clockwise convention), NOT numpy.cross.
        // Double/Tank/Gondola and legacy EP20/Coach are positive in this convention;
        // VL85 uses opposite winding. Their existing materials cull neither side.
        // Simplified gondola smooth normals differ from the actual flat triangle plane.
        double threshold=imported35?(name.StartsWith("Gondola35")?.86:name.StartsWith("VL85")?.97:.97):(name=="EP20"||name=="Coach"?.98:.80);
        C(area>0&&(reverse?-align:align)>threshold,"surface normal convention mismatch "+name+" "+align);
        Console.WriteLine("LIGHT32 imported "+name+": "+vertices+" vertex/UV/normals; "+tris+" triangles unchanged; area-weighted signed face/normal cosine "+align.ToString("F5",System.Globalization.CultureInfo.InvariantCulture));
    }
    // Cast transverse parallel rays at an external shell, independent of winding.
    // The highest/lowest X hit at a Y/Z sample is by definition the visible silhouette
    // surface from that side: no assumption about normal direction on inner walls.
    static void Outer35(string name,Mesh mesh)
    {
        var pos=mesh.vertices;var normal=mesh.normals;
        double ymin=Math.Max(1.3,pos.Min(p=>p.y)), ymax=Math.Min(3.5,pos.Max(p=>p.y));
        double zmin=pos.Min(p=>p.z),zmax=pos.Max(p=>p.z);
        int hitL=0,hitR=0,goodL=0,goodR=0;
        double sumL=0,sumR=0;
        var ids=Enumerable.Range(0,mesh.subMeshCount).SelectMany(mesh.Indices).ToArray();
        for(int yi=0;yi<8;yi++)for(int zi=0;zi<11;zi++){
            double y=ymin+(ymax-ymin)*(yi+.5)/8,z=zmin+(zmax-zmin)*(.08+.84*(zi+.5)/11);
            double left=double.PositiveInfinity,right=double.NegativeInfinity,nl=0,nr=0;
            for(int i=0;i<ids.Length;i+=3){
                int ia=ids[i],ib=ids[i+1],ic=ids[i+2];var a=pos[ia];var b=pos[ib];var c=pos[ic];
                if(y<Math.Min(a.y,Math.Min(b.y,c.y))||y>Math.Max(a.y,Math.Max(b.y,c.y))||z<Math.Min(a.z,Math.Min(b.z,c.z))||z>Math.Max(a.z,Math.Max(b.z,c.z)))continue;
                double by=b.y-a.y,bz=b.z-a.z,cy=c.y-a.y,cz=c.z-a.z,d=by*cz-bz*cy;
                if(Math.Abs(d)<1e-10)continue;
                double u=((y-a.y)*cz-(z-a.z)*cy)/d,v=(by*(z-a.z)-bz*(y-a.y))/d;
                if(u<0||v<0||u+v>1)continue;
                double x=a.x+u*(b.x-a.x)+v*(c.x-a.x),nx=(1-u-v)*normal[ia].x+u*normal[ib].x+v*normal[ic].x;
                if(x<left){left=x;nl=nx;}if(x>right){right=x;nr=nx;}
            }
            if(left<-.8&&Math.Abs(nl)>.25){hitL++;if(nl<0)goodL++;sumL-=nl;}
            if(right>.8&&Math.Abs(nr)>.25){hitR++;if(nr>0)goodR++;sumR+=nr;}
        }
        C(hitL>=10&&hitR>=10&&goodL>=hitL*.75&&goodR>=hitR*.75&&sumL/hitL>.35&&sumR/hitR>.35,"external transverse surface normals "+name+"/"+mesh.name+" "+goodL+"/"+hitL+" "+goodR+"/"+hitR);
        Console.WriteLine($"Exterior ray normals {name}/{mesh.name}: {goodL}/{hitL} left; {goodR}/{hitR} right; signed means {sumL/hitL:F3}/{sumR/hitR:F3}");
    }
    static void Register(string root)
    {
        foreach(string path in Directory.GetFiles(Path.Combine(root,"Assets","Rail"),"*",SearchOption.AllDirectories))
        {
            string rel=Path.GetRelativePath(root,path).Replace('\\','/'),ext=Path.GetExtension(path);
            UnityEngine.Object value=null;
            switch(ext)
            {
                case ".shader":
                    Match shader=Regex.Match(File.ReadAllText(path),"Shader\\s+\"([^\"]+)\"");
                    C(shader.Success,"shader name "+rel);
                    value=new Shader{name=shader.Groups[1].Value};break;
                case ".png":value=Png(path);break;
                case ".txt":
                    if(rel!=Marker)break;goto case ".bytes";
                case ".bytes":
                    var b=File.ReadAllBytes(path);C(b.Length>0,"empty bytes "+rel);
                    value=new TextAsset{name=Path.GetFileNameWithoutExtension(path),bytes=b};break;
                case ".ttf":
                    byte[] f=File.ReadAllBytes(path);C(f.Length>=12&&U32(f,0)==0x00010000,"font signature "+rel);
                    // Dynamic import is assumed by this adapter; no native font importer.
                    value=new Font{name=Path.GetFileNameWithoutExtension(path),dynamic=true};break;
                case ".railmesh":
                    var context=new AssetImportContext{assetPath=path};
                    new StockImporter().OnImportAsset(context);
                    var stock=context.Main as StockModel;
                    C(stock!=null&&stock.Parts!=null&&context.Subassets.Count==stock.Parts.Length+1+(Path.GetFileNameWithoutExtension(path).StartsWith("EP20")?2:0)&&context.Subassets["Stock"]==stock,"imported main/subassets "+rel);
                    long v=0,tri=0,slots=0;int wide=0,tangents=0;
                    foreach(var part in stock.Parts)
                    {
                        var m=part.Mesh;
                        C(m&&m.vertexCount>0&&context.Subassets[m.name]==m&&m.BoundsCalculated,"missing mesh/bounds");
                        C(m.normals.Length==m.vertexCount&&m.uv.Length==m.vertexCount&&m.subMeshCount==part.Materials.Length,"channel/slot count");
                        C(m.TangentsCalculated==part.Materials.Contains("Passenger"),"actual tangent API call");
                        C(m.indexFormat==(m.vertexCount>65535?IndexFormat.UInt32:IndexFormat.UInt16),"index format");
                        if(m.indexFormat==IndexFormat.UInt32)wide++;
                        if(m.TangentsCalculated)tangents++;
                        for(int i=0;i<m.subMeshCount;i++)
                        {
                            int count=m.Indices(i).Length;
                            C(count>0&&count%3==0&&!string.IsNullOrEmpty(part.Materials[i]),"empty/bad slot");
                            tri+=count/3;slots++;
                        }
                        v+=m.vertexCount;
                    }
                    Console.WriteLine($"{Path.GetFileName(path)}: {stock.Parts.Length} submesh owners, {v} vertices, {tri} triangles, {slots} material slots; {wide} wide-index meshes, {tangents} tangent calls");
                    NormalFrames32(path,stock);value=stock;break;
            }
            if(value!=null)AssetDatabase.Assets.Add(rel,value);
        }
        var atlas=(Texture2D)AssetDatabase.Assets[Atlas];C(atlas.width==4096&&atlas.height==2048,"actual PNG dimensions");
        string meta=File.ReadAllText(Path.Combine(root,Atlas+".meta"));
        int android=meta.IndexOf("buildTarget: Android",StringComparison.Ordinal);
        C(android>=0&&meta.Substring(android).Contains("maxTextureSize: 4096")&&meta.Substring(android).Contains("overridden: 1"),"atlas Android import override");
        // URP package is a separate dependency; stub only its AssetDatabase product.
        AssetDatabase.Assets[Post]=new PostProcessData();
        var raw=AssetDatabase.Assets.Keys.Where(x=>x.EndsWith(".railmesh")).ToArray();
        int expected=6;foreach(var family in OptionalFamilies){int found=new[]{"","Mid","Far"}.Count(x=>raw.Contains(OptionalStock+family+x+".railmesh")); C(found==0||found==3,"partial raw fleet family "+family);expected+=found;}
        C(raw.Length==expected,"unexpected stock file count");
        if(File.Exists(Path.Combine(root,Marker)))C(raw.Length==18,"private full requires 18 raw stock files");
        Console.WriteLine("Registered "+raw.Length+" real railmesh archives");
    }
    static void CorruptFixtures(string temp)
    {
        Directory.CreateDirectory(temp);
        string target=Path.Combine(temp,"damaged.railmesh");
        try
        {
            File.WriteAllBytes(target,new byte[]{0,1,2,3});ImportMustFail(target,"invalid gzip",typeof(InvalidDataException));
            using(var s=File.Create(target))using(var gz=new GZipStream(s,CompressionMode.Compress))using(var w=new BinaryWriter(gz))
            {w.Write(1);w.Write("Body");w.Write(3);w.Write(1f);}
            ImportMustFail(target,"truncated logical mesh",typeof(EndOfStreamException));
            using(var s=File.Create(target))using(var gz=new GZipStream(s,CompressionMode.Compress))using(var w=new BinaryWriter(gz))
            {
                w.Write(1);w.Write("Body");w.Write(3);
                for(int i=0;i<3;i++)for(int k=0;k<8;k++)w.Write((float)i);
                w.Write(1);w.Write("Body");w.Write(3);w.Write(0);w.Write(1);w.Write(3);
            }
            // This failure is enforced by the adapter's independent SetTriangles range check;
            // it does not prove what Unity's native Mesh implementation does with bad indices.
            ImportMustFail(target,"out-of-range triangle index (adapter guard)",typeof(ArgumentOutOfRangeException));
        }
        finally{File.Delete(target);}
    }
    static void Validate()
    {
        var veg=(Shader)AssetDatabase.Assets[Veg];var atlas=(Texture2D)AssetDatabase.Assets[Atlas];
        var post=AssetDatabase.Assets[Post];
        AssetDatabase.Assets.Remove(Post);
        BuildMustFail(AndroidBuild.PrepareRendering,"post-processing resources");
        AssetDatabase.Assets[Post]=post;
        SerializedObject.HasSoftField=false;
        BuildMustFail(AndroidBuild.PrepareRendering,"soft-shadow field");
        SerializedObject.HasSoftField=true;
        AndroidBuild.PrepareRendering();
        PlayerSettings.Android.optimizedFramePacing=false;
        BuildMustFail(AndroidBuild.ValidateAndroidPacing34,"Swappy");
        PlayerSettings.Android.optimizedFramePacing=true;
        AndroidBuild.ValidateAndroidPacing34();
        var seed=(Material)AssetDatabase.Assets[Seed];
        var pipeline=(UniversalRenderPipelineAsset)AssetDatabase.Assets[Generated+"/Northline.asset"];
        C(pipeline==GraphicsSettings.defaultRenderPipeline&&pipeline==QualitySettings.renderPipeline&&pipeline.Soft&&pipeline.supportsHDR&&
            pipeline.shadowDistance==155&&pipeline.shadowCascadeCount==2&&pipeline.mainLightShadowmapResolution==2048&&pipeline.msaaSampleCount==4,"pipeline configuration");
        C(seed.enableInstancing&&seed.shader==veg&&seed.GetTexture("_MainTex")==atlas,"seed creation");
        var coach=(Material)AssetDatabase.Assets[Generated+"/Resources/CoachPaint.mat"];
        var glow=(Material)AssetDatabase.Assets[Generated+"/Resources/LitGlow.mat"];
        var window=(Material)AssetDatabase.Assets[Generated+"/Resources/Window.mat"];
        C(coach.Keywords.SetEquals(new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP"})&&glow.Keywords.SetEquals(new[]{"_EMISSION"})&&
            window.GetFloat("_Surface")==1&&window.Keywords.Contains("_SURFACE_TYPE_TRANSPARENT"),"runtime material variant seeds");
        int creates=AssetDatabase.Creates,dirty=EditorUtility.Dirtied.Count,saves=AssetDatabase.Saves;
        AndroidBuild.PrepareRendering();
        C(AssetDatabase.Creates==creates&&EditorUtility.Dirtied.Count==dirty&&AssetDatabase.Saves==saves+1,"idempotence");
        seed.enableInstancing=false;seed.shader=new Shader{name="Wrong"};seed.SetTexture("_MainTex",new Texture2D{width=8,height=8});
        BuildMustFail(AndroidBuild.ValidateAssets,"GPU-instancing");
        AndroidBuild.PrepareRendering();
        C(seed.enableInstancing&&seed.shader==veg&&seed.GetTexture("_MainTex")==atlas&&AssetDatabase.Creates==creates&&
            EditorUtility.Dirtied.Count==dirty+1&&EditorUtility.Dirtied.Last()==seed,"seed repair");
        AssetDatabase.Reads.Clear();AndroidBuild.ValidateAssets();
        string[] paths=AssetDatabase.Reads.OrderBy(x=>x).ToArray();
        foreach(string path in paths)
        {
            var item=AssetDatabase.Assets[path];AssetDatabase.Assets.Remove(path);
            try
            {
                // The same real validator checks every mandatory path.
                BuildMustFail(AndroidBuild.ValidateAssets,Path.GetFileNameWithoutExtension(path).Replace(".railmesh",""));
            }
            finally{AssetDatabase.Assets[path]=item;}
        }
        Console.WriteLine("Missing-resource matrix: "+paths.Length+" real validator load paths rejected");
        var original=AssetDatabase.Assets[Veg];AssetDatabase.Assets[Veg]=atlas;
        try{BuildMustFail(AndroidBuild.ValidateAssets,"Veg.shader");}finally{AssetDatabase.Assets[Veg]=original;}
        atlas.width=2048;try{BuildMustFail(AndroidBuild.ValidateAssets,"4096 x 2048");}finally{atlas.width=4096;}
        var far=(StockModel)AssetDatabase.Assets[Stock+"CoachFar.railmesh"];
        int door=Array.FindIndex(far.Parts,p=>p.Mesh.name.StartsWith("Door"));
        string originalMaterial=far.Parts[door].Materials[0];far.Parts[door].Materials[0]="Broken";
        try{BuildMustFail(AndroidBuild.ValidateAssets,"door leaf/window");}finally{far.Parts[door].Materials[0]=originalMaterial;}
        var old=far.Parts[0].Mesh;far.Parts[0].Mesh=new Mesh{name=old.name,vertices=Array.Empty<Vector3>(),subMeshCount=old.subMeshCount};
        try{BuildMustFail(AndroidBuild.ValidateAssets,"mesh/binding");}finally{far.Parts[0].Mesh=old;}
        var epFar=AssetDatabase.Assets[Stock+"EP20Far.railmesh"];
        AssetDatabase.Assets[Stock+"EP20Far.railmesh"]=AssetDatabase.Assets[Stock+"EP20Mid.railmesh"];
        try{BuildMustFail(AndroidBuild.ValidateAssets,"LOD did not reduce geometry");}finally{AssetDatabase.Assets[Stock+"EP20Far.railmesh"]=epFar;}
        var indices=old.Indices(0);old.ClearSlotForAudit(0);
        try{BuildMustFail(AndroidBuild.ValidateAssets,"Missing stock material slot");}finally{old.SetTriangles(indices,0,false);}
        var reference=(StockModel)AssetDatabase.Assets[Stock+"EP20.railmesh"];
        string saved=reference.Parts[1].Mesh.name;reference.Parts[1].Mesh.name=reference.Parts[0].Mesh.name;
        try{BuildMustFail(AndroidBuild.ValidateAssets,"Unexpected or duplicate");}finally{reference.Parts[1].Mesh.name=saved;}
        AssetDatabase.Assets.Remove(Atlas);
        var guard=new NorthlineBuildGuard();
        guard.OnPreprocessBuild(new BuildReport{summary=new BuildSummary{platform=BuildTarget.StandaloneWindows}});
        try{BuildMustFail(()=>guard.OnPreprocessBuild(new BuildReport{summary=new BuildSummary{platform=BuildTarget.Android}}),"Atlas.png");}
        finally{AssetDatabase.Assets[Atlas]=atlas;}
        AndroidBuild.ValidateAssets();
    }
    static string[] PacketPaths(int packet)
    {
        IEnumerable<string> models(string f)=>new[]{"","Mid","Far"}.Select(s=>OptionalStock+f+s+".railmesh");
        if(packet==0)return models(OptionalFamilies[0]).Concat(models(OptionalFamilies[1])).Concat(new[]{"Freight35Ready.bytes","Tank35Color.png","Tank35Metal.png","Gondola35Color.png","Gondola35Metal.png","Gondola35Normal.png"}.Select(x=>OptionalStock+"RollingStock/"+x)).ToArray();
        if(packet==1)return models(OptionalFamilies[2]).Concat(new[]{OptionalStock+"Double35/Exterior.png",OptionalStock+"Double35/Interior.png"}).ToArray();
        if(packet==2)return models(OptionalFamilies[3]).Concat(new[]{OptionalStock+"Vl85Private35/VL85Atlas.png"}).ToArray();
        return new[]{Scan+"TrackScanColour.png",Scan+"TrackScanRelief.png"};
    }
    static void OptionalMatrix(string root,string temp)
    {
        var packets=Enumerable.Range(0,4).Select(PacketPaths).ToArray();
        var paths=packets.SelectMany(x=>x).Concat(new[]{Marker}).ToArray();
        var saved=paths.Where(AssetDatabase.Assets.ContainsKey).ToDictionary(x=>x,x=>AssetDatabase.Assets[x]);
        string staged=Path.Combine(temp,"optional"), cwd=Directory.GetCurrentDirectory();
        Directory.CreateDirectory(staged);
        void Hide(string p){AssetDatabase.Assets.Remove(p);string f=Path.Combine(staged,p);if(File.Exists(f))File.Delete(f);}
        void Show(string p){
            if(!saved.ContainsKey(p))throw new InvalidOperationException("matrix input absent: "+p);
            AssetDatabase.Assets[p]=saved[p];string dest=Path.Combine(staged,p);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));File.Copy(Path.Combine(root,p),dest,true);
        }
        try{
            Directory.SetCurrentDirectory(staged);
            foreach(string path in paths)Hide(path);
            AndroidBuild.ValidateAssets();
            BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"complete marker missing");
            int combinations=0,partial=0,role=0;
            // Each subset independently passes with complete packets and no private marker.
            for(int mask=0;mask<16;mask++){
                bool possible=true;
                for(int i=0;i<4;i++){foreach(var path in packets[i])Hide(path);if((mask&(1<<i))!=0){if(!packets[i].All(saved.ContainsKey))possible=false;else foreach(var path in packets[i])Show(path);}}
                if(!possible)continue;
                AndroidBuild.ValidateAssets();combinations++;
            }
            foreach(string path in paths)Hide(path);
            // Real partial-on-disk scenario: an atlas/LOD can remain without the first model or marker.
            for(int i=0;i<4;i++){
                if(!packets[i].All(saved.ContainsKey))continue;
                foreach(string path in packets[i])Show(path);
                foreach(string path in packets[i]){
                    Hide(path);BuildMustFail(AndroidBuild.ValidateAssets,Path.GetFileNameWithoutExtension(path));Show(path);partial++;
                }
                foreach(string path in packets[i])Hide(path);
            }
            if(saved.Count==paths.Length){
                foreach(string path in paths)Show(path);
                AndroidBuild.ValidatePrivateFleet35();
                foreach(string path in paths){
                    Hide(path);
                    BuildMustFail(AndroidBuild.ValidatePrivateFleet35,path==Marker?"complete marker missing":Path.GetFileNameWithoutExtension(path));
                    Show(path);partial++;
                }
                foreach(var family in OptionalFamilies){
                    var near=(StockModel)saved[OptionalStock+family+".railmesh"];
                    var mid=(StockModel)saved[OptionalStock+family+"Mid.railmesh"];
                    var far=(StockModel)saved[OptionalStock+family+"Far.railmesh"];
                    var models=new[]{near,mid,far};
                    foreach(var model in models){
                        var old=model.Parts;model.Parts=old.Skip(1).ToArray();
                        try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet LOD layout");role++;}finally{model.Parts=old;}
                        string name=model.Parts[0].Mesh.name;model.Parts[0].Mesh.name="BrokenPivot";
                        try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet role");role++;}finally{model.Parts[0].Mesh.name=name;}
                        string[] ms=model.Parts[0].Materials;string orig=ms[0];ms[0]="BrokenSlot";
                        try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet material");role++;}finally{ms[0]=orig;}
                        var mesh=model.Parts[0].Mesh;var indices=mesh.Indices(0);mesh.ClearSlotForAudit(0);
                        try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet material");role++;}finally{mesh.SetTriangles(indices,0,false);}
                    }
                    string ff=OptionalStock+family+"Far.railmesh";AssetDatabase.Assets[ff]=mid;
                    try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet LOD budget");role++;}finally{AssetDatabase.Assets[ff]=far;}
                    var names=models.Select(m=>m.Parts[0].Mesh.name).ToArray();
                    var slots=models.Select(m=>m.Parts[0].Materials[0]).ToArray();
                    foreach(var m in models)m.Parts[0].Mesh.name="SameWrongPivot";
                    try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet role");role++;}finally{for(int j=0;j<3;j++)models[j].Parts[0].Mesh.name=names[j];}
                    foreach(var m in models)m.Parts[0].Materials[0]="SameWrongSlot";
                    try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Fleet material");role++;}finally{for(int j=0;j<3;j++)models[j].Parts[0].Materials[0]=slots[j];}
                }
                foreach(var path in paths.Where(p=>p.EndsWith(".png"))){
                    var t=(Texture2D)saved[path];int w=t.width;t.width=w/2;
                    try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Invalid fleet atlas dimensions");role++;}finally{t.width=w;}
                }
                foreach(var path in new[]{Marker,OptionalStock+"RollingStock/Freight35Ready.bytes"}){
                    var t=(TextAsset)saved[path];byte[] b=t.bytes;t.bytes=new byte[]{0};
                    try{BuildMustFail(AndroidBuild.ValidatePrivateFleet35,"Invalid "+Path.GetFileNameWithoutExtension(path)+" marker");role++;}finally{t.bytes=b;}
                }
                AndroidBuild.ValidatePrivateFleet35();
            }
            Console.WriteLine("Optional packet matrix: "+combinations+" subsets, "+partial+" missing actual files, "+role+" role/slot/index/LOD/atlas/marker corruptions rejected");
        } finally{
            Directory.SetCurrentDirectory(cwd);
            foreach(var path in paths){AssetDatabase.Assets.Remove(path);if(saved.TryGetValue(path,out var value))AssetDatabase.Assets[path]=value;}
            Directory.Delete(staged,true);
        }
    }
    public static void Main(string[] args)
    {
        if(args.Length!=2)throw new ArgumentException("candidate root and temp path");
        string root=Path.GetFullPath(args[0]),temp=Path.GetFullPath(args[1]);
        Directory.SetCurrentDirectory(root);Register(root);CorruptFixtures(temp);Validate();OptionalMatrix(root,temp);
        Console.WriteLine("PASS "+n+" independent adapter assertions executing production StockImporter.OnImportAsset, AndroidBuild.PrepareRendering and ValidateAssets; no native Editor/import/shader compilation.");
    }
}
