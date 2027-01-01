// Optional inspection data, not a Unity screenshot. Screen-space geometry
// comes from the actual canvas hierarchy and StudioPlot's submitted mesh.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UnityEngine;
using UnityEngine.UI;

namespace RailSim
{
    internal static class ScreenTrace
    {
        internal static void Dump(TouchCanvas view,string file)
        {
            string root=Environment.GetEnvironmentVariable("MAPSTUDIO_TRACE");
            if (string.IsNullOrEmpty(root)) return;
            Directory.CreateDirectory(root);
            var draw=new List<object>();
            void Walk(Transform t)
            {
                if (!t.gameObject.activeInHierarchy) return;
                if (t is RectTransform r)
                {
                    var screen=RectTransformUtility.ScreenRect(r);
                    float x=screen.x-Screen.safeArea.x, y=Screen.safeArea.yMax-screen.yMax;
                    float w=screen.width, h=screen.height;
                    float scale=w/Mathf.Max(1,r.sizeDelta.x);
                    int[] Ink(Graphic g)=>new[]{Mathf.RoundToInt(g.color.r*255),Mathf.RoundToInt(g.color.g*255),
                        Mathf.RoundToInt(g.color.b*255),Mathf.RoundToInt(g.color.a*255)};
                    var box=t.GetComponent<Image>();
                    if (box) draw.Add(new{x,y,w,h,scale,color=Ink(box),round=box.sprite!=null});
                    var text=t.GetComponent<Text>();
                    if (text) draw.Add(new{x,y,w,h,scale,color=Ink(text),value=text.text,
                        face=text.font==Art.Font?"PTS":"Russo",size=text.fontSize,
                        align=text.alignment.ToString(),min=text.resizeTextMinSize});
                    var plot=t.GetComponent<StudioPlot>();
                    if (plot)
                    {
                        var mesh=plot.BuildMesh();
                        draw.Add(new{x,y,w,h,scale,points=mesh.Points,faces=mesh.Faces});
                    }
                }
                foreach(var child in t.children) Walk(child);
            }
            Walk(view.transform);
            File.WriteAllText(Path.Combine(root,file+".json"),JsonSerializer.Serialize(
                new{width=Screen.safeArea.width,height=Screen.safeArea.height,draw}));
        }
    }
}
