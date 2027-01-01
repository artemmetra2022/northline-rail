using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RailSim
{
    internal sealed class WeatherEffects
    {
        readonly Daylight daylight;
        readonly GameObject shaft;
        readonly Material shaftMaterial;
        readonly Mesh shaftMesh;
        readonly SideSnow39 sideWindows;
        float sillCover69;
        readonly RailRoute rail;readonly Transform cab;readonly SceneLamps lamps=new SceneLamps();
        readonly Mesh glassMesh;readonly Mesh[] rainMeshes;static readonly int[] MeshSizes={48,64,88,136,192};readonly Texture2D wipe;readonly Color32[] pixels=new Color32[WindGlass.Cells];
        readonly Material glassMat,rainMat;readonly GameObject panes,field;readonly MeshFilter fieldFilter;
        readonly DriverCab driver39;float clock39;bool haveClock39,lastSnow39;
        PlatformStop rainStation;
        bool stationReady,stationBranch,stationYard;
        int shaftSteps=-1;
        bool quality,weatherReady;float density,lastRainTime,submittedDensity=float.NaN;int meshSize=88,revision=-1;float lastUpload=-999;
        internal WeatherEffects(Transform owner,Transform cab,RailRoute route,Daylight light)
        {
            daylight=light;
            shaft=Node("Прожектор в тумане",owner,out var filter,out var renderer);
            shaftMesh=BeamMesh();
            filter.sharedMesh=shaftMesh;
            shaftMaterial=new Material(Resources.Load<Shader>("FogBeam"));
            renderer.sharedMaterial=shaftMaterial;
            shaft.SetActive(false);
            rail=route;this.cab=cab;driver39=cab.GetComponent<DriverCab>();
            panes=Node("Windshield water · two panes",cab,out var pm,out var pr);glassMat=new Material(Resources.Load<Shader>("WindRain"));
            sideWindows=new SideSnow39(cab,glassMat,-.75f,1.49f,-.234f,.342f,-.226f,.98f,.122f,.06f);
            glassMesh=GlassMesh();pm.sharedMesh=glassMesh;pr.sharedMaterial=glassMat;
            wipe=new Texture2D(GlassKinematics.Cols,GlassKinematics.Rows,TextureFormat.RGBA32,false,true){name="Wiper history",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            glassMat.SetTexture("_Map",wipe);panes.SetActive(false);
            field=Node("Local rainfall volume",owner,out fieldFilter,out var rr);rainMat=new Material(Resources.Load<Shader>("FieldRain"));rr.sharedMaterial=rainMat;
            rainMeshes=new Mesh[MeshSizes.Length];for(int i=0;i<rainMeshes.Length;i++)rainMeshes[i]=RainMesh(MeshSizes[i]);
            fieldFilter.sharedMesh=rainMeshes[2];field.SetActive(false);
        }
        static Mesh BeamMesh()
        {
            // Closed frustum. The back faces bound the integration in the shader.
            const int segments=24;
            var vertices=new Vector3[2*segments+2];
            var triangles=new int[segments*12];
            vertices[2*segments+1]=Vector3.forward*156f;
            for(int i=0;i<segments;i++)
            {
                float angle=i*2*Mathf.PI/segments;
                var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                int a=i*2,b=((i+1)%segments)*2;
                vertices[a]=radial*.21f;
                vertices[a+1]=radial*29f+Vector3.forward*156f;
                int t=i*12;
                triangles[t]=a; triangles[t+1]=b; triangles[t+2]=a+1;
                triangles[t+3]=b; triangles[t+4]=b+1; triangles[t+5]=a+1;
                triangles[t+6]=2*segments; triangles[t+7]=b; triangles[t+8]=a;
                triangles[t+9]=2*segments+1; triangles[t+10]=a+1; triangles[t+11]=b+1;
            }
            var mesh=new Mesh{name="Объём луча",vertices=vertices,triangles=triangles};
            mesh.UploadMeshData(true);
            return mesh;
        }

        static GameObject Node(string name,Transform parent,out MeshFilter f,out MeshRenderer r)
        {
            var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(parent,false);
            f=o.GetComponent<MeshFilter>();r=o.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return o;
        }
        internal static Mesh GlassMesh()
        {
            var p=new Vector3[8];var uv=new Vector2[8];var ids=new Vector2[8];var rot=Quaternion.Euler(-GlassKinematics.Tilt,0,0);
            for(int i=0;i<2;i++)
            {
                var origin=new Vector3(-.75f+(i==0?-.666f:.666f),-.228f,1.236f);
                for(int j=0;j<4;j++)
                {
                    int k=4*i+j;float x=j>=2?1:0,y=j==1||j==2?1:0;
                    uv[k]=new Vector2(x,y);ids[k]=new Vector2(i,0);
                    p[k]=origin+rot*new Vector3((2*x-1)*GlassKinematics.HalfWidth,y*GlassKinematics.Height,.012f);
                }
            }
            var m=new Mesh{name="Raked rain glass"};m.vertices=p;m.uv=uv;m.uv2=ids;m.triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7};m.RecalculateBounds();m.UploadMeshData(true);return m;
        }
        internal static Mesh RainMesh(int count)
        {
            var p=new Vector3[count*4];var u=new Vector2[count*4];var id=new Vector2[count*4];var ix=new int[count*6];
            for(int i=0;i<count;i++)
            {
                for(int j=0;j<4;j++){int k=i*4+j;u[k]=new Vector2(j>=2?1:0,j==1||j==2?1:0);id[k]=new Vector2(i,0);}
                int b=i*4,o=i*6;ix[o]=b;ix[o+1]=b+1;ix[o+2]=b+2;ix[o+3]=b;ix[o+4]=b+2;ix[o+5]=b+3;
            }
            var m=new Mesh{name="Rain "+count};m.vertices=p;m.uv=u;m.uv2=id;m.triangles=ix;
            m.bounds=new Bounds(Vector3.zero,new Vector3(50,36,50));m.UploadMeshData(true);return m;
        }
        internal void Present(Atmosphere a,Trip trip,float metres,Vector3 eye,bool ultra,bool interior,float unscaled,int pressure=0,Transform ep20Body=null)
        {
            var beam=ep20Body?HeadlightFrame39.FromBody(ep20Body,trip.Return39,false):HeadlightFrame39.Ep20Chord(rail,metres,trip.Return39);
            Present39(a,metres,eye,ultra,interior,unscaled,pressure,PassengerFlow.Nearest(trip,metres),beam);
        }
        internal void Present39(Atmosphere a,float metres,Vector3 eye,bool ultra,bool interior,float unscaled,int pressure,PlatformStop stop,HeadlightFrame39 beam)
            =>PresentOn(a,metres,eye,ultra,interior,unscaled,pressure,stop,beam,rail);
        internal void PresentOn(Atmosphere a,float metres,Vector3 eye,bool ultra,bool interior,float unscaled,int pressure,PlatformStop stop,HeadlightFrame39 beam,RailRoute rail,int shift=0)
        {
            bool covered=rail.Branch45&&Tunnel49.Inside(metres);
            var f=a.Frame;float station=f.LampPower(a.Choice.Stations);
            Shader.SetGlobalVector("_NLWet",new Vector4(f.Wet,station,a.Choice.HeadOff?0:covered?1.3f:.18f+1.23f*f.Darkness+.27f*f.Rain+.40f*daylight.Mist,a.RainTime));
            if (lamps.AlignDeck(rail,shift)) stationReady=false;
            lamps.Apply(rail,stop,eye,f,beam);
            bool shine=daylight.Mist>0 && !a.Choice.HeadOff;
            if(shine!=shaft.activeSelf)shaft.SetActive(shine);
            if(shine)
            {
                shaft.transform.SetPositionAndRotation(beam.Origin,Quaternion.LookRotation(beam.Direction));
                int steps=ultra&&pressure<2?16:8;
                if(steps!=shaftSteps){shaftMaterial.SetFloat("_Steps",steps);shaftSteps=steps;}
            }
            if(a.Choice.Sky==WeatherKind.Snow)lastSnow39=true;else if(a.Choice.Sky==WeatherKind.Rain)lastSnow39=false;bool snow=lastSnow39;
            Shader.SetGlobalFloat("_NLSnow39",snow?1:0);glassMat.SetFloat("_GlassSnow39",snow?1:0);
            float wetDt=haveClock39?(a.RainTime>=clock39?a.RainTime-clock39:a.RainTime+4096-clock39):0;
            clock39=a.RainTime;haveClock39=true;
            if(driver39&&driver39.NewCab39)driver39.Weather39(Mathf.Min(.25f,wetDt),covered?0:f.Rain,snow,ultra&&pressure<2);
            bool show=interior && cab.gameObject.activeInHierarchy && a.Glass.Visible && (!driver39||!driver39.NewCab39);
            bool falling=!covered&&a.Choice.Sky==WeatherKind.Snow && f.Rain>.018f;
            // Use the simulation clock so snow does not grow while paused.
            sillCover69=falling?Mathf.MoveTowards(sillCover69,f.Rain,Mathf.Clamp(wetDt,0,.25f)*.105f):0;
            Shader.SetGlobalFloat("_SideSnow39",sillCover69);
            sideWindows.Show(falling && interior && (!driver39||!driver39.NewCab39));
            if(panes.activeSelf!=show)panes.SetActive(show);
            if(show && revision!=a.Glass.Revision && (unscaled-lastUpload>=.048f || revision<0))
            {
                for(int y=0;y<GlassKinematics.Rows;y++)for(int x=0;x<GlassKinematics.Cols;x++)
                {byte b=a.Glass.Cell(x,y);pixels[y*GlassKinematics.Cols+x]=new Color32(b,b,b,255);}
                wipe.SetPixels32(pixels);wipe.Apply(false,false);revision=a.Glass.Revision;lastUpload=unscaled;
            }
            // Reuse the precipitation pool for autumn leaves, also during dry weather.
            bool particles=f.Rain>.018f || daylight.AutumnWeight>.015f;
            if(field.activeSelf!=particles)field.SetActive(particles);
            int target=VisualPlan.RainStreaks(ultra,pressure);float dt=Mathf.Clamp(unscaled-lastRainTime,0,.10f);lastRainTime=unscaled;
            if(!particles || !weatherReady || ultra!=quality){density=target;quality=ultra;weatherReady=true;}
            else density=VisualPlan.Approach(density,target,96*dt);
            int size=VisualPlan.RainMeshSize(density);
            if(size!=meshSize)
            {
                for(int i=0;i<MeshSizes.Length;i++)if(MeshSizes[i]==size){fieldFilter.sharedMesh=rainMeshes[i];break;}
                meshSize=size;
            }
            // Global rather than per renderer, like other one-world rain uniforms.
            // At full density every submitted ID retains its legacy alpha.
            if(density!=submittedDensity)
            {Shader.SetGlobalVector("_NLRainBudget",new Vector4(VisualPlan.RainCutoff(density),0,0,0));submittedDensity=density;}
            if(!particles)return;
            field.transform.position=eye;
            var car=rail.At(metres);var forward=car.Rotation*Vector3.forward;var right=car.Rotation*Vector3.right;var up=car.Rotation*Vector3.up;
            Shader.SetGlobalVector("_NLRainEye",new Vector4(eye.x,eye.y,eye.z,a.RainTime));
            rainMat.SetVector("_Car",car.Position);rainMat.SetVector("_Forward",forward);rainMat.SetVector("_Right",right);rainMat.SetVector("_Up",up);
            if(stationReady&&rainStation==stop&&stationBranch==rail.Branch45&&stationYard==rail.Yard45)return;
            stationReady=true;rainStation=stop;stationBranch=rail.Branch45;stationYard=rail.Yard45;
            var st=rail.At(CapePlan.MarkOf(stop)+shift);
            rainMat.SetVector("_Station",new Vector4(st.Position.x,st.Position.y,st.Position.z,(int)stop));
            rainMat.SetVector("_StationRight",st.Rotation*Vector3.right);rainMat.SetVector("_StationDir",st.Rotation*Vector3.forward);rainMat.SetVector("_StationUp",st.Rotation*Vector3.up);
        }
        internal void Dispose()
        {
            Object.Destroy(shaft);
            Object.Destroy(shaftMesh);
            Object.Destroy(shaftMaterial);
            sideWindows.Dispose();
            Shader.SetGlobalFloat("_SideSnow39",0);
            Object.Destroy(glassMesh);foreach(var mesh in rainMeshes)Object.Destroy(mesh);Object.Destroy(wipe);Object.Destroy(glassMat);Object.Destroy(rainMat);
            Object.Destroy(field);Object.Destroy(panes);Shader.SetGlobalVector("_NLWet",Vector4.zero);Shader.SetGlobalVector("_NLAtmo",Vector4.zero);Shader.SetGlobalFloat("_NLSnow39",0);Shader.SetGlobalVector("_NLRainBudget",Vector4.zero);
        }
    }
}
