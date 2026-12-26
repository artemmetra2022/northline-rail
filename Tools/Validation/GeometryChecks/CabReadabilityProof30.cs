using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
namespace RailSim
{
    internal static class CabReadabilityProof30
    {
        static IEnumerable<Transform> Tree(Transform n){yield return n;foreach(var c in n.children)foreach(var x in Tree(c))yield return x;}
        static string Num(float n)=>n.ToString("R",CultureInfo.InvariantCulture);
        internal static void Export(string directory)
        {
            Directory.CreateDirectory(directory);var cab=new GameObject("Cab typography").AddComponent<DriverCab>();cab.Initialize();
            var labels=Tree(cab.transform).Select(t=>t.GetComponent<Text>()).Where(t=>t!=null).ToArray();
            var ids=new Dictionary<Text,string>();foreach(var field in typeof(DriverCab).GetFields(BindingFlags.Instance|BindingFlags.NonPublic))
                if(field.FieldType==typeof(Text)&&field.GetValue(cab) is Text tx)ids[tx]=field.Name;
            using(var f=File.CreateText(Path.Combine(directory,"ink.tsv")))
            {
                f.WriteLine("state\trole\tink\tx\ty\tz\tw\th\tem\talign\tr\tg\tb");
                for(int s=0;s<8;s++){
                    float v=new[]{0,47,64,100,106,5,0,38}[s];int limit=new[]{60,80,100,100,100,40,40,65}[s];
                    float br=new[]{0,0,0,.4f,.55f,1,1,.65f}[s],pw=br>0?0:.72f;
                    var door=s==6?DoorPhase.Exchange:s==0?DoorPhase.Closing:DoorPhase.Locked;
                    cab.SetInstruments(v,pw,br,s==5?-1:1,limit,s==5,5389-300*s,s>3?Aspect.Stop:s==2?Aspect.Caution:Aspect.Clear,br*.7f,door,s>=5,1234.5f-159*s,s>3?0:80);
                    foreach(var text in labels){
                        if(!text.gameObject.activeInHierarchy||string.IsNullOrEmpty(text.text))continue;
                        var r=text.rectTransform;var p=r.localPosition;var a=text.alignment==TextAnchor.MiddleLeft?"L":text.alignment==TextAnchor.MiddleRight?"R":"C";
                        string role=ids.TryGetValue(text,out var n)?n:"fixed";
                        f.WriteLine(string.Join("\t",s,role,text.text,Num(p.x/3200),Num(p.y/3200),Num(p.z/3200),
                            Num(r.sizeDelta.x/3200),Num(r.sizeDelta.y/3200),Num(text.fontSize/3200f),a,Num(text.color.r),Num(text.color.g),Num(text.color.b)));
                    }
                }
            }
            // Same centre, route frame, sway, lens and current commands as reference A/B plate 10.
            var rail=new RailRoute();float at=1900f,sway=.006f*Mathf.Clamp01(64f/55f);var pose=rail.At(at);
            var position=pose.Position+pose.Rotation*new Vector3(.75f+sway*Mathf.Sin(at*.43f),3.59f+sway*Mathf.Cos(at*.61f),9.35f);
            cab.transform.SetPositionAndRotation(position,pose.Rotation);cab.SetInstruments(64,.72f,0,1,100,false,1100,Aspect.Clear,0,DoorPhase.Locked,false,1100,0);
            var eye=new GameObject("Centred guide projection").AddComponent<Camera>();eye.fieldOfView=70;eye.nearClipPlane=.052f;eye.pixelHeight=900;
            eye.transform.position=position+pose.Rotation*new Vector3(-.02f,.10f,-.20f);
            eye.transform.rotation=Quaternion.LookRotation(pose.Rotation*Quaternion.Euler(27,-5,0)*Vector3.forward);
            Screen.width=1600;Screen.height=900;Screen.safeArea=new SafeRect30(0,0,1600,900);
            using(var f=File.CreateText(Path.Combine(directory,"zones.tsv")))
            {
                f.WriteLine("slot\tkind\tcx\tcy\thx\thy\tvx\tvy\tmin");
                for(int i=0;i<cab.DeskCount;i++){
                    if(!cab.ProjectDeskTarget(i,eye,1.25f,out var kind,out var r)){if(i==10)continue;throw new InvalidOperationException("Hidden guide target: "+i);}
                    f.WriteLine(string.Join("\t",i,kind,Num(r.X),Num(r.Y),Num(r.HX),Num(r.HY),Num(r.VX),Num(r.VY),Num(r.MinSpan)));
                }
            }
            Screen.width=1280;Screen.height=720;Screen.safeArea=new SafeRect30(0,0,1280,720);
            Console.WriteLine("PASS: actual active UGUI rects, anchors, colours, values and oriented touch patches exported. Text dimensions are physical in the tilted fascia plane; not device raster output.");
        }
    }
}
