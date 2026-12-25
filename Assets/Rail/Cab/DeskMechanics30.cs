using UnityEngine;

namespace RailSim
{
    // Geometry and kinematics are in cockpit-local metres. Only the two game
    // controls are modelled; these are not a full implementation of EP20 KMB2.
    internal static class DeskMechanics30
    {
        internal static readonly Vector3 PowerPivot = new Vector3(-.43f,-.535f,.565f);
        internal static readonly Vector3 BrakePivot = new Vector3(.43f,-.535f,.565f);
        internal static readonly Vector3 PowerGripLocal = new Vector3(.014f,.158f,-.017f);
        internal static readonly Vector3 BrakeGripLocal = new Vector3(-.010f,.136f,-.036f);
        internal static readonly Vector3 HingeAxis = Vector3.right;
        internal static Quaternion PowerRotation(float fraction) =>
            Quaternion.AngleAxis(Mathf.Lerp(-12f,34f,Mathf.Clamp01(fraction)), HingeAxis);
        internal static Quaternion BrakeRotation(float fraction) =>
            Quaternion.AngleAxis(Mathf.Lerp(26f,-22f,Mathf.Clamp01(fraction)), HingeAxis);
    }

    public sealed partial class DriverCab
    {
        void BuildDeskBody30(CabGeometry shell)
        {
            // The operator sits in the open knee bay. The plinths carry the
            // horizontal desk and its separately sloping instrument surround.
            // Source proportions: manufacturer's EP20 cabin photographs
            // https://tmholding.ru/products/passazhirskie/multisistemnye-ep20/
            // Entirely original mesh; no photographs are included.
            var horizontal = Quaternion.Euler(90f,0f,0f);
            var slope = Quaternion.Euler(84f,0f,0f);
            shell.Plate(liner,new Vector3(Centre,-1.053f,1.093f),new Vector3(2.94f,.99f,.29f),.035f,.014f);
            // Driver's forward bulkhead and dark knee recess.
            shell.Plate(graphite,new Vector3(.004f,-1.063f,.922f),new Vector3(.96f,.80f,.092f),.025f,.008f);
            shell.Plate(liner,new Vector3(-.92f,-1.085f,.78f),new Vector3(.53f,.90f,.69f),.075f,.024f);
            shell.Plate(console,new Vector3(-.923f,-1.066f,.428f),new Vector3(.425f,.78f,.035f),.036f,.009f);
            shell.Plate(liner,new Vector3(.659f,-1.085f,.80f),new Vector3(.223f,.90f,.69f),.046f,.013f);
            shell.Plate(console,new Vector3(.658f,-1.082f,.445f),new Vector3(.170f,.73f,.028f),.018f,.006f);
            shell.Plate(liner,new Vector3(-2.127f,-1.10f,.793f),new Vector3(.267f,.86f,.66f),.047f,.013f);
            // Fascia support: concealed spine and pitched transition to work surface.
            // Keep the entire support behind the instrument fascia: the
            // original spine edge at Z=.8085 occluded its lower screen area
            // for the seated and close-up eyes. The rear cladding carries
            // it without placing a raised barrier across the switches.
            shell.Plate(console,new Vector3(Centre,-.493f,1.114f),new Vector3(2.91f,.18f,.212f),.023f,.009f);
            shell.Plate(graphite,new Vector3(Centre,-.377f,1.112f),new Vector3(2.89f,.147f,.22f),.02f,.008f);

            // Rounded, gently pitched working deck and narrower recessed brow
            // on the assistant's side. The slight setback opens knee room.
            shell.Plate(console,new Vector3(.004f,-.614f,.645f),new Vector3(1.482f,.607f,.088f),.060f,.026f,slope);
            shell.Plate(console,new Vector3(-1.125f,-.610f,.693f),new Vector3(.808f,.501f,.095f),.051f,.024f,slope);
            shell.Plate(console,new Vector3(-1.880f,-.620f,.744f),new Vector3(.780f,.397f,.105f),.053f,.025f,slope);
            // Discrete front apron pieces follow the three deck depths.
            shell.Plate(graphite,new Vector3(.004f,-.636f,.365f),new Vector3(1.361f,.074f,.052f),.024f,.008f);
            shell.Plate(graphite,new Vector3(-1.125f,-.631f,.467f),new Vector3(.714f,.067f,.049f),.024f,.008f);
            shell.Plate(graphite,new Vector3(-1.880f,-.646f,.567f),new Vector3(.678f,.062f,.044f),.021f,.008f);
            shell.Plate(liner,new Vector3(-1.88f,-.629f,.900f),new Vector3(.78f,.095f,.095f),.025f,.005f);
            // Two satin fasteners in each service access cover.
            foreach (float x in new[] { -1.079f,-.767f,.607f,.711f })
                foreach(float y in new[] { -.742f,-1.385f })
                    shell.Disc(aluminium,new Vector3(x,y,x<0f?.406f:.425f),.007f,.004f,.001f);
            // An unlabelled, recessed knee foot rest, not an interactive pedal.
            shell.Plate(graphite,new Vector3(.008f,-1.415f,.747f),new Vector3(.83f,.383f,.035f),.025f,.008f,horizontal);
        }

        void BuildLeverBase(CabGeometry shell,float x)
        {
            bool power=x<0;
            var pivot=power?DeskMechanics30.PowerPivot:DeskMechanics30.BrakePivot;
            var h=Quaternion.Euler(90f,0f,0f);
            var axial=Quaternion.Euler(0f,90f,0f);
            // A recess with a central opening, rather than a solid slab
            // through which the lever stalk would clip. The actual pin is
            // visibly held by a pair of steel-lined bearing cheeks.
            float w=power?.244f:.212f;
            float l=power?.289f:.238f;
            float slot=power?.058f:.056f;
            float rail=(w-slot)*.5f;
            for(int side=-1;side<=1;side+=2)
            {
                shell.Plate(graphite,pivot+new Vector3(side*(slot+rail)*.5f,-.028f,0),new Vector3(rail,l,.028f),.009f,.004f,h);
                shell.Plate(gasket,pivot+new Vector3(0,-.028f,side*(l-.035f)*.5f),new Vector3(slot,.035f,.028f),.006f,.003f,h);
                shell.Plate(graphite,pivot+new Vector3(side*.044f,-.006f,0),new Vector3(.109f,.065f,.025f),.024f,.006f,axial);
                shell.Plate(aluminium,pivot+new Vector3(side*.059f,0,0),new Vector3(.038f,.038f,.007f),.019f,.003f,axial);
                shell.Plate(gasket,pivot+new Vector3(side*.064f,0,0),new Vector3(.014f,.014f,.005f),.007f,.001f,axial);
            }
            // Real travel graduations correspond to the game command range;
            // different outlines/finishes visually distinguish the two controls.
            if(power)
            {
                shell.Plate(console,pivot+new Vector3(.086f,-.0125f,0),new Vector3(.044f,.222f,.003f),.006f,.001f,h);
                for(int i=0;i<=6;++i)
                    shell.Plate(ivory,pivot+new Vector3(.086f,-.010f,-.09f+i*.030f),new Vector3(i%3==0?.031f:.015f,.0035f,.002f),orientation:h);
            }
            else
            {
                // Curved fixed sector; its ends are the genuine sweep limits.
                for(int i=0;i<=6;++i)
                {
                    var q=DeskMechanics30.BrakeRotation(i/6f);
                    var tick=q*(Vector3.up*.053f);
                    shell.Plate(i==6?vermilion:aluminium,pivot+tick+new Vector3(.058f,0,0),new Vector3(.025f,.0045f,.007f),.001f,0,q);
                }
            }
        }

        Transform BuildLever(float x,Material grip)
        {
            bool power=x<0;
            var lever=new CabGeometry(owned);
            var pivot=power?DeskMechanics30.PowerPivot:DeskMechanics30.BrakePivot;
            lever.Rod(aluminium,new Vector3(-.032f,0,0),new Vector3(.032f,0,0),.014f);
            if(power)
            {
                // Tall, asymmetric joystick with a forward curved neck and
                // broad palm head. No decorative control button on the head.
                lever.Rod(gasket,Vector3.zero,new Vector3(.003f,.094f,-.004f),.018f);
                lever.Rod(graphite,new Vector3(.003f,.076f,-.004f),new Vector3(.012f,.148f,-.017f),.024f);
                lever.Plate(grip,DeskMechanics30.PowerGripLocal,new Vector3(.067f,.088f,.061f),.030f,.012f,Quaternion.Euler(-12f,0,-8f));
                lever.Plate(graphite,DeskMechanics30.PowerGripLocal+new Vector3(.001f,-.008f,-.029f),new Vector3(.046f,.060f,.012f),.018f,.004f);
            }
            else
            {
                // Short dogleg train-brake handle with a transverse rounded
                // cylindrical grasp and a red identification collar.
                lever.Rod(aluminium,Vector3.zero,new Vector3(0,.071f,-.012f),.011f);
                lever.Rod(graphite,new Vector3(0,.068f,-.012f),new Vector3(-.010f,.133f,-.036f),.016f);
                lever.Rod(grip,new Vector3(-.01f,.110f,-.027f),new Vector3(-.01f,.13f,-.035f),.021f);
                var c=DeskMechanics30.BrakeGripLocal;
                lever.Rod(graphite,c+new Vector3(-.059f,0,0),c+new Vector3(.059f,0,0),.022f);
                lever.Rod(grip,c+new Vector3(-.053f,0,0),c+new Vector3(-.045f,0,0),.024f);
                lever.Rod(grip,c+new Vector3(.045f,0,0),c+new Vector3(.053f,0,0),.024f);
            }
            return lever.Build(transform,power?"Traction controller":"Train brake controller",pivot);
        }
    }
}
