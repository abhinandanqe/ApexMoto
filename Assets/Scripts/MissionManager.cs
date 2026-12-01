using System.Collections.Generic;
using UnityEngine;

namespace ApexMoto
{
    public enum GameMode
    {
        FreeRide,
        DeliveryMission,
        StuntMode
    }

    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public GameMode CurrentMode { get; private set; }
        public bool IsPlaying { get; private set; }
        public float TimeRemaining { get; private set; }
        public int StuntScore { get; private set; }
        public int DeliveriesCompleted { get; private set; }
        public int SessionCoins { get; private set; }
        public Vector3 ActiveDeliveryTarget { get; private set; }
        public bool HasDeliveryTarget => CurrentMode == GameMode.DeliveryMission && IsPlaying;

        private ObjectPool _pool;
        private readonly List<GameObject> _activeCoins = new List<GameObject>();
        private readonly List<GameObject> _activeCars = new List<GameObject>();
        private GameObject _deliveryBeacon;
        private int _deliveryIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (MotoAudioSynth.Instance == null) gameObject.AddComponent<MotoAudioSynth>();
            if (Garage.Instance == null) gameObject.AddComponent<Garage>();
            if (WorldMapBuilder.Instance == null) gameObject.AddComponent<WorldMapBuilder>();

            _pool = gameObject.AddComponent<ObjectPool>();
            _pool.Prewarm("Coin", CreateCoinObject, 16);
            _pool.Prewarm("Car", CreateRandomTrafficCar, 10);
            CreateDeliveryBeacon();

            if (FindFirstObjectByType<BikeController>() == null)
            {
                GameObject bikeGo = new GameObject("PlayerBike");
                bikeGo.transform.position = new Vector3(0f, 0.4f, 0f);
                BikeController starter = bikeGo.AddComponent<BikeController>();
                starter.ApplySelectedBikeFromGarage();
            }

            if (FindFirstObjectByType<PlayerAvatar>() == null)
            {
                GameObject avatarGo = new GameObject("PlayerAvatar");
                avatarGo.AddComponent<PlayerAvatar>();
            }

            if (Camera.main != null && Camera.main.GetComponent<CameraFollow>() == null)
                Camera.main.gameObject.AddComponent<CameraFollow>();

            if (FindFirstObjectByType<UIManager>() == null)
                gameObject.AddComponent<UIManager>();
        }

        public void StartMode(GameMode mode)
        {
            CurrentMode = mode;
            IsPlaying = true;
            StuntScore = 0;
            DeliveriesCompleted = 0;
            SessionCoins = 0;

            if (BikeController.Instance != null)
            {
                BikeController.Instance.ApplySelectedBikeFromGarage();
                BikeController.Instance.TeleportTo(new Vector3(0f, 0.35f, 0f), Quaternion.identity);
            }
            if (PlayerAvatar.Instance != null)
                PlayerAvatar.Instance.MountVehicle(BikeController.Instance);

            // Park a bonus 4x4 SUV near the Player Villa driveway for open-world sandbox fun
            if (BikeController.AllVehicles.Count < 2)
            {
                BikeController.SpawnCustomVehicle(new BikeSpec
                {
                    name = "TERRA-4X4", style = BikeStyle.OffroadSUV, isFourWheeler = true,
                    baseTopSpeedKmh = 165f, baseMotorTorque = 3600f, baseHandling = 1.05f,
                    primaryColor = new Color(0.14f, 0.16f, 0.18f), frameColor = Color.black
                }, new Vector3(-14f, 0.5f, -15f), Quaternion.Euler(0f, 35f, 0f));
            }

            CameraFollow.Instance?.SetGarageMode(false);
            SpawnPooledCoins();
            SpawnPooledTraffic();

            if (mode == GameMode.DeliveryMission) { TimeRemaining = 45f; PickNextDeliveryTarget(); }
            else if (mode == GameMode.StuntMode) { TimeRemaining = 90f; _deliveryBeacon.SetActive(false); }
            else { TimeRemaining = 0f; _deliveryBeacon.SetActive(false); }

            Time.timeScale = 1f;
        }

        public void ReturnToGarage()
        {
            IsPlaying = false;
            Time.timeScale = 1f;
            if (PlayerAvatar.Instance != null) PlayerAvatar.Instance.SetOnFoot(false);
            if (BikeController.Instance != null)
            {
                BikeController.Instance.SetControlsActive(false);
                BikeController.Instance.TeleportTo(new Vector3(0f, 0.35f, 0f), Quaternion.identity);
                CameraFollow.Instance?.SetTarget(BikeController.Instance.transform);
            }
            CameraFollow.Instance?.SetGarageMode(true);
            MotoAudioSynth.Instance?.UpdateEngine(0f, 0f, false);
            _deliveryBeacon.SetActive(false);
        }

        public void AddStuntPoints(int pts)
        {
            if (IsPlaying && CurrentMode == GameMode.StuntMode) StuntScore += pts;
        }

        private void Update()
        {
            if (!IsPlaying) return;

            Transform actor = (PlayerAvatar.Instance != null && PlayerAvatar.Instance.IsOnFoot)
                ? PlayerAvatar.Instance.transform
                : (BikeController.Instance != null ? BikeController.Instance.transform : null);
            if (actor == null) return;

            Vector3 playerPos = actor.position;

            for (int i = _activeCoins.Count - 1; i >= 0; i--)
            {
                GameObject c = _activeCoins[i];
                if (!c.activeSelf) continue;
                c.transform.Rotate(0f, 140f * Time.deltaTime, 0f, Space.World);
                if ((c.transform.position - playerPos).sqrMagnitude < 5.5f)
                {
                    SaveManager.AddCoins(25);
                    SessionCoins += 25;
                    MotoAudioSynth.Instance?.PlayCoin();
                    _pool.Despawn("Coin", c);
                    _activeCoins.RemoveAt(i);
                }
            }
            if (_activeCoins.Count < 4) SpawnPooledCoins();

            if (CurrentMode == GameMode.DeliveryMission)
            {
                TimeRemaining -= Time.deltaTime;
                if ((ActiveDeliveryTarget - playerPos).sqrMagnitude < 32f)
                {
                    DeliveriesCompleted++;
                    SaveManager.AddCoins(200);
                    SessionCoins += 200;
                    TimeRemaining += 25f;
                    MotoAudioSynth.Instance?.PlayMissionSuccess();
                    PickNextDeliveryTarget();
                }
                if (TimeRemaining <= 0f) FinishTimedMode();
            }
            else if (CurrentMode == GameMode.StuntMode)
            {
                TimeRemaining -= Time.deltaTime;
                if (TimeRemaining <= 0f) FinishTimedMode();
            }
        }

        private void FinishTimedMode()
        {
            IsPlaying = false;
            BikeController.Instance?.SetControlsActive(false);
            if (CurrentMode == GameMode.StuntMode)
            {
                int coinReward = Mathf.RoundToInt(StuntScore * 0.25f);
                SaveManager.AddCoins(coinReward);
                SessionCoins += coinReward;
                SaveManager.TryUpdateBestStuntScore(StuntScore);
            }
            else if (CurrentMode == GameMode.DeliveryMission)
            {
                SaveManager.TryUpdateBestDeliveries(DeliveriesCompleted);
            }
            UIManager.Instance?.ShowModeCompletePopup();
        }

        private void PickNextDeliveryTarget()
        {
            if (WorldMapBuilder.Instance == null) return;
            Vector3[] pts = WorldMapBuilder.Instance.DeliveryPoints;
            _deliveryIndex = (_deliveryIndex + 1) % pts.Length;
            ActiveDeliveryTarget = pts[_deliveryIndex];
            _deliveryBeacon.transform.position = ActiveDeliveryTarget;
            _deliveryBeacon.SetActive(true);
        }

        private void SpawnPooledCoins()
        {
            if (WorldMapBuilder.Instance == null) return;
            foreach (GameObject old in _activeCoins) _pool.Despawn("Coin", old);
            _activeCoins.Clear();
            foreach (Vector3 p in WorldMapBuilder.Instance.CoinPathPoints)
                _activeCoins.Add(_pool.Spawn("Coin", CreateCoinObject, p, Quaternion.identity));
        }

        private void SpawnPooledTraffic()
        {
            if (WorldMapBuilder.Instance == null) return;
            foreach (GameObject old in _activeCars) _pool.Despawn("Car", old);
            _activeCars.Clear();
            Vector3[] wps = WorldMapBuilder.Instance.HighwayWaypoints;
            for (int i = 0; i < wps.Length; i++)
            {
                GameObject car = _pool.Spawn("Car", CreateRandomTrafficCar, wps[i], Quaternion.identity);
                car.GetComponent<TrafficAI>().InitRoute(wps, (i + 1) % wps.Length, i % 2 == 0 ? 4.2f : -4.2f);
                _activeCars.Add(car);
            }
        }

        private GameObject CreateCoinObject()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.name = "CoinPickup";
            go.transform.localScale = new Vector3(1.1f, 0.14f, 1.1f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.GetComponent<Renderer>().sharedMaterial = Garage.MakePBR(new Color(1f, 0.82f, 0.12f), 0.9f, 0.92f, new Color(0.35f, 0.25f, 0.02f));
            return go;
        }

        private GameObject CreateRandomTrafficCar()
        {
            Color[] colors = { new Color(0.75f, 0.78f, 0.82f), new Color(0.16f, 0.20f, 0.28f), new Color(0.62f, 0.16f, 0.16f), new Color(0.22f, 0.34f, 0.26f) };
            return TrafficAI.CreateCarModel(colors[Random.Range(0, colors.Length)]);
        }

        private void CreateDeliveryBeacon()
        {
            _deliveryBeacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(_deliveryBeacon.GetComponent<Collider>());
            _deliveryBeacon.name = "DeliveryZoneBeacon";
            _deliveryBeacon.transform.localScale = new Vector3(5.5f, 14f, 5.5f);
            _deliveryBeacon.GetComponent<Renderer>().sharedMaterial = Garage.MakePBR(new Color(0.12f, 0.92f, 0.38f), 0f, 0.5f, new Color(0.1f, 0.85f, 0.3f));
            _deliveryBeacon.SetActive(false);
        }
    }
}