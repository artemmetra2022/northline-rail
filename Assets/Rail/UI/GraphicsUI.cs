using UnityEngine;
namespace RailSim
{
    public sealed partial class DriverUI
    {
        bool graphicsPanel;
        void OpenGraphics(){graphicsPanel=true;Rebuild();}
        public bool TryCloseGraphics(){if(!graphicsPanel)return false;graphicsPanel=false;Rebuild();return true;}
        void GraphicsDialog(RectTransform root)
        {
            var p=Modal(root,648);Label(p,"Графика и кадры",15,13,530,48,35,Frost,true,Center);
            void Item(int y,string label,string value,System.Action click)
            {
                Label(p,label,26,y,235,48,21,Frost);
                Key(p,value,268,y,264,48,()=>{click();Rebuild();},Slate,Sea,21);
            }
            Item(76,"Выбранный профиль",game.ProfileName,game.ToggleQuality);
            Item(133,"Целевая частота",game.FrameCap+" FPS",game.CycleFrameCap);
            Item(190,"Автоподстройка",game.Adaptive?"Включена":"Выключена",game.ToggleAdaptive);
            Label(p,"Предел нагрузки: "+game.BudgetName+"  ·  физика: 50 Гц",14,245,532,29,18,Amber,false,Center);
            Label(p,game.PacingNote,14,275,532,26,17,Muted,false,Center);
            Box(p,24,312,512,2,Slate,ShapeType.Plain);
            Label(p,"Замеры активного рейса",22,325,516,37,23,Frost,true,Center);
            Label(p,game.PerformanceSummary,10,366,540,32,21,Sea,true,Center);
            Label(p,game.SampleWindow,10,401,540,29,17,Muted,false,Center);
            Label(p,"Среднее / p95 / p99",16,443,528,27,17,Muted,false,Center);
            Label(p,"CPU · осн. поток",24,474,205,28,17,Frost);
            Label(p,game.NativeTimes(true),224,474,310,28,17,Frost,false,Right);
            Label(p,"GPU · кадр",24,510,200,28,17,Frost);
            Label(p,game.NativeTimes(false),224,510,310,28,17,Frost,false,Right);
            Label(p,"Окно до 12 с. Для p95 нужно 20 кадров, для p99 — 100.",12,549,536,29,16,Muted,false,Center);
            Key(p,"Назад",52,589,456,48,()=>TryCloseGraphics(),Amber,Ink,22);
        }
    }
}
