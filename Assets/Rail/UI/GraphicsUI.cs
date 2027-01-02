using UnityEngine;
using UnityEngine.UI;
namespace RailSim
{
    public abstract partial class DriveCanvas
    {
        bool heatPanel64;
        bool testPanel57,historyPanel59,graph63;protected bool graphicsPanel;bool screenDetails34,viewSettings39,directCamera;float nextDisplayText34;
        Text samplesLabel80,pacingLabel34;Text[] displayLines34;
        void OpenPauseCamera(){heatPanel64=false;graphicsPanel=true;directCamera=true;viewSettings39=true;screenDetails34=false;Rebuild();}
        protected void OpenGraphics(){heatPanel64=false;graph63=historyPanel59=testPanel57=false;directCamera=false;graphicsPanel=true;screenDetails34=false;viewSettings39=false;Rebuild();}
        public bool TryCloseGraphics(){if(!graphicsPanel)return false;if(heatPanel64)heatPanel64=false;else if(historyPanel59)historyPanel59=false;else if(testPanel57)testPanel57=false;else if(directCamera){directCamera=false;viewSettings39=false;graphicsPanel=false;}else if(viewSettings39)viewSettings39=false;else if(screenDetails34)screenDetails34=false;else graphicsPanel=false;Rebuild();return true;}
        public void RefreshDisplay34()
        {
            if(!graphicsPanel || Time.unscaledTime<nextDisplayText34)return;nextDisplayText34=Time.unscaledTime+1;
            if(samplesLabel80)samplesLabel80.text=game.SamplesLabel80;
            if(heatPanel64&&pacingLabel34)pacingLabel34.text=game.DisplayDetail34(0);
            else if(screenDetails34&&displayLines34!=null){for(int i=0;i<displayLines34.Length;i++)if(displayLines34[i])displayLines34[i].text=game.DisplayDetail34(i);}
            else if(pacingLabel34)pacingLabel34.text=game.PacingNote;
        }
        protected void GraphicsDialog(RectTransform root)
        {
            samplesLabel80=pacingLabel34=null;displayLines34=null;nextDisplayText34=0;
            if(heatPanel64){HeatDialog64(root);return;}
            if(historyPanel59){HistoryDialog59(root);return;}
            if(testPanel57){TestDialog57(root);return;}
            if(viewSettings39){ViewSettingsDialog39(root);return;}if(screenDetails34){DeviceDialog34(root);return;}
            var p=Modal(root,688);Label(p,"Графика и кадры",15,5,530,48,35,Frost,true,Center);
            void Item(int y,string label,string value,System.Action click){
                Label(p,label,26,y,235,48,21,Frost);Key(p,value,268,y,264,48,()=>{click();Rebuild();},Slate,Sea,21);}
            Item(59,"Выбранный профиль",game.ProfileName,game.ToggleQuality);
            Item(112,"Целевая частота",game.FrameCap+" FPS",game.CycleFrameCap);
            Label(p,"Сглаживание MSAA",26,165,235,48,21,Frost);
            if(game.Ultra)
                samplesLabel80=Key(p,game.SamplesLabel80,268,165,264,48,()=>{game.ToggleSamples80();Rebuild();},Slate,Sea,18);
            else Label(p,game.SamplesLabel80,268,165,264,48,19,Muted,true,Center);
            Key(p,"Автоподстройка: "+(game.Adaptive?"вкл.":"выкл."),22,218,253,48,()=>{game.ToggleAdaptive();Rebuild();},Slate,Sea,18);
            Key(p,"Счётчик FPS: "+(game.ShowLiveFPS?"вкл.":"выкл."),285,218,250,48,()=>{game.ToggleLiveFPS34();Rebuild();},Slate,Sea,19);
            Key(p,"Контроль нагрева · "+game.HeatLabel64+(game.Eco63?"  + Эко":""),22,271,515,43,()=>{heatPanel64=true;Rebuild();},Slate,Sea,18);
            pacingLabel34=Label(p,game.PacingNote,12,315,536,26,16,Muted,false,Center);
            Key(p,"Камера и видимость",22,344,253,50,()=>{viewSettings39=true;Rebuild();},Panel,Sea,19);
            Key(p,"Экран и 120 Гц",285,344,250,50,()=>{screenDetails34=true;Rebuild();},Panel,Sea,20);
            Label(p,"Замеры рейса  ·  профиль нагрузки «"+game.BudgetName+"»",22,397,516,28,18,Frost,true,Center);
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
        void HeatDialog64(RectTransform root)
        {
            var p=Modal(root,640);
            Label(p,"Контроль нагрева",14,12,532,55,32,Frost,true,Center);
            void Choice(int mode,int y,string title,string hint){
                bool selected=game.HeatMode64==mode;
                Key(p,(selected?"●  ":"")+title,22,y,516,48,()=>{
                    game.ChooseHeat64(mode);Rebuild();
                },selected?Sea:Slate,selected?Ink:Sea,21);
                Label(p,hint,15,y+50,530,38,16,Muted,false,Center);
            }
            Choice(HeatControl64.Off,74,"Выключен","В рейсе действует выбранный лимит FPS.");
            Choice(HeatControl64.Balanced,167,"Сбалансированный","39 °C — MSAA ×2, 40 °C — запрос 90 Гц, если доступно.");
            Choice(HeatControl64.Saving,260,"Энергосбережение","До 60 FPS без изменения качества графики.");
            Label(p,"При критическом нагреве оба активных режима дают до 30 FPS.\nМеню работает до 30 FPS, пауза до 10 FPS.",12,355,536,60,15,Muted,false,Center);
            Key(p,game.Eco63?"Эко-графика включена":"Эко-графика выключена",22,429,516,48,
                ()=>{game.ToggleEco63();Rebuild();},game.Eco63?Sea:Slate,game.Eco63?Ink:Sea,20);
            Label(p,"Отдельный лимит до 60 FPS с уменьшением разрешения 3D.",12,482,536,38,16,Muted,false,Center);
            pacingLabel34=Label(p,game.DisplayDetail34(0),12,524,536,32,17,Frost,false,Center);
            Key(p,"Назад к графике",22,565,516,55,()=>TryCloseGraphics(),Amber,Ink,21);
        }
        protected void TestBadge57(RectTransform page){
            if(!game.Testing57)return;
            game.badge57=Label(page,"Замер…",Width*.5f-210,Height-145,420,32,18,Amber,true,Center);
        }
        void HistoryDialog59(RectTransform root){
            var p=Modal(root,688);
            Label(p,"Долгий рейс",12,5,536,52,32,Frost,true,Center);
            Label(p,"Каждые 10 с с запуска игры, по всем рейсам.\nПаузы и сравнительный тест исключены.",12,60,536,55,17,Muted,false,Center);
            if(graph63){
                Box(p,15,121,530,214,Ink);
                int n=game.Bars63;
                Label(p,n==0?"Ждём первый замер…":"FPS за последние "+(n*10)+" с   ·   столбец 10 с",22,127,516,30,18,Frost,true,Center);
                for(int f=0;f<=120;f+=30){
                    float y=306-1.15f*f;
                    Label(p,f.ToString(),20,y-12,40,24,14,Muted,false,Right);
                    Box(p,66,y,466,1,Slate,ShapeType.Plain);
                }
                float min=999,max=0;
                for(int i=0;i<n;i++){
                    float fps=game.Fps63(i),h=Mathf.Clamp(fps,1,120)*1.15f;
                    min=Mathf.Min(min,fps);max=Mathf.Max(max,fps);
                    Box(p,68+(30-n+i)*15.5f,306-h,12,h,fps<45?Amber:Sea,ShapeType.Plain);
                }
                if(n>0)Label(p,$"Мин. {min:0.#}    ·    Макс. {max:0.#}    ·    Сейчас {game.Fps63(n-1):0.#}",25,307,510,25,15,Frost,false,Center);
                Label(p,"Самые долгие кадры сеанса  ·  от 50 мс",18,341,524,32,19,Amber,true,Center);
                Label(p,game.Stalls63(),22,377,516,156,16,Frost,false,Center).lineSpacing=1.22f;
            }else{
                Box(p,15,120,530,335,Ink);
                Label(p,game.History59(false),25,122,510,331,15,Frost).lineSpacing=1.08f;
                Label(p,"Нагрев Android от 0 до 6. ОС — экономия в системе.\nЭко — экономия в игре. В отчёте до 30 минут езды.",10,456,540,65,16,Muted,false,Center);
            }
            Key(p,graph63?"Сводка рейса":"График FPS и долгие кадры",22,529,516,46,()=>{graph63=!graph63;Rebuild();},Slate,Sea,19);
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
            if(!game.Testing57&&game.CanCompare78){
                Key(p,"Стоя на месте: лес, тени и MSAA ×4/×2 · 55 с",22,192,515,39,()=>{
                    testPanel57=graphicsPanel=false;
                    game.BeginTest57(false,true);game.ResumeTest57();
                },Slate,Sea,17);
            }else Label(p,game.CanTest57&&!game.Testing57?"Для GPU: Ультра, без авто, Эко и контроля нагрева":"Запись маршрута сохраняет замеры каждые 100 м",10,194,540,32,16,Muted,false,Center);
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
            Label(p,"Сцепка и салон",26,395,235,62,21,Frost);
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
