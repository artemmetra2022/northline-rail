using System;
using UnityEngine;
namespace RailSim
{
    internal sealed partial class FleetHost35
    {
        int[] coachSlots41,cargoSlots41;
        // Keep the original slot numbers so that locomotives can sit anywhere in the formation.
        Vl85Rig35[] hauledVL;
        RollingStock[] hauledEP;
        Transform HauledBody41 {
            get {
                for(int i=0;i<Run.Formation.Count;i++){
                    if(hauledVL[i]!=null)return hauledVL[i].Body;
                    if(hauledEP[i])return hauledEP[i].CoachBody(0);
                }
                return null;
            }
        }
        void ClearBuilt41(){
            if(hauledVL!=null)foreach(var engine in hauledVL)engine?.Dispose();
            // EP20 components and their collectors are destroyed with the train scene.
            hauledVL=null;hauledEP=null;coachSlots41=cargoSlots41=null;
        }
        internal bool CanBuild(Consist41 plan)=>CanBuild79(plan);
        internal static bool CanBuild79(Consist41 plan)=>
            plan.Ed?EdRig301.Available:plan.Fits&&(!plan.Chs||Vl10Rig58.ChsReady)&&(!plan.Ermak||Vl10Rig58.ErmakReady)&&(!plan.VL10||Vl10Rig58.Available)&&(!plan.Tem||TemRig42.Available)&&(!plan.HasVL||Vl85Rig35.Available)&&(!plan.VL||Vl85Cab38.Available)&&
            (!plan.Cargo||FreightRig35.Available)&&(plan.Coaches==0||DoubleDeckRig35.Available);
        internal void DriveBuilt(Consist41 plan){
            if(Page==FleetPage35.Depot&&CanBuild(plan))Begin(FleetDrive35.FromConsist(plan));
        }
        void Build41()
        {
            var plan=Run.Formation;
            if(Run.Sort78!=null){Build78();return;}
            if(Run.Yard77!=null){Build77();return;}
            if(plan.Ed){
                spacing=new FleetSpacing35(plan){Line76=Run.Line76};ConsistLength=plan.Length;
                unit301=new EdRig301(scene,Run);
                boarding=new FleetBoarding35(scene,rail,null,Owner.FleetSkins35(),spacing,null,unit301,plan);
                return;
            }
            hauledVL=new Vl85Rig35[plan.Count];hauledEP=new RollingStock[plan.Count];
            coaches=new DoubleDeckRig35[plan.Coaches];cargo=new FreightRig35[plan.Wagons-plan.Coaches];
            coachSlots41=new int[coaches.Length];cargoSlots41=new int[cargo.Length];
            for(int i=0,d=0,f=0;i<plan.Count;i++){
                if(plan.Car(i)=='V'){
                    hauledVL[i]=new Vl85Rig35(scene);
                    hauledVL[i].SetWireRoute(rail,false);
                }else if(plan.Car(i)=='E'){
                    hauledEP[i]=old.HauledEngine(scene);
                }else if(plan.Car(i)=='D'){
                    coachSlots41[d]=i;
                    coaches[d++]=new DoubleDeckRig35(scene);
                }else{
                    cargoSlots41[f]=i;
                    cargo[f++]=new FreightRig35(scene,FleetProfile36.Model(plan.Car(i)));
                }
            }
            spacing=new FleetSpacing35(plan){Line76=Run.Line76};ConsistLength=spacing.Length;
            if(coaches.Length>0)boarding=new FleetBoarding35(scene,rail,coaches,Owner.FleetSkins35(),spacing,coachSlots41);
        }
        void Present41(float s,Vector3 pos,bool ultra,float door)
        {
            for(int i=0;i<hauledVL.Length;i++){
                if(hauledVL[i]!=null)hauledVL[i].Present(mainPath,spacing.Centre(s,i),s,pos,ultra,0,0);
                else if(hauledEP[i]){
                    hauledEP[i].Place(spacing.Centre(s,i),0,JourneyId.Meet707);
                    hauledEP[i].UpdateDetail(pos,ultra,Owner.RenderPressure);
                }
            }
            for(int i=0;i<coaches.Length;i++)
                coaches[i].Present(mainPath,spacing.Centre(s,coachSlots41[i]),s,pos,ultra,door,true);
            for(int i=0;i<cargo.Length;i++){
                int k=cargoSlots41[i];
                cargo[i].Present(mainPath,spacing.Centre(s,k),s,pos,ultra,Run.Formation.Car(k)=='C'||Run.Formation.Car(k)=='U');
            }
        }
        bool Saloon41=>Run!=null&&Run.PassengerService;
        internal string BuiltDetail=>Run.Ed?"Двери":Saloon41?"Тамбур":Run.Formation.Hauled>0?"Перегонка":Run.Formation.Count==0?"Локомотив":"Вагон";
    }
}
