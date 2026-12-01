using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ApexMoto
{
    public class HoldPedalButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action<bool> OnHold;
        public void OnPointerDown(PointerEventData e) => OnHold?.Invoke(true);
        public void OnPointerUp(PointerEventData e) => OnHold?.Invoke(false);
        public void OnPointerExit(PointerEventData e) => OnHold?.Invoke(false);
    }

    public class SandboxJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public float maxRadius = 68f;
        public Vector2 Value { get; private set; }
        private RectTransform _bg;
        private void Awake() => _bg = GetComponent<RectTransform>();
        public void OnPointerDown(PointerEventData e) => OnDrag(e);
        public void OnDrag(PointerEventData e)
        {
            if (_bg == null || handle == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, e.position, e.pressEventCamera, out Vector2 loc))
            {
                Vector2 c = Vector2.ClampMagnitude(loc, maxRadius);
                handle.anchoredPosition = c;
                Value = c / maxRadius;
            }
        }
        public void OnPointerUp(PointerEventData e)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }

    public class SandboxLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private Vector2 _last;
        public void OnPointerDown(PointerEventData e) => _last = e.position;
        public void OnDrag(PointerEventData e)
        {
            Vector2 d = e.position - _last;
            _last = e.position;
            PlayerAvatar.Instance?.AddLookDelta(d);
        }
    }

    /// <summary>
    /// Open-World Sandbox HUD: Garage, Driving Pedals, On-Foot Joystick + Guns,
    /// Enter/Exit Vehicle button, and Interactive Smartphone Cheat/Vehicle Spawner.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private Font _font;
        private GameObject _garagePanel;
        private GameObject _hudPanel;
        private GameObject _drivingGroup;
        private GameObject _onFootGroup;
        private GameObject _phonePanel;
        private GameObject _pausePanel;
        private GameObject _summaryPanel;

        private Text _garageCoinsText;
        private Text _bikeNameText;
        private Text _bikeStatsText;
        private Text _unlockBtnText;
        private Text _upgradeBtnText;
        private Text _bestRecordsText;

        private Text _speedText;
        private Text _coinsHudText;
        private Text _modeHudText;
        private Text _tiltBtnText;
        private Text _vehicleToggleText;
        private Button _vehicleToggleBtn;
        private Text _weaponBtnText;
        private Text _phoneDisplayText;
        private Text _toastText;
        private SandboxJoystick _joystick;
        private RectTransform _mapPlayerDot;
        private RectTransform _mapTargetDot;
        private Text _summaryText;

        private string _dialBuffer = "";
        private float _toastTimer;
        private int _browsingBike;

        private void Awake()
        {
            Instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);

            if (EventSystem.current == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            BuildCanvas();
            RefreshGarageUI();
            ShowGarage();
        }

        private void BuildCanvas()
        {
            GameObject cgo = new GameObject("ApexMotoCanvas");
            cgo.transform.SetParent(transform, false);
            Canvas canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            BuildGaragePanel(cgo.transform);
            BuildHudPanel(cgo.transform);
            BuildPhonePanel(cgo.transform);
            BuildPausePanel(cgo.transform);
            BuildSummaryPanel(cgo.transform);
        }

        private void BuildGaragePanel(Transform root)
        {
            _garagePanel = Panel("GaragePanel", root, new Color(0.04f, 0.05f, 0.08f, 0.48f));
            Text title = MakeText("Title", _garagePanel.transform, "APEX MOTO 3D", 72, new Color(0.95f, 0.78f, 0.20f), TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -85), new Vector2(680, 90));

            _garageCoinsText = MakeText("Coins", _garagePanel.transform, "COINS: 500", 34, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleRight);
            SetRect(_garageCoinsText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -80), new Vector2(400, 60));

            _bestRecordsText = MakeText("Records", _garagePanel.transform, "", 24, new Color(0.8f, 0.9f, 1f), TextAnchor.MiddleRight);
            SetRect(_bestRecordsText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-80, -135), new Vector2(520, 44));

            GameObject card = Panel("BikeCard", _garagePanel.transform, new Color(0.06f, 0.08f, 0.12f, 0.84f));
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(310, 10), new Vector2(520, 520));

            _bikeNameText = MakeText("BikeName", card.transform, "APEX-600R", 38, Color.white, TextAnchor.MiddleCenter);
            SetRect(_bikeNameText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -55), new Vector2(460, 60));

            _bikeStatsText = MakeText("BikeStats", card.transform, "", 26, new Color(0.84f, 0.90f, 0.98f), TextAnchor.UpperLeft);
            SetRect(_bikeStatsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(440, 210));

            MakeBtn("Prev", card.transform, "<", 34, new Color(0.18f, 0.22f, 0.30f), () => CycleBike(-1), new Vector2(0, 1), new Vector2(55, -55), new Vector2(72, 64));
            MakeBtn("Next", card.transform, ">", 34, new Color(0.18f, 0.22f, 0.30f), () => CycleBike(1), new Vector2(1, 1), new Vector2(-55, -55), new Vector2(72, 64));

            Button unlockBtn = MakeBtn("UnlockBtn", card.transform, "SELECT", 26, new Color(0.16f, 0.62f, 0.32f), () =>
            {
                Garage.Instance?.TrySelectOrUnlock(_browsingBike);
                BikeController.Instance?.ApplySelectedBikeFromGarage();
                RefreshGarageUI();
            }, new Vector2(0.5f, 0), new Vector2(-115, 70), new Vector2(215, 72));
            _unlockBtnText = unlockBtn.GetComponentInChildren<Text>();

            Button upgBtn = MakeBtn("UpgradeBtn", card.transform, "UPGRADE", 24, new Color(0.18f, 0.45f, 0.78f), () =>
            {
                if (Garage.Instance != null && Garage.Instance.TryUpgradeSelected())
                {
                    BikeController.Instance?.ApplySelectedBikeFromGarage();
                    RefreshGarageUI();
                }
            }, new Vector2(0.5f, 0), new Vector2(115, 70), new Vector2(215, 72));
            _upgradeBtnText = upgBtn.GetComponentInChildren<Text>();

            MakeBtn("FreeRideBtn", _garagePanel.transform, "OPEN WORLD SANDBOX", 28, new Color(0.16f, 0.56f, 0.28f), () => StartGameMode(GameMode.FreeRide), new Vector2(1, 0), new Vector2(-240, 310), new Vector2(400, 90));
            MakeBtn("DeliveryBtn", _garagePanel.transform, "DELIVERY MISSION", 28, new Color(0.86f, 0.48f, 0.10f), () => StartGameMode(GameMode.DeliveryMission), new Vector2(1, 0), new Vector2(-240, 200), new Vector2(400, 90));
            MakeBtn("StuntBtn", _garagePanel.transform, "STUNT MODE", 30, new Color(0.68f, 0.20f, 0.22f), () => StartGameMode(GameMode.StuntMode), new Vector2(1, 0), new Vector2(-240, 90), new Vector2(400, 90));
        }

        private void CycleBike(int dir)
        {
            _browsingBike = (_browsingBike + dir + 3) % 3;
            if (Garage.Instance != null && BikeController.Instance != null)
            {
                if (SaveManager.IsBikeUnlocked(_browsingBike)) SaveManager.SetSelectedBike(_browsingBike);
                BikeController.Instance.ConfigureVehicle(Garage.Instance.GetBike(_browsingBike), 180f, 1600f, 1.1f);
            }
            RefreshGarageUI();
        }

        private void RefreshGarageUI()
        {
            if (Garage.Instance == null) return;
            _garageCoinsText.text = $"COINS: {SaveManager.GetCoins()}";
            _bestRecordsText.text = $"BEST STUNT: {SaveManager.GetBestStuntScore()}  |  BEST DELIVERIES: {SaveManager.GetBestDeliveries()}";

            BikeSpec s = Garage.Instance.GetBike(_browsingBike);
            int lvl = SaveManager.GetUpgradeLevel(_browsingBike);
            _bikeNameText.text = $"{s.name} ({s.style})";
            _bikeStatsText.text = $"TOP SPEED: {Garage.Instance.GetEffectiveTopSpeed(_browsingBike):0} KM/H\nACCELERATION: {Garage.Instance.GetEffectiveTorque(_browsingBike):0}\nHANDLING: {Garage.Instance.GetEffectiveHandling(_browsingBike):0.00}x\nUPGRADE TIER: {lvl} / 5";

            bool unlocked = SaveManager.IsBikeUnlocked(_browsingBike);
            bool selected = SaveManager.GetSelectedBike() == _browsingBike;
            _unlockBtnText.text = selected ? "EQUIPPED" : (unlocked ? "SELECT" : $"BUY ({s.unlockCost})");
            int upgCost = Garage.Instance.GetUpgradeCost(_browsingBike);
            _upgradeBtnText.text = !unlocked ? "LOCKED" : (upgCost < 0 ? "MAXED" : $"UPGRADE ({upgCost})");
        }

        private void BuildHudPanel(Transform root)
        {
            _hudPanel = Panel("HudPanel", root, Color.clear);

            // Minimap
            GameObject map = Panel("Minimap", _hudPanel.transform, new Color(0.08f, 0.12f, 0.16f, 0.85f));
            RectTransform mrt = map.GetComponent<RectTransform>();
            SetRect(mrt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(130, -130), new Vector2(200, 200));

            _mapPlayerDot = Panel("PlayerDot", mrt, new Color(1f, 0.82f, 0.15f)).GetComponent<RectTransform>();
            _mapPlayerDot.sizeDelta = new Vector2(14, 14);
            _mapTargetDot = Panel("TargetDot", mrt, new Color(0.15f, 0.95f, 0.4f)).GetComponent<RectTransform>();
            _mapTargetDot.sizeDelta = new Vector2(14, 14);
            _mapTargetDot.gameObject.SetActive(false);

            _modeHudText = MakeText("ModeHud", _hudPanel.transform, "", 30, Color.white, TextAnchor.MiddleCenter);
            SetRect(_modeHudText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -55), new Vector2(720, 60));

            _toastText = MakeText("Toast", _hudPanel.transform, "", 32, new Color(0.25f, 0.95f, 0.55f), TextAnchor.MiddleCenter);
            SetRect(_toastText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(720, 50));

            _coinsHudText = MakeText("CoinsHud", _hudPanel.transform, "COINS: 0", 28, new Color(1f, 0.85f, 0.2f), TextAnchor.MiddleRight);
            SetRect(_coinsHudText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-280, -55), new Vector2(280, 50));

            // Phone Button (Open Cheat / Vehicle Spawner)
            MakeBtn("PhoneBtn", _hudPanel.transform, "PHONE", 22, new Color(0.14f, 0.48f, 0.86f), () =>
            {
                _phonePanel.SetActive(!_phonePanel.activeSelf);
                MotoAudioSynth.Instance?.PlayBeep();
            }, new Vector2(1, 1), new Vector2(-190, -125), new Vector2(135, 60));

            // Tilt Toggle
            Button tiltBtn = MakeBtn("TiltBtn", _hudPanel.transform, "TILT: OFF", 19, new Color(0.18f, 0.22f, 0.28f), () =>
            {
                SaveManager.SetTiltEnabled(!SaveManager.IsTiltEnabled());
                _tiltBtnText.text = SaveManager.IsTiltEnabled() ? "TILT: ON" : "TILT: OFF";
            }, new Vector2(1, 1), new Vector2(-340, -125), new Vector2(140, 60));
            _tiltBtnText = tiltBtn.GetComponentInChildren<Text>();
            _tiltBtnText.text = SaveManager.IsTiltEnabled() ? "TILT: ON" : "TILT: OFF";

            // Pause Button
            MakeBtn("PauseBtn", _hudPanel.transform, "||", 28, new Color(0.18f, 0.20f, 0.24f), TogglePause, new Vector2(1, 1), new Vector2(-70, -65), new Vector2(76, 76));

            // Mount / Exit Vehicle Button
            _vehicleToggleBtn = MakeBtn("VehicleToggleBtn", _hudPanel.transform, "EXIT", 24, new Color(0.90f, 0.52f, 0.12f), () =>
            {
                if (PlayerAvatar.Instance == null) return;
                if (PlayerAvatar.Instance.IsOnFoot && PlayerAvatar.Instance.NearbyVehicle != null)
                    PlayerAvatar.Instance.MountVehicle(PlayerAvatar.Instance.NearbyVehicle);
                else if (!PlayerAvatar.Instance.IsOnFoot)
                    PlayerAvatar.Instance.ExitCurrentVehicle();
            }, new Vector2(0.5f, 0), new Vector2(0, 195), new Vector2(210, 64));
            _vehicleToggleText = _vehicleToggleBtn.GetComponentInChildren<Text>();

            // Driving Group
            _drivingGroup = Panel("DrivingGroup", _hudPanel.transform, Color.clear);
            _speedText = MakeText("SpeedText", _drivingGroup.transform, "0 KM/H", 52, new Color(0.95f, 0.86f, 0.25f), TextAnchor.MiddleCenter);
            SetRect(_speedText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(360, 80));

            MakePedal("LeanLeft", _drivingGroup.transform, "◄", new Vector2(0, 0), new Vector2(115, 130), new Vector2(160, 150), new Color(0.16f, 0.22f, 0.30f, 0.88f), h => BikeController.Instance?.SetTouchLeanLeft(h));
            MakePedal("LeanRight", _drivingGroup.transform, "►", new Vector2(0, 0), new Vector2(300, 130), new Vector2(160, 150), new Color(0.16f, 0.22f, 0.30f, 0.88f), h => BikeController.Instance?.SetTouchLeanRight(h));
            MakePedal("BrakePedal", _drivingGroup.transform, "BRAKE", new Vector2(1, 0), new Vector2(-300, 130), new Vector2(160, 150), new Color(0.75f, 0.16f, 0.16f, 0.90f), h => BikeController.Instance?.SetTouchBrake(h));
            MakePedal("GasPedal", _drivingGroup.transform, "GAS", new Vector2(1, 0), new Vector2(-115, 150), new Vector2(170, 195), new Color(0.14f, 0.65f, 0.28f, 0.92f), h => BikeController.Instance?.SetTouchGas(h));

            // On-Foot Group
            _onFootGroup = Panel("OnFootGroup", _hudPanel.transform, Color.clear);
            GameObject look = Panel("LookPad", _onFootGroup.transform, new Color(0, 0, 0, 0));
            SetRect(look.GetComponent<RectTransform>(), new Vector2(0.38f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, true);
            look.AddComponent<SandboxLookPad>();

            GameObject joyBg = Panel("JoyBg", _onFootGroup.transform, new Color(1, 1, 1, 0.16f));
            SetRect(joyBg.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(180, 175), new Vector2(200, 200));
            GameObject knob = Panel("Knob", joyBg.transform, new Color(1, 0.75f, 0.2f, 0.88f));
            knob.GetComponent<Image>().raycastTarget = false;
            SetRect(knob.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82, 82));
            _joystick = joyBg.AddComponent<SandboxJoystick>();
            _joystick.handle = knob.GetComponent<RectTransform>();

            MakeBtn("ShootBtn", _onFootGroup.transform, "SHOOT", 28, new Color(0.85f, 0.22f, 0.16f), () => PlayerAvatar.Instance?.FireWeapon(), new Vector2(1, 0), new Vector2(-160, 185), new Vector2(165, 165));
            MakeBtn("JumpBtn", _onFootGroup.transform, "JUMP", 22, new Color(0.20f, 0.24f, 0.30f), () => PlayerAvatar.Instance?.TriggerJump(), new Vector2(1, 0), new Vector2(-335, 155), new Vector2(120, 110));
            Button wBtn = MakeBtn("WeaponBtn", _onFootGroup.transform, "GUN: RIFLE", 20, new Color(0.18f, 0.34f, 0.58f), () =>
            {
                PlayerAvatar.Instance?.CycleWeapon();
                if (PlayerAvatar.Instance != null) _weaponBtnText.text = "GUN: " + PlayerAvatar.Instance.CurrentWeapon.ToString().ToUpper();
            }, new Vector2(1, 0), new Vector2(-180, 345), new Vector2(190, 66));
            _weaponBtnText = wBtn.GetComponentInChildren<Text>();
            _onFootGroup.SetActive(false);
        }

        private void BuildPhonePanel(Transform root)
        {
            _phonePanel = Panel("PhonePanel", root, new Color(0.06f, 0.08f, 0.12f, 0.94f));
            SetRect(_phonePanel.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-240, 0), new Vector2(400, 620));

            _phoneDisplayText = MakeText("Display", _phonePanel.transform, "DIAL CODE...", 30, new Color(0.35f, 0.95f, 0.65f), TextAnchor.MiddleCenter);
            SetRect(_phoneDisplayText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -45), new Vector2(360, 60));

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "CALL" };
            for (int i = 0; i < keys.Length; i++)
            {
                int row = i / 3;
                int col = i % 3;
                string k = keys[i];
                Color c = k == "CALL" ? new Color(0.16f, 0.65f, 0.28f) : (k == "CLR" ? new Color(0.65f, 0.20f, 0.20f) : new Color(0.18f, 0.22f, 0.30f));
                MakeBtn("Key_" + k, _phonePanel.transform, k, 24, c, () => OnPhoneKey(k),
                    new Vector2(0.5f, 1), new Vector2((col - 1) * 115, -125 - row * 72), new Vector2(105, 62));
            }

            // Quick Cheat Buttons
            string[,] quick = { { "1111", "CRUISER" }, { "2222", "SUPERBIKE" }, { "4444", "4x4 SUV" }, { "5555", "SUPERCAR" }, { "6666", "MONSTER" }, { "8888", "DAY/NIGHT" } };
            for (int i = 0; i < 6; i++)
            {
                string code = quick[i, 0];
                string lbl = quick[i, 1];
                int r = i / 2;
                int cl = i % 2;
                MakeBtn("Q_" + code, _phonePanel.transform, $"{code} {lbl}", 18, new Color(0.14f, 0.28f, 0.44f), () => DialAndExecute(code),
                    new Vector2(0.5f, 0), new Vector2((cl == 0 ? -92 : 92), 165 - r * 54), new Vector2(174, 46));
            }

            MakeBtn("ClosePhone", _phonePanel.transform, "CLOSE", 22, new Color(0.28f, 0.18f, 0.18f), () => _phonePanel.SetActive(false),
                new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(220, 42));

            _phonePanel.SetActive(false);
        }

        private void OnPhoneKey(string k)
        {
            MotoAudioSynth.Instance?.PlayBeep();
            if (k == "CLR") { _dialBuffer = ""; _phoneDisplayText.text = "DIAL CODE..."; return; }
            if (k == "CALL") { DialAndExecute(_dialBuffer); _dialBuffer = ""; return; }
            if (_dialBuffer.Length < 4) _dialBuffer += k;
            _phoneDisplayText.text = _dialBuffer;
        }

        private void DialAndExecute(string code)
        {
            string result = VehicleSpawner.ExecuteCheatCode(code);
            _phoneDisplayText.text = result;
            _toastText.text = result;
            _toastTimer = 2.5f;
            _phonePanel.SetActive(false);
        }

        private void BuildPausePanel(Transform root)
        {
            _pausePanel = Panel("PausePanel", root, new Color(0, 0, 0, 0.78f));
            Text t = MakeText("PausedTitle", _pausePanel.transform, "PAUSED", 64, Color.white, TextAnchor.MiddleCenter);
            SetRect(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(400, 90));

            MakeBtn("Resume", _pausePanel.transform, "RESUME", 30, new Color(0.16f, 0.60f, 0.28f), TogglePause, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(320, 80));
            MakeBtn("ToGarage", _pausePanel.transform, "GARAGE", 30, new Color(0.24f, 0.42f, 0.72f), () => { _pausePanel.SetActive(false); MissionManager.Instance?.ReturnToGarage(); ShowGarage(); }, new Vector2(0.5f, 0.5f), new Vector2(0, -100), new Vector2(320, 80));
            _pausePanel.SetActive(false);
        }

        private void BuildSummaryPanel(Transform root)
        {
            _summaryPanel = Panel("SummaryPanel", root, new Color(0, 0, 0, 0.84f));
            _summaryText = MakeText("Summary", _summaryPanel.transform, "", 42, Color.white, TextAnchor.MiddleCenter);
            SetRect(_summaryText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(720, 220));
            MakeBtn("OkGarage", _summaryPanel.transform, "BACK TO GARAGE", 30, new Color(0.90f, 0.52f, 0.12f), () => { _summaryPanel.SetActive(false); MissionManager.Instance?.ReturnToGarage(); ShowGarage(); }, new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(360, 85));
            _summaryPanel.SetActive(false);
        }

        private void StartGameMode(GameMode mode)
        {
            _garagePanel.SetActive(false);
            _hudPanel.SetActive(true);
            _pausePanel.SetActive(false);
            _summaryPanel.SetActive(false);
            MissionManager.Instance?.StartMode(mode);
        }

        public void ShowGarage()
        {
            _browsingBike = SaveManager.GetSelectedBike();
            RefreshGarageUI();
            _garagePanel.SetActive(true);
            _hudPanel.SetActive(false);
            _phonePanel.SetActive(false);
            _pausePanel.SetActive(false);
            _summaryPanel.SetActive(false);
        }

        public void ShowModeCompletePopup()
        {
            if (MissionManager.Instance == null) return;
            MissionManager m = MissionManager.Instance;
            _summaryText.text = m.CurrentMode == GameMode.StuntMode
                ? $"STUNT RUN COMPLETE!\nSTUNT SCORE: {m.StuntScore}\nCOINS EARNED: +{m.SessionCoins}"
                : $"DELIVERY SHIFT COMPLETE!\nDELIVERIES: {m.DeliveriesCompleted}\nCOINS EARNED: +{m.SessionCoins}";
            _summaryPanel.SetActive(true);
        }

        private void TogglePause()
        {
            bool next = !_pausePanel.activeSelf;
            _pausePanel.SetActive(next);
            Time.timeScale = next ? 0f : 1f;
        }

        private void Update()
        {
            if (!_hudPanel.activeSelf || MissionManager.Instance == null) return;

            bool onFoot = PlayerAvatar.Instance != null && PlayerAvatar.Instance.IsOnFoot;
            _drivingGroup.SetActive(!onFoot);
            _onFootGroup.SetActive(onFoot);

            if (onFoot && _joystick != null && PlayerAvatar.Instance != null)
                PlayerAvatar.Instance.SetMoveInput(_joystick.Value);

            if (_vehicleToggleBtn != null && PlayerAvatar.Instance != null)
            {
                bool show = !onFoot || PlayerAvatar.Instance.NearbyVehicle != null;
                _vehicleToggleBtn.gameObject.SetActive(show);
                _vehicleToggleText.text = onFoot ? "RIDE / DRIVE" : "GET OFF";
            }

            MissionManager m = MissionManager.Instance;
            BikeController b = BikeController.Instance;
            if (!onFoot && b != null) _speedText.text = $"{Mathf.RoundToInt(b.CurrentSpeedKmh)} KM/H";
            _coinsHudText.text = $"COINS: {SaveManager.GetCoins()}";

            if (m.CurrentMode == GameMode.DeliveryMission) _modeHudText.text = $"DELIVERY ({m.DeliveriesCompleted})  |  TIME: {Mathf.CeilToInt(m.TimeRemaining)}s";
            else if (m.CurrentMode == GameMode.StuntMode) _modeHudText.text = $"STUNT SCORE: {m.StuntScore}  |  TIME: {Mathf.CeilToInt(m.TimeRemaining)}s";
            else _modeHudText.text = "OPEN WORLD  |  TAP PHONE FOR CHEAT CODES";

            Transform actor = onFoot ? PlayerAvatar.Instance.transform : (b != null ? b.transform : null);
            if (actor != null)
            {
                float scale = 200f / 420f;
                _mapPlayerDot.anchoredPosition = new Vector2(actor.position.x * scale, actor.position.z * scale);
                _mapTargetDot.gameObject.SetActive(m.HasDeliveryTarget);
                if (m.HasDeliveryTarget)
                    _mapTargetDot.anchoredPosition = new Vector2(m.ActiveDeliveryTarget.x * scale, m.ActiveDeliveryTarget.z * scale);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) _toastText.text = "";
            }
        }

        private GameObject Panel(string name, Transform parent, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = col;
            SetRect(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return go;
        }

        private Text MakeText(string name, Transform parent, string str, int size, Color col, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = _font; t.text = str; t.fontSize = size; t.fontStyle = FontStyle.Bold; t.color = col; t.alignment = align;
            return t;
        }

        private Button MakeBtn(string name, Transform parent, string label, int size, Color bg, UnityEngine.Events.UnityAction onClick, Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = bg;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            SetRect(go.GetComponent<RectTransform>(), anchor, anchor, pos, sizeDelta);
            Text t = MakeText("Label", go.transform, label, size, Color.white, TextAnchor.MiddleCenter);
            SetRect(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return btn;
        }

        private void MakePedal(string name, Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, System.Action<bool> onHold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Image>().color = bg;
            go.AddComponent<HoldPedalButton>().OnHold = onHold;
            SetRect(go.GetComponent<RectTransform>(), anchor, anchor, pos, size);
            Text t = MakeText("Label", go.transform, label, 28, Color.white, TextAnchor.MiddleCenter);
            t.raycastTarget = false;
            SetRect(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
        }

        private void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, bool stretch = false)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
            if (stretch) { rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }
        }
    }
}