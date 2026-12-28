using System;
using UnityEngine;
namespace RailSim
{
    internal sealed partial class FleetHost35
    {
        int[] coachSlots41,cargoSlots41;
        internal bool CanBuild(Consist41 plan)=>
            plan.Outside==0&&(!plan.VL||Vl85Rig35.Available&&Vl85Cab38.Available)&&
            (!plan.Cargo||FreightRig35.Available)&&(plan.Coaches==0||PassengerOK);
        internal void DriveBuilt(Consist41 plan){
            if(Page==FleetPage35.Depot&&CanBuild(plan))Begin(FleetDrive35.FromConsist(plan));
        }
        void Build41()
        {
            var plan=Run.Formation;
            var pitches=new float[plan.Count];
            coaches=new DoubleDeckRig35[plan.Coaches];cargo=new FreightRig35[plan.Count-plan.Coaches];
            coachSlots41=new int[coaches.Length];cargoSlots41=new int[cargo.Length];
            for(int i=0,d=0,f=0;i<plan.Count;i++){
                if(plan.Car(i)=='D'){
                    coachSlots41[d]=i;
                    coaches[d]=new DoubleDeckRig35(scene);
                    pitches[i]=coaches[d++].Length;
                }else{
                    cargoSlots41[f]=i;
                    cargo[f]=new FreightRig35(scene,plan.Car(i)=='T'?"Tank":"Gondola");
                    pitches[i]=cargo[f++].Length;
                }
            }
            spacing=FleetSpacing35.Built(plan,pitches);ConsistLength=spacing.Length;
            if(coaches.Length>0)boarding=new FleetBoarding35(scene,rail,coaches,Owner.FleetSkins35(),spacing,coachSlots41);
        }
        void Present41(float s,Vector3 pos,bool ultra,float door)
        {
            for(int i=0;i<coaches.Length;i++)
                coaches[i].Present(mainPath,spacing.Centre(s,coachSlots41[i]),s,pos,ultra,door);
            for(int i=0;i<cargo.Length;i++){
                int k=cargoSlots41[i];
                cargo[i].Present(mainPath,spacing.Centre(s,k),s,pos,ultra,Run.Formation.Car(k)=='C');
            }
        }
        bool Saloon41=>Run!=null&&Run.PassengerService;
        internal string BuiltDetail=>Saloon41?"Тамбур":Run.Formation.Count==0?"Локомотив":"Вагон";
    }
}
