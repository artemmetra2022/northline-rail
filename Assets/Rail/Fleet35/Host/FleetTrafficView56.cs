using System;
using System.IO;
using UnityEngine;

namespace RailSim
{
    internal sealed partial class FleetHost35
    {
        sealed class TrafficVisual56 : IDisposable
        {
            internal int Service = -1;
            readonly RailRoute rail;
            readonly Transform root;
            readonly OpposingStock passenger;
            readonly Vl85Rig35 locomotive;
            readonly FreightRig35[] wagons;
            readonly Func<float,TrackPose> path, freightPath, forestPath;
            int forestSign;
            TrafficDispatch56 dispatch;
            bool returning;
            internal TrafficVisual56(Transform parent, RailRoute rail, RollingStock finishes, bool freight)
            {
                this.rail = rail;
                root = new GameObject(freight ? "ИИ · грузовой" : "ИИ · пассажирский").transform;
                root.SetParent(parent,false);
                path = Sample;
                freightPath = SampleFreight;
                forestPath = Sample76;
                try
                {
                    if (freight)
                    {
                        locomotive = new Vl85Rig35(root);
                        wagons = new FreightRig35[6];
                        for (int i = 0; i < wagons.Length; i++)
                            wagons[i] = new FreightRig35(root,FleetProfile36.Model("ABNPUF"[i]));
                    }
                    else
                    {
                        passenger = new OpposingStock(root,rail,finishes);
                        passenger.Prepare();
                    }
                    Hide();
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }
            TrackPose Sample(float distance)
            {
                float at = dispatch.ChainAt(Service,distance * 1000);
                return RoutePose(at);
            }
            TrackPose RoutePose(float at)
            {
                bool side=CorridorTraffic56.InLoop(Service);
                var pose=side?PassingAlignment.At(rail,at):rail.At(at);
                if(!CorridorTraffic56.West(Service,returning))return pose;
                return new TrackPose(pose.Position,pose.Rotation*Quaternion.Euler(0,180,0));
            }
            TrackPose SampleFreight(float arc)
            {
                float at=CorridorTraffic56.West(Service,returning)?-arc:arc;
                return RoutePose(CorridorTraffic56.InLoop(Service)?MeetPlan.Chain(at):at);
            }
            internal void Present(TrafficDispatch56 traffic, float nose, Vector3 eye, bool ultra, bool back)
            {
                dispatch = traffic;returning=back;
                if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
                if (passenger != null) passenger.Present(path,nose - 11f,eye,ultra,0);
                else
                {
                    bool west = CorridorTraffic56.West(Service,returning);
                    float head = dispatch.ChainAt(Service,nose * 1000);
                    float arc = CorridorTraffic56.InLoop(Service)?MeetPlan.Arc(head):head;
                    if(west)arc=-arc;
                    locomotive.Headlights(true,false);
                    locomotive.SetWireRoute(rail,west);
                    locomotive.EastSiding=CorridorTraffic56.InLoop(Service);
                    locomotive.Present(freightPath,arc - locomotive.Length * .5f,nose,eye,ultra,1,0);
                    float behind = locomotive.Length;
                    for(int i=0;i<wagons.Length;i++)
                    {
                        var wagon=wagons[i];
                        wagon.Present(freightPath,arc - behind - wagon.Length * .5f,nose,eye,ultra,i==4);
                        behind += wagon.Length;
                    }
                }
            }
            internal static TrackPose OakPose76(RailRoute route,float s,int sign){
                var a=route.At(s);
                float yaw=Mathf.Atan(.5f*(Dispatch76.Lateral(s+1)-Dispatch76.Lateral(s-1)))*Mathf.Rad2Deg;
                return new TrackPose(a.Position+a.Rotation*(Vector3.right*Dispatch76.Lateral(s)),
                    a.Rotation*Quaternion.Euler(0,yaw+(sign<0?180:0),0));
            }
            TrackPose Sample76(float arc)=>OakPose76(rail,arc*forestSign,forestSign);
            internal void Forest76(Dispatch76 freight,float nose,Vector3 eye,bool ultra){
                Service=-2;
                if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
                forestSign=freight.Direction;
                float arc=forestSign*nose;
                locomotive.Headlights(true,false);
                locomotive.SetWireRoute(rail,forestSign<0);
                locomotive.EastSiding=false;
                locomotive.SetWireLimits(-350,10250);
                locomotive.Present(forestPath,arc-locomotive.Length*.5f,arc,eye,ultra,1,0);
                float behind=locomotive.Length;
                for(int i=0;i<wagons.Length;i++){
                    var wagon=wagons[i];
                    wagon.Present(forestPath,arc-behind-wagon.Length*.5f,arc,eye,ultra,i==4);
                    behind+=wagon.Length;
                }
            }
            internal void Hide()
            {
                Service = -1;
                passenger?.Hide();
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
            }
            public void Dispose()
            {
                passenger?.Dispose();
                locomotive?.Dispose();
                if (wagons != null) foreach(var wagon in wagons) wagon?.Dispose();
                if (root) { root.gameObject.SetActive(false); UnityEngine.Object.Destroy(root.gameObject); }
            }
        }

        readonly int[] previousTraffic56 = new int[CorridorTraffic56.Count];
        readonly bool[] trafficFault56 = new bool[2];
        readonly TrafficVisual56[] trafficVisuals56 = new TrafficVisual56[CorridorTraffic56.Count];
        readonly bool[] trafficWanted56 = new bool[CorridorTraffic56.Count];

        bool TrafficCamera56(out TrackPose pose)
        {
            pose=default;
            var traffic=Run?.CorridorTraffic;
            if(traffic==null)return false;
            var oak=Run.Dispatch;
            if(oak!=null&&oak.Visible&&!trafficFault56[0]&&Mathf.Abs(oak.Head-Run.Position)<425){
                pose=TrafficVisual56.OakPose76(rail,oak.Head,oak.Direction);
                return true;
            }
            float nearest=425;
            bool found=false;
            for(int i=0;i<traffic.Count;i++)
            {
                var state=traffic.Train(i);
                if(state.Phase==TrafficDispatch56.Phase.Waiting||state.Phase==TrafficDispatch56.Phase.Exited||
                    trafficFault56[CorridorTraffic56.Freight(i)?0:1])continue;
                float at=traffic.Chain(i,11000);
                float gap=Mathf.Abs(at-Run.Position);
                if(gap>=nearest)continue;
                nearest=gap;found=true;
                pose=CorridorTraffic56.InLoop(i)?PassingAlignment.At(rail,at):rail.At(at);
            }
            return found;
        }

        void SnapshotTraffic56()
        {
            var traffic = Run.CorridorTraffic;
            if (traffic == null) return;
            for (int i = 0; i < traffic.Count; i++) previousTraffic56[i] = traffic.Train(i).Nose;
        }
        // Populate both slots per kind once, before the first driving frame.
        void PrepareTraffic56()
        {
            if (Run.CorridorTraffic == null) return;
            for (int slot = 0; slot < trafficVisuals56.Length; slot++)
            {
                int kind = slot / 2;
                if (trafficFault56[kind] || trafficVisuals56[slot] != null) continue;
                try { trafficVisuals56[slot] = new TrafficVisual56(scene,rail,old,kind == 0); }
                catch (Exception error) when (error is IOException || error is InvalidDataException ||
                    error is ArgumentException || error is InvalidOperationException)
                {
                    trafficFault56[kind] = true;
                    Debug.LogWarning("Подготовка ИИ-поезда: " + error.Message);
                }
            }
        }
        readonly Plane[] visualPlanes67=new Plane[6];
        void CameraVisuals67(Vector3 pos,bool ultra,float interpolation,float metres){
            bool single=eye && eye.isActiveAndEnabled && Camera.allCamerasCount==1 &&
                !eye.stereoEnabled && !eye.orthographic;
            if(single)GeometryUtility.CalculateFrustumPlanes(eye,visualPlanes67);
            if(!Run.Ed && coaches!=null && (Run.Built || !IsFreight))
                foreach(var coach in coaches)coach?.Roll67(metres,single?visualPlanes67:null);
            PresentTraffic56(pos,ultra,interpolation,single);
        }
        void PresentTraffic56(Vector3 eye, bool ultra, float interpolation,bool singleCamera)
        {
            var traffic = Run.CorridorTraffic;
            if (traffic == null) return;
            // Outside the 5740 m corridor, reuse an already prepared freight.
            var forest=Run.Dispatch;
            var first=trafficVisuals56[0];
            if(forest!=null&&Run.Position>7250&&first!=null&&!trafficFault56[0]){
                foreach(var candidate in trafficVisuals56)
                    if(candidate!=null&&candidate.Service>=0)candidate.Hide();
                if(forest.Visible&&Mathf.Abs(forest.Head-Run.Position)<(ultra?1040:755))
                    first.Forest76(forest,Mathf.Lerp(forest.Previous,forest.Head,interpolation),eye,ultra);
                else if(first.Service==-2)first.Hide();
                return;
            }
            if(first!=null&&first.Service==-2)first.Hide();

            for (int i = 0; i < traffic.Count; i++)
            {
                var state = traffic.Train(i);
                if(state.Phase==TrafficDispatch56.Phase.Waiting||state.Phase==TrafficDispatch56.Phase.Exited){
                    trafficWanted56[i]=false;continue;
                }
                float head = traffic.Chain(i), tail = traffic.Chain(i,traffic.Length(i));
                // Cull with the entire consist bound. Retain renderers in a small
                // pool and leave per-car mesh/LOD policy with the original model.
                float reach = (ultra ? 900f : 560f) + Mathf.Abs(head-tail) * .5f;
                var middle=rail.At((head+tail)*.5f).Position;
                var offset=middle-eye;
                // Physical arc length bounds curved consists. Keep a margin for siding
                // offset, interpolation, headlights (156 m) and offscreen shadows.
                float radius=Mathf.Max(Mathf.Abs(head-tail),traffic.Length(i)*.001f)*.5f+245f;
                trafficWanted56[i]=world.VisibleTraffic61(head,tail)&&offset.sqrMagnitude<reach*reach &&
                    (!singleCamera||GeometryUtility.TestPlanesAABB(visualPlanes67,
                        new Bounds(middle,Vector3.one*(2*radius))));
            }
            foreach (var visual in trafficVisuals56)
                if (visual != null && visual.Service >= 0 && !trafficWanted56[visual.Service]) visual.Hide();
            for (int i = 0; i < traffic.Count; i++)
            {
                if (!trafficWanted56[i]) continue;
                bool freight = CorridorTraffic56.Freight(i);
                int kind = freight ? 0 : 1;
                if (trafficFault56[kind]) continue;
                int slot = -1, free = -1;
                for (int j = kind*2; j < kind*2+2; j++)
                {
                    var candidate = trafficVisuals56[j];
                    if (candidate != null && candidate.Service == i) slot = j;
                    if (free < 0 && (candidate == null || candidate.Service < 0)) free = j;
                }
                if (slot < 0) slot = free;
                if (slot < 0) continue;
                try
                {
                    var visual = trafficVisuals56[slot] ?? (trafficVisuals56[slot] = new TrafficVisual56(scene,rail,old,freight));
                    visual.Service = i;
                    visual.Present(traffic,Mathf.Lerp(previousTraffic56[i],traffic.Train(i).Nose,interpolation)*.001f,eye,ultra,Run.Return39);
                }
                catch (Exception error) when (error is InvalidDataException || error is ArgumentException || error is InvalidOperationException)
                {
                    trafficFault56[kind] = true;
                    for (int j = kind*2; j < kind*2+2; j++) trafficVisuals56[j]?.Hide();
                    Debug.LogWarning("Модель ИИ-поезда: "+error.Message);
                }
            }
        }
        void ClearTraffic56()
        {
            for (int i = 0; i < trafficVisuals56.Length; i++)
            {
                trafficVisuals56[i]?.Dispose();
                trafficVisuals56[i] = null;
            }
            Array.Clear(trafficFault56,0,trafficFault56.Length);
        }
    }
}
