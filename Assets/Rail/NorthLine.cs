using UnityEngine;

namespace RailSim
{
    public enum ScreenMode { Menu, Running, Paused, Result }

    public sealed class NorthLine : MonoBehaviour
    {
        enum View { Cab, Front, Chase, Panorama }

        public Trip Run { get; private set; }
        public ScreenMode Page { get; private set; }
        public bool Ultra { get; private set; }
        public bool Sound { get; private set; }

        RailRoute route;
        RailWorld world;
        RollingStock consist;
        DriverCab cab;
        DriverUI ui;
        Daylight sky;
        RailAudio railAudio;
        Camera eye;
        View view;
        float yaw, pitch, previousPosition;

        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;
            Input.simulateMouseWithTouches = false;
            Time.fixedDeltaTime = Trip.StepSeconds;
            Ultra = PlayerPrefs.GetInt("Ultra", 1) != 0;
            Sound = PlayerPrefs.GetInt("Sound", 1) != 0;
            eye = new GameObject("Driver view").AddComponent<Camera>();
            eye.tag = "MainCamera";
            eye.gameObject.AddComponent<AudioListener>();
            sky = new GameObject("Afternoon").AddComponent<Daylight>();
            sky.Initialize(eye);
            route = new RailRoute();
            world = new GameObject("Сосновая — Озёрная").AddComponent<RailWorld>();
            world.Initialize(route);
            consist = new GameObject("ЭП20 + 4").AddComponent<RollingStock>();
            consist.Initialize(route);
            cab = new GameObject("Кабина").AddComponent<DriverCab>();
            cab.Initialize();
            railAudio = gameObject.AddComponent<RailAudio>();
            railAudio.Initialize();
            Menu();
            PositionCamera(0);
            sky.Apply(Ultra);
            ui = gameObject.AddComponent<DriverUI>();
            ui.Initialize(this);
        }

        public void Menu()
        {
            Page = ScreenMode.Menu;
            Run = new Trip(false);
            ResetScene(View.Front);
        }

        public void StartTrip(bool delayed)
        {
            Page = ScreenMode.Running;
            Run = new Trip(delayed);
            ResetScene(View.Cab);
        }

        void ResetScene(View mode)
        {
            previousPosition = 0;
            consist.Place(0);
            world.UpdateView(0, Ultra, Run.Red);
            railAudio.ResetSound();
            SetView(mode);
            if (ui) ui.Rebuild();
        }

        void SetView(View mode)
        {
            view = mode;
            yaw = pitch = 0;
            bool driver = view == View.Cab;
            cab.gameObject.SetActive(driver);
            consist.ShowLoco(!driver);
            eye.nearClipPlane = driver ? .052f : .2f;
            eye.fieldOfView = Page == ScreenMode.Menu ? 38 : driver ? 60 : 48;
        }

        public void CycleCamera() => SetView((View)(((int)view + 1) % 4));

        public void Look(Vector2 delta)
        {
            if (Page != ScreenMode.Running) return;
            yaw -= delta.x * .135f;
            pitch += delta.y * .105f;
            if (view == View.Cab) yaw = Mathf.Clamp(yaw, -80, 80);
            pitch = Mathf.Clamp(pitch, view == View.Cab ? -30 : -10, 36);
        }

        public void TogglePause()
        {
            if (Page == ScreenMode.Running) Page = ScreenMode.Paused;
            else if (Page == ScreenMode.Paused) Page = ScreenMode.Running;
            else return;
            ui.Rebuild();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Page == ScreenMode.Running && ui) TogglePause();
        }

        public void ToggleQuality()
        {
            Ultra = !Ultra;
            sky.Apply(Ultra);
            world.UpdateView(Run.Position, Ultra, Run.Red);
            PlayerPrefs.SetInt("Ultra", Ultra ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ToggleSound()
        {
            Sound = !Sound;
            PlayerPrefs.SetInt("Sound", Sound ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void Horn()
        {
            if (Sound) railAudio.Horn();
        }

        void Update()
        {
            ui.ReadInput();
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            if (Page != ScreenMode.Running) return;
            if (Input.GetKeyDown(KeyCode.C)) CycleCamera();
            if (Input.GetKeyDown(KeyCode.H)) Horn();
            if (Input.GetKeyDown(KeyCode.R)) Run.ToggleDirection();
            if (Input.GetKeyDown(KeyCode.Space)) Run.EmergencyButton();
            if (Input.GetKeyDown(KeyCode.Return)) Run.OpenDoors();
            if (Input.GetKey(KeyCode.W)) Run.SetPower(Run.Power + Time.deltaTime);
            if (Input.GetKey(KeyCode.S)) Run.SetPower(Run.Power - Time.deltaTime);
            if (Input.GetKey(KeyCode.D)) Run.SetBrake(Run.Brake + Time.deltaTime);
            if (Input.GetKey(KeyCode.A)) Run.SetBrake(Run.Brake - Time.deltaTime);
            ui.UpdateReadouts();
        }

        void FixedUpdate()
        {
            if (Page != ScreenMode.Running) return;
            previousPosition = Run.Position;
            Run.Step();
            if (!Run.Finished) return;

            Page = ScreenMode.Result;
            if (Run.State == RunState.Complete)
            {
                string key = Run.Delayed ? "BestDelay" : "BestClear";
                PlayerPrefs.SetInt(key, Mathf.Max(Run.Score, PlayerPrefs.GetInt(key)));
                PlayerPrefs.Save();
            }
            ui.Rebuild();
        }

        void LateUpdate()
        {
            float t = (Time.time - Time.fixedTime) / Time.fixedDeltaTime;
            float metres = Page == ScreenMode.Running ? Mathf.Lerp(previousPosition, Run.Position, t) : Run.Position;
            if (Page == ScreenMode.Running || Page == ScreenMode.Result)
            {
                consist.Place(metres);
                world.UpdateView(metres, Ultra, Run.Red);
            }
            PositionCamera(metres);
            railAudio.Mix(Run, Sound && Page == ScreenMode.Running, view == View.Cab);
        }

        void PositionCamera(float metres)
        {
            TrackPose pose = route.At(metres);
            if (Page == ScreenMode.Menu)
            {
                Vector3 position = new Vector3(-10 + .6f * Mathf.Sin(Time.time * .18f), 3.8f, 24);
                eye.transform.position = position;
                eye.transform.LookAt(new Vector3(8.7f, 2.45f, 5));
                return;
            }
            if (view == View.Cab)
            {
                float sway = .006f * Mathf.Clamp01(Run.Kmh / 55);
                var offset = new Vector3(.75f + sway * Mathf.Sin(metres * .43f),
                    3.59f + sway * Mathf.Cos(metres * .61f), 9.35f);
                var position = pose.Position + pose.Rotation * offset;
                cab.transform.SetPositionAndRotation(position, pose.Rotation);
                eye.transform.SetPositionAndRotation(position, pose.Rotation * Quaternion.Euler(8 + pitch, yaw, 0));
                cab.SetInstruments(Run.Kmh, Run.Power, Run.Brake, Run.Direction, Run.Limit,
                    Run.Emergency, Run.Remaining, Run.NextAspect, Run.Cylinder);
                return;
            }

            bool back = view == View.Chase;
            bool far = view == View.Panorama;
            float behind = back ? RollingStock.TrainLength - 14 : far ? 46 : 2;
            var target = route.At(metres - behind);
            Vector3 centre = target.Position + Vector3.up * 2.15f;
            float elevation = (far ? 29 : 14) + pitch;
            float bearing = (back ? 21 : far ? 110 : 146) + yaw;
            Quaternion angle = target.Rotation * Quaternion.Euler(elevation, bearing, 0);
            eye.transform.SetPositionAndRotation(centre - angle * Vector3.forward * (far ? 85 : 24), angle);
        }

        void OnDestroy()
        {
            Art.Dispose();
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
