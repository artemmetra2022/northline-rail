using UnityEngine;
using UnityEngine.UI;
namespace RailSim
{
    public abstract partial class DriveCanvas
    {
        bool testPanel57,historyPanel59;protected bool graphicsPanel;bool screenDetails34,viewSettings39,directCamera;float nextDisplayText34;
        Text pacingLabel34;Text[] displayLines34;
        void OpenPauseCamera(){graphicsPanel=true;directCamera=true;viewSettings39=true;screenDetails34=false;Rebuild();}
        protected void OpenGraphics(){historyPanel59=testPanel57=false;directCamera=false;graphicsPanel=true;screenDetails34=false;viewSettings39=false;Rebuild();}
        public bool TryCloseGraphics(){if(!graphicsPanel)return false;if(historyPanel59)historyPanel59=false;else if(testPanel57)testPanel57=false;else if(directCamera){directCamera=false;viewSettings39=false;graphicsPanel=false;}else if(viewSettings39)viewSettings39=false;else if(screenDetails34)screenDetails34=false;else graphicsPanel=false;Rebuild();return true;}
        public void RefreshDisplay34()
        {
            if(!graphicsPanel || Time.unscaledTime<nextDisplayText34)return;nextDisplayText34=Time.unscaledTime+1;
            if(screenDetails34&&displayLines34!=null){for(int i=0;i<displayLines34.Length;i++)if(displayLines34[i])displayLines34[i].text=game.DisplayDetail34(i);}
            else if(pacingLabel34)pacingLabel34.text=game.PacingNote;
        }
        protected void GraphicsDialog(RectTransform root)
        {
            pacingLabel34=null;displayLines34=null;nextDisplayText34=0;
            if(historyPanel59){HistoryDialog59(root);return;}
            if(testPanel57){TestDialog57(root);return;}
            if(viewSettings39){ViewSettingsDialog39(root);return;}if(screenDetails34){DeviceDialog34(root);return;}
            var p=Modal(root,688);Label(p,"Графика и кадры",15,5,530,48,35,Frost,true,Center);
            void Item(int y,string label,string value,System.Action click){
                Label(p,label,26,y,235,48,21,Frost);Key(p,value,268,y,264,48,()=>{click();Rebuild();},Slate,Sea,21);}
            Item(59,"Выбранный профиль",game.ProfileName,game.ToggleQuality);
            Item(112,"Целевая частота",game.FrameCap+" FPS",game.CycleFrameCap);
            Item(165,"Автоподстройка",game.Adaptive?"Включена":"Выключена",game.ToggleAdaptive);
            Item(218,"Счётчик FPS",game.ShowLiveFPS?"На экране":"Скрыт",game.ToggleLiveFPS34);
            Label(p,"Предел нагрузки: "+game.BudgetName+"  ·  физика: 50 Гц",14,271,532,26,17,Amber,false,Center);
            pacingLabel34=Label(p,game.PacingNote,12,297,536,23,16,Muted,false,Center);
            Key(p,"Камера и видимость",22,322,253,72,()=>{viewSettings39=true;Rebuild();},Panel,Sea,19);
            Key(p,"Экран и 120 Гц",285,322,250,72,()=>{screenDetails34=true;Rebuild();},Panel,Sea,20);
            Label(p,"Замеры активного рейса",22,397,516,28,21,Frost,true,Center);
            Label(p,game.PerformanceSummary,10,426,540,29,20,Sea,true,Center);
            Label(p,game.SampleWindow,10,456,540,27,16,Muted,false,Center);
            Label(p,"Среднее / p95 / p99",16,492,528,24,16,Muted,false,Center);
            Label(p,"CPU · осн. поток",24,521,205,27,16,Frost);
            Label(p,game.NativeTimes(true),224,521,310,27,16,Frost,false,Right);
            Label(p,"GPU · кадр",24,551,200,27,16,Frost);
            Label(p,game.NativeTimes(false),224,551,310,27,16,Frost,false,Right);
            Key(p,"Долгий рейс  ·  журнал FPS  ›",22,579,515,37,()=>{historyPanel59=true;Rebuild();},Slate,Sea,18);
            Key(p,"Назад",22,622,176,56,()=>TryCloseGraphics(),Slate,Frost,20);
            Key(p,game.Testing57?"Ход теста  ›":"Стресс-тест  /  отчёт",211,622,326,56,()=>{testPanel57=true;Rebuild();},Amber,Ink,20);
        }
        protected void TestBadge57(RectTransform page){
            if(!game.Testing57)return;
            game.badge57=Label(page,"Замер…",Width*.5f-210,Height-145,420,32,18,Amber,true,Center);
        }
        void HistoryDialog59(RectTransform root){
            var p=Modal(root,688);
            Label(p,"Долгий рейс",12,5,536,52,32,Frost,true,Center);
            Label(p,"Каждые 10 с с запуска игры, по всем рейсам.\nПаузы и сравнительный тест исключены.",12,60,536,55,17,Muted,false,Center);
            Box(p,15,126,530,320,Ink);
            var report=Label(p,game.History59(false),25,132,510,308,17,Frost);
            report.lineSpacing=1.12f;
            Label(p,"Нагрев Android от 0 до 6. Прочерк — нет данных.\nЧастота экрана и настройки указаны на конец интервала.\nВ отчёте — до 30 минут активной игры.",10,451,540,95,16,Muted,false,Center);
            Key(p,"Назад",22,611,166,60,()=>TryCloseGraphics(),Slate,Frost,20);
            var copied=Label(p,"",200,574,338,30,16,Sea,false,Center);
            Key(p,"Копировать отчёт",200,611,338,60,()=>{GUIUtility.systemCopyBuffer=game.History59(true);copied.text="Скопировано";},Amber,Ink,20);
        }
        void TestDialog57(RectTransform root){
            var p=Modal(root,688);
            Label(p,"Стресс-тест",12,5,536,52,32,Frost,true,Center);
            Label(p,"44 с  ·  по очереди отключаем траву, деревья и тени,\nснижаем разрешение и дальность. Затем всё вернётся.",20,60,520,55,17,Muted,false,Center);
            void Start57(bool trip){
                testPanel57=graphicsPanel=false;
                game.BeginTest57(trip);
                game.ResumeTest57();
            }
            if(game.Testing57){
                Key(p,"Продолжить",22,124,251,62,()=>{testPanel57=graphicsPanel=false;game.ResumeTest57();},Sea,Ink,20);
                Key(p,"Закончить замер",286,124,251,62,()=>{game.FinishTest57();Rebuild();},Slate,Amber,19);
            }else if(game.CanTest57){
                Key(p,"Запустить тест",22,124,251,62,()=>Start57(false),Sea,Ink,20);
                Key(p,"Запись маршрута",286,124,251,62,()=>Start57(true),Slate,Sea,19);
            }else Label(p,"Запуск доступен в паузе рейса",20,124,520,62,20,Amber,true,Center);
            Label(p,"Запись маршрута сохраняет замеры каждые 100 м",10,194,540,32,17,Muted,false,Center);
            Box(p,20,237,520,290,Ink);
            var report=Label(p,game.Results57(false),32,243,496,278,17,Frost);
            report.horizontalOverflow=HorizontalWrapMode.Wrap;
            report.lineSpacing=1.12f;
            Label(p,"Плюс FPS — прирост при снижении нагрузки.\nПрочерк — устройство не вернуло время.",12,536,536,62,17,Muted,false,Center);
            Key(p,"Назад",22,611,166,60,()=>TryCloseGraphics(),Slate,Frost,20);
            if(game.HasTest57){
                var copied=Label(p,"",200,580,338,28,15,Sea,false,Center);
                Key(p,"Копировать отчёт",200,611,338,60,()=>{GUIUtility.systemCopyBuffer=game.Results57(true);copied.text="Скопировано";},Amber,Ink,20);
            }
        }
        partial void SoundLevelRow39(RectTransform p);
        void ViewSettingsDialog39(RectTransform root){
            var p=Modal(root,632);Label(p,"Камера и видимость",12,16,536,58,32,Frost,true,Center);
            Label(p,"Дальность обзора",26,92,235,58,21,Frost);
            Key(p,ViewSettings39.RangeLabel(game.Ultra),268,83,264,72,()=>{game.ChangeRange39();Rebuild();},Slate,Sea,22);
            Label(p,"Инверсия оси X",26,165,235,58,21,Frost);
            Key(p,ViewSettings39.Invert?"Включена":"Выключена",268,164,264,72,()=>{ViewSettings39.ToggleX();Rebuild();},Slate,Sea,22);
            Label(p,"Инверсия оси Y",26,244,235,58,21,Frost);
            Key(p,ViewSettings39.InvertY?"Включена":"Выключена",268,244,264,62,()=>{ViewSettings39.ToggleY();Rebuild();},Slate,Sea,22);
            Label(p,"Внешний вид: один палец вращает; щипок меняет масштаб.",12,472,536,26,16,Muted,false,Center);
            Label(p,"Свободный вид: два пальца смещают камеру, щипок двигает вперёд.",12,502,536,35,14,Muted,false,Center);
            SoundLevelRow39(p);
            Label(p,"Качка кабины",26,395,235,62,21,Frost);
            Key(p,RideMotion48.Name,268,395,264,64,()=>{RideMotion48.Cycle();Rebuild();},Slate,Sea,22);
            Key(p,directCamera?"Назад к паузе":"Назад к графике",52,546,456,72,()=>TryCloseGraphics(),Amber,Ink,22);
        }
        void DeviceDialog34(RectTransform root)
        {
            var p=Modal(root,624);
            Label(p,"Экран и частота кадров",14,12,532,56,30,Frost,true,Center);
            Label(p,"Показание ОС — не измерение производительности игры.",13,72,534,30,16,Muted,false,Center);
            string[] names={"Цель игры","Режим экрана Android","Частота, видимая игре","Запрос приложения","Доступно при этом разрешении","Условия устройства"};
            displayLines34=new Text[names.Length];
            for(int i=0;i<names.Length;i++){
                int y=114+i*66;Box(p,22,y,516,62,i%2==0?Slate:Panel,ShapeType.Plain);
                Label(p,names[i],36,y+3,488,24,15,Muted);
                displayLines34[i]=Label(p,game.DisplayDetail34(i),36,y+29,488,30,18,Frost,true);
            }
            Label(p,"Android может ограничить режим; сравните со счётчиком FPS.",12,520,536,30,15,Muted,false,Center);
            Key(p,"Повторить запрос",26,561,241,48,()=>{game.RetryDisplay34();RefreshDisplay34();},Slate,Sea,18);
            Key(p,"Назад к графике",284,561,248,48,()=>TryCloseGraphics(),Amber,Ink,19);
        }
    }
}
