using System;using System.Linq;using System.Reflection;using System.Collections.Generic;using UnityEngine;
namespace RailSim{internal static class RangeProof39 {
 static BindingFlags fl=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Q(bool pass,string s){if(!pass)throw new Exception("View39: "+s);}
 internal static void Test(RailWorld world,RailRoute route){
  var cam=new GameObject("Range probe").AddComponent<Camera>();var day=new GameObject("Sun probe").AddComponent<Daylight>();day.Initialize(cam);
  var atmo=new Atmosphere();atmo.Set(new WeatherChoice{Sky=WeatherKind.Rain,Hour=DayPart.Night},true);atmo.Step(3,3,0,false);
  var flora=(VegRender)typeof(RailWorld).GetField("flora",fl).GetValue(world);
  var areas=(List<(GameObject group,float centre,float range)>)typeof(RailWorld).GetField("areas",fl).GetValue(world);
  foreach(bool ultra in new[]{false,true}){
    int count=ViewSettings39.RangeCount;float[] clips=new float[count],fog=new float[count];int[] geom=new int[count],trees=new int[count];
    for(int k=0;k<count;k++){
      PlayerPrefs.SetInt(ViewSettings39.RangeKey,k);ViewSettings39.Load();world.SelectService(JourneyId.Meet707);world.CameraFocus39=1600;
      day.Apply(ultra);day.Weather(atmo.Frame,atmo.Choice,1600);world.UpdateView(1600,ultra,false);
      for(int f=0;f<40;f++)flora.Update(1600,route.At(1600).Position,JourneyId.Meet707,ultra);
      clips[k]=cam.farClipPlane;fog[k]=RenderSettings.fogEndDistance;geom[k]=areas.Count(g=>g.group.activeSelf);trees[k]=flora.Instances;
      Q(Math.Abs(cam.farClipPlane-(ultra?1430:810)*ViewSettings39.Scale)<.01&&fog[k]<clips[k],"clipping or fog");
    }
    Q(Math.Abs(clips[4]-(ultra?5000:2832))<.5f&&fog[4]>fog[3]&&geom[4]>=geom[3]&&trees[4]>=trees[3],"maximum range regressed");
    Q(clips[3]>clips[2]&&fog[3]>fog[2]&&geom[3]>=geom[2]&&trees[3]>=trees[2],"extended range regressed");
    Q(clips[0]<clips[1]&&clips[1]<clips[2]&&fog[0]<fog[1]&&fog[1]<fog[2]&&geom[0]<geom[1]&&geom[1]<geom[2]&&trees[0]<trees[1]&&trees[1]<trees[2],"settings did not gate real visuals");
    Console.WriteLine("PASS 039 "+(ultra?"Ultra":"Standard")+" real farClip ["+string.Join(",",clips)+"], fog ["+string.Join(",",fog)+"], active terrain groups ["+string.Join(",",geom)+"], visible vegetation instances ["+string.Join(",",trees)+"]");
  }
  // The actual renderer in Player supplies these two local bounds. Use deliberately off-centre
  // inputs from a much longer status to check local rectangle containment, not font rendering.
  var b=(TextMesh)typeof(RailWorld).GetField("forestBoard",fl).GetValue(world);var h=(TextMesh)typeof(RailWorld).GetField("forestHeading",fl).GetValue(world);
  var late=typeof(RailWorld).GetMethod("LateUpdate",fl);world.UpdateView(1500,true,false);world.CameraFocus39=1500;world.UpdateView(1500,true,false);
  foreach(var t in new[]{b,h})foreach(float width in new[]{1.2f,2.4f,3.8f,5.6f,12.25f}){
    t.text="ПРОВЕРКА "+width;t.GetComponent<MeshRenderer>().localBounds=new Bounds(new Vector3(.24f,.014f,0),new Vector3(width,.315f,0));
    late.Invoke(world,null);var v=t.transform.localScale;Q(v.x<=1&&v.x>0&&(width+.48)*v.x<4.401&&v.y*.343<=(t==b?.361:.381),"board escaped its front face");
  }
  PlayerPrefs.SetInt(ViewSettings39.RangeKey,1);ViewSettings39.Load();world.CameraFocus39=float.NaN;world.SelectService(JourneyId.Clear);world.UpdateView(0,true,false);
 }
}}
