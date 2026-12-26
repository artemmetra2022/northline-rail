using UnityEngine;
using UnityEngine.UI;
namespace RailSim
{
    public sealed partial class DriverUI
    {
        int GuideSlots30=>game.ModernEp39?12:11;
        Text guideToggle,guideLegend,zoomButton;RectTransform[] guideRoots;
        RectTransform[,] corners;DeskPatch30[] previousGuide;float nextGuide;int visibleLast=-1,minLast=-1;
        void BuildCabGuide(RectTransform page)
        {
            guideRoots=null;corners=null;guideLegend=null;nextGuide=0;visibleLast=minLast=-1;
            Key(page,"Центр",Width-350,98,93,48,game.CenterView,Panel,Frost,17);
            guideToggle=Key(page,"Метки",164,123,110,49,game.ToggleDeskGuide,Panel,game.DeskGuide?Sea:Muted,17);
            guideToggle.transform.parent.gameObject.SetActive(game.CabFocus);
            zoomButton=Key(page,game.InstrumentView?"Весь пульт":"Приборы",20,123,136,49,game.ToggleInstrumentView,Panel,Frost,18);
            zoomButton.transform.parent.gameObject.SetActive(game.CabFocus);
            if(!game.CabFocus || !game.DeskGuide)return;
            // Pure overlay, no registered touch owners and no one-object-per-frame rebuilding.
            guideRoots=new RectTransform[GuideSlots30];corners=new RectTransform[GuideSlots30,8];previousGuide=new DeskPatch30[GuideSlots30];
            for(int i=0;i<GuideSlots30;i++)
            {
                var root=Box(page,0,0,1,1,new Color(0,0,0,0),ShapeType.Plain).rectTransform;
                guideRoots[i]=root;
                for(int k=0;k<8;k++)corners[i,k]=Box(root,0,0,9,2,i==1?Amber:Sea,ShapeType.Plain).rectTransform;
                root.gameObject.SetActive(false);
            }
            var help=Box(page,20,Height-159,276,59,Panel).rectTransform;OpaqueHUD(help);
            guideLegend=Label(help,"Зоны пульта",9,2,258,27,17,Sea,true);
            Label(help,"Рычаг ↑↓ · сброс ЭКСТР. 0,6 с",9,28,258,25,15,Frost);
        }
        public void RefreshCabGuides(){nextGuide=0;UpdateCabGuides();}
        public void UpdateCabGuides()
        {
            if(game.Page!=ScreenMode.Running)return;
            if(guideToggle && guideToggle.transform.parent.gameObject.activeSelf!=game.CabFocus)
                guideToggle.transform.parent.gameObject.SetActive(game.CabFocus);
            if(zoomButton){
                if(zoomButton.transform.parent.gameObject.activeSelf!=game.CabFocus)zoomButton.transform.parent.gameObject.SetActive(game.CabFocus);
                string caption=game.InstrumentView?"Весь пульт":"Приборы";if(zoomButton.text!=caption)zoomButton.text=caption;
            }
            if(guideRoots==null)return;
            bool available=game.CabFocus&&game.DeskGuide&&game.IsCab;
            if(guideLegend && guideLegend.transform.parent.gameObject.activeSelf!=available)guideLegend.transform.parent.gameObject.SetActive(available);
            if(!available){for(int j=0;j<guideRoots.Length;j++)if(guideRoots[j].gameObject.activeSelf)guideRoots[j].gameObject.SetActive(false);return;}
            if(Time.unscaledTime<nextGuide)return;nextGuide=Time.unscaledTime+.05f;
            float scale=CanvasUnit30();int visible=0,min=int.MaxValue;
            for(int i=0;i<guideRoots.Length;i++)
            {
                var marker=guideRoots[i];
                bool ok=game.DeskTarget(i,scale,out var patch,out var kind);
                var screen=new Vector2(patch.X,patch.Y);var xy=GuideCanvasPoint30(screen);
                ok=ok && xy.x>=patch.EdgeX/scale && xy.y>=patch.EdgeY/scale &&
                    xy.x<=Width-patch.EdgeX/scale && xy.y<=Height-patch.EdgeY/scale && GuideWorldUncovered30(screen);
                bool was=marker.gameObject.activeSelf;if(was!=ok)marker.gameObject.SetActive(ok);if(!ok)continue;
                visible++;min=System.Math.Min(min,(int)(patch.MinSpan+.1f));
                var old=previousGuide[i];float epsilon=.18f*scale;
                if(was&&System.Math.Abs(old.X-patch.X)<epsilon&&System.Math.Abs(old.Y-patch.Y)<epsilon&&
                    System.Math.Abs(old.HX-patch.HX)<epsilon&&System.Math.Abs(old.HY-patch.HY)<epsilon&&
                    System.Math.Abs(old.VX-patch.VX)<epsilon&&System.Math.Abs(old.VY-patch.VY)<epsilon)continue;
                previousGuide[i]=patch;marker.anchoredPosition=new Vector2(xy.x,-xy.y);
                // Corners follow the exact oriented picking parallelogram, not its
                // axis-aligned screen box. The outline itself never intercepts input.
                for(int k=0;k<4;k++)
                {
                    float sx=(k&1)==0?-1:1,sy=(k&2)==0?-1:1;
                    var origin=new Vector2((sx*patch.HX+sy*patch.VX)/scale,(sx*patch.HY+sy*patch.VY)/scale);
                    var a=corners[i,2*k];var b=corners[i,2*k+1];a.anchoredPosition=b.anchoredPosition=origin;
                    a.localRotation=Quaternion.Euler(0,0,(float)(System.Math.Atan2(-sx*patch.HY,-sx*patch.HX)*180/System.Math.PI));
                    b.localRotation=Quaternion.Euler(0,0,(float)(System.Math.Atan2(-sy*patch.VY,-sy*patch.VX)*180/System.Math.PI));
                }
            }
            if(visible!=visibleLast||min!=minLast){visibleLast=visible;minLast=min;
                guideLegend.text=visible==0?"Поверните взгляд к пульту":$"Зоны: {visible}/{GuideSlots30}  ·  мин. {min} ед.";}
        }
    }
}
