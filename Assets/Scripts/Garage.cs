using System;
using UnityEngine;

namespace ApexMoto
{
    public enum BikeStyle
    {
        Cruiser,
        Sport,
        Naked,
        Superbike,
        Dirt,
        OffroadSUV,
        SportsCar,
        MonsterTruck
    }

    [Serializable]
    public struct BikeSpec
    {
        public string name;
        public BikeStyle style;
        public bool isFourWheeler;
        public float baseTopSpeedKmh;
        public float baseMotorTorque;
        public float baseHandling;
        public int unlockCost;
        public Color primaryColor;
        public Color frameColor;
    }

    /// <summary>
    /// Manages bikes/cars catalog, upgrades, realistic PBR materials, and procedural 3D meshes.
    /// </summary>
    public class Garage : MonoBehaviour
    {
        public static Garage Instance { get; private set; }

        public BikeSpec[] bikes = new BikeSpec[]
        {
            new BikeSpec { name = "APEX-600R", style = BikeStyle.Sport, isFourWheeler = false, baseTopSpeedKmh = 165f, baseMotorTorque = 1450f, baseHandling = 1.05f, unlockCost = 0, primaryColor = new Color(0.72f, 0.10f, 0.10f), frameColor = new Color(0.14f, 0.15f, 0.17f) },
            new BikeSpec { name = "VALKYRIE-900", style = BikeStyle.Naked, isFourWheeler = false, baseTopSpeedKmh = 195f, baseMotorTorque = 1800f, baseHandling = 1.18f, unlockCost = 1200, primaryColor = new Color(0.14f, 0.24f, 0.38f), frameColor = new Color(0.62f, 0.44f, 0.18f) },
            new BikeSpec { name = "TITAN-1000RR", style = BikeStyle.Superbike, isFourWheeler = false, baseTopSpeedKmh = 240f, baseMotorTorque = 2350f, baseHandling = 1.32f, unlockCost = 3000, primaryColor = new Color(0.12f, 0.13f, 0.15f), frameColor = new Color(0.78f, 0.28f, 0.08f) }
        };

        private static Shader _pbrShader;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public static Material MakePBR(Color color, float metallic, float smoothness, Color? emission = null, Texture2D tex = null, float tile = 1f)
        {
            if (_pbrShader == null)
            {
                _pbrShader = Shader.Find("ApexMoto/RealisticPBR");
                if (_pbrShader == null) _pbrShader = Resources.Load<Shader>("MotoPBR");
                if (_pbrShader == null) _pbrShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_pbrShader == null) _pbrShader = Shader.Find("Standard");
            }
            Material mat = new Material(_pbrShader);
            mat.SetColor("_Color", color);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetColor("_EmissionColor", emission ?? Color.black);
            if (tex != null)
            {
                mat.SetTexture("_MainTex", tex);
                mat.mainTextureScale = new Vector2(tile, tile);
            }
            return mat;
        }

        public BikeSpec GetBike(int index) => bikes[Mathf.Clamp(index, 0, bikes.Length - 1)];
        public float GetEffectiveTopSpeed(int index) => GetBike(index).baseTopSpeedKmh + SaveManager.GetUpgradeLevel(index) * 12f;
        public float GetEffectiveTorque(int index) => GetBike(index).baseMotorTorque + SaveManager.GetUpgradeLevel(index) * 180f;
        public float GetEffectiveHandling(int index) => GetBike(index).baseHandling + SaveManager.GetUpgradeLevel(index) * 0.07f;
        public int GetUpgradeCost(int index) => SaveManager.GetUpgradeLevel(index) >= 5 ? -1 : 350 + SaveManager.GetUpgradeLevel(index) * 350;

        public bool TrySelectOrUnlock(int index)
        {
            if (SaveManager.IsBikeUnlocked(index)) { SaveManager.SetSelectedBike(index); return true; }
            if (SaveManager.SpendCoins(GetBike(index).unlockCost)) { SaveManager.UnlockBike(index); SaveManager.SetSelectedBike(index); return true; }
            return false;
        }

        public bool TryUpgradeSelected()
        {
            int idx = SaveManager.GetSelectedBike();
            int cost = GetUpgradeCost(idx);
            if (cost < 0 || !SaveManager.SpendCoins(cost)) return false;
            SaveManager.IncrementUpgradeLevel(idx);
            return true;
        }

        public static void BuildVehicleVisuals(
            Transform visualRoot,
            BikeSpec spec,
            out Transform frontWheelVis,
            out Transform rearWheelVis,
            out Transform handlebarPivot,
            out Transform riderTorsoPivot)
        {
            foreach (Transform child in visualRoot) Destroy(child.gameObject);

            if (spec.isFourWheeler)
            {
                BuildCarVisuals(visualRoot, spec, out frontWheelVis, out rearWheelVis, out handlebarPivot, out riderTorsoPivot);
                return;
            }

            Material bodyPaint = MakePBR(spec.primaryColor, 0.58f, 0.88f);
            Material frameMat = MakePBR(spec.frameColor, 0.72f, 0.65f);
            Material chromeMat = MakePBR(new Color(0.86f, 0.88f, 0.92f), 0.96f, 0.94f);
            Material rubberMat = MakePBR(new Color(0.08f, 0.08f, 0.09f), 0f, 0.24f);
            Material leatherMat = MakePBR(new Color(0.11f, 0.11f, 0.13f), 0.05f, 0.38f);
            Material headlightMat = MakePBR(Color.white, 0.1f, 0.9f, new Color(1.4f, 1.35f, 1.15f));
            Material taillightMat = MakePBR(Color.red, 0.1f, 0.8f, new Color(1.2f, 0.08f, 0.08f));
            Material visorMat = MakePBR(new Color(0.06f, 0.08f, 0.12f), 0.4f, 0.95f);

            Part(visualRoot, "FrameSpine", PrimitiveType.Cube, new Vector3(0f, 0.66f, 0.02f), new Vector3(0.24f, 0.24f, 1.05f), frameMat, Vector3.zero);
            Part(visualRoot, "EngineBlock", PrimitiveType.Cube, new Vector3(0f, 0.44f, 0.06f), new Vector3(0.32f, 0.30f, 0.46f), chromeMat, Vector3.zero);
            Part(visualRoot, "FuelTank", PrimitiveType.Sphere, new Vector3(0f, 0.84f, 0.24f), new Vector3(0.34f, 0.28f, 0.54f), spec.style == BikeStyle.Cruiser ? chromeMat : bodyPaint, new Vector3(12f, 0f, 0f));
            Part(visualRoot, "Seat", PrimitiveType.Cube, new Vector3(0f, 0.76f, -0.26f), new Vector3(0.26f, 0.11f, 0.50f), leatherMat, new Vector3(-4f, 0f, 0f));
            Part(visualRoot, "TailCowl", PrimitiveType.Cube, new Vector3(0f, 0.78f, -0.62f), new Vector3(0.22f, 0.12f, 0.40f), bodyPaint, new Vector3(-14f, 0f, 0f));
            Part(visualRoot, "TailLight", PrimitiveType.Cube, new Vector3(0f, 0.80f, -0.82f), new Vector3(0.14f, 0.06f, 0.05f), taillightMat, Vector3.zero);

            if (spec.style == BikeStyle.Sport || spec.style == BikeStyle.Superbike)
            {
                Part(visualRoot, "FrontFairing", PrimitiveType.Cube, new Vector3(0f, 0.76f, 0.62f), new Vector3(0.34f, 0.34f, 0.44f), bodyPaint, new Vector3(24f, 0f, 0f));
                Part(visualRoot, "Windscreen", PrimitiveType.Cube, new Vector3(0f, 0.98f, 0.58f), new Vector3(0.28f, 0.24f, 0.03f), visorMat, new Vector3(-38f, 0f, 0f));
            }
            if (spec.style == BikeStyle.Dirt)
            {
                Part(visualRoot, "HighFender", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0.76f), new Vector3(0.18f, 0.05f, 0.42f), bodyPaint, new Vector3(-10f, 0f, 0f));
            }

            Part(visualRoot, "ExhaustL", PrimitiveType.Cylinder, new Vector3(-0.19f, 0.38f, -0.38f), new Vector3(0.075f, 0.38f, 0.075f), chromeMat, new Vector3(76f, 0f, 0f));
            Part(visualRoot, "ExhaustR", PrimitiveType.Cylinder, new Vector3(0.19f, 0.38f, -0.38f), new Vector3(0.075f, 0.38f, 0.075f), chromeMat, new Vector3(76f, 0f, 0f));

            rearWheelVis = BuildWheel(visualRoot, "RearWheelVis", new Vector3(0f, 0.34f, -0.74f), 0.34f, 0.16f, rubberMat, chromeMat);

            GameObject steerObj = new GameObject("HandlebarPivot");
            steerObj.transform.SetParent(visualRoot, false);
            steerObj.transform.localPosition = new Vector3(0f, 0.90f, 0.52f);
            handlebarPivot = steerObj.transform;

            Part(handlebarPivot, "ForkL", PrimitiveType.Cylinder, new Vector3(-0.11f, -0.26f, 0.10f), new Vector3(0.045f, 0.34f, 0.045f), chromeMat, new Vector3(-20f, 0f, 0f));
            Part(handlebarPivot, "ForkR", PrimitiveType.Cylinder, new Vector3(0.11f, -0.26f, 0.10f), new Vector3(0.045f, 0.34f, 0.045f), chromeMat, new Vector3(-20f, 0f, 0f));
            Part(handlebarPivot, "HandleBar", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, -0.02f), new Vector3(0.032f, 0.36f, 0.032f), frameMat, new Vector3(0f, 0f, 90f));
            Part(handlebarPivot, "Headlight", PrimitiveType.Sphere, new Vector3(0f, -0.10f, 0.19f), new Vector3(0.20f, 0.15f, 0.12f), headlightMat, Vector3.zero);
            Part(handlebarPivot, "MirrorL", PrimitiveType.Cube, new Vector3(-0.30f, 0.15f, 0.04f), new Vector3(0.11f, 0.06f, 0.025f), frameMat, Vector3.zero);
            Part(handlebarPivot, "MirrorR", PrimitiveType.Cube, new Vector3(0.30f, 0.15f, 0.04f), new Vector3(0.11f, 0.06f, 0.025f), frameMat, Vector3.zero);

            frontWheelVis = BuildWheel(handlebarPivot, "FrontWheelVis", new Vector3(0f, -0.56f, 0.22f), 0.34f, 0.13f, rubberMat, chromeMat);
            riderTorsoPivot = BuildRider(visualRoot, spec.primaryColor, leatherMat, visorMat, chromeMat);
        }

        private static void BuildCarVisuals(
            Transform visualRoot,
            BikeSpec spec,
            out Transform frontWheelVis,
            out Transform rearWheelVis,
            out Transform handlebarPivot,
            out Transform riderTorsoPivot)
        {
            Material paint = MakePBR(spec.primaryColor, 0.65f, 0.90f);
            Material dark = MakePBR(new Color(0.10f, 0.11f, 0.13f), 0.3f, 0.45f);
            Material chrome = MakePBR(new Color(0.84f, 0.86f, 0.90f), 0.95f, 0.92f);
            Material rubber = MakePBR(new Color(0.07f, 0.07f, 0.08f), 0f, 0.22f);
            Material glass = MakePBR(new Color(0.08f, 0.11f, 0.15f), 0.3f, 0.95f);
            Material head = MakePBR(Color.white, 0.1f, 0.9f, new Color(1.4f, 1.35f, 1.15f));
            Material tail = MakePBR(Color.red, 0.1f, 0.8f, new Color(1.2f, 0.08f, 0.08f));

            bool monster = spec.style == BikeStyle.MonsterTruck;
            bool suv = spec.style == BikeStyle.OffroadSUV;
            float liftY = monster ? 0.65f : 0.0f;
            float wheelR = monster ? 0.68f : (suv ? 0.44f : 0.36f);

            Part(visualRoot, "BodyLower", PrimitiveType.Cube, new Vector3(0f, 0.58f + liftY, 0f), new Vector3(1.94f, 0.58f, 4.15f), paint, Vector3.zero);
            if (suv || monster)
            {
                Part(visualRoot, "CabinBox", PrimitiveType.Cube, new Vector3(0f, 1.18f + liftY, -0.35f), new Vector3(1.82f, 0.72f, 2.35f), paint, Vector3.zero);
                Part(visualRoot, "Windshield", PrimitiveType.Cube, new Vector3(0f, 1.16f + liftY, 0.84f), new Vector3(1.66f, 0.56f, 0.08f), glass, new Vector3(-16f, 0f, 0f));
                Part(visualRoot, "SpareTire", PrimitiveType.Cylinder, new Vector3(0f, 0.88f + liftY, -2.14f), new Vector3(0.75f, 0.15f, 0.75f), rubber, new Vector3(90f, 0f, 0f));
                Part(visualRoot, "Bullbar", PrimitiveType.Cube, new Vector3(0f, 0.52f + liftY, 2.12f), new Vector3(1.88f, 0.28f, 0.18f), dark, Vector3.zero);
            }
            else
            {
                Part(visualRoot, "AeroCabin", PrimitiveType.Cube, new Vector3(0f, 0.98f, -0.20f), new Vector3(1.62f, 0.44f, 2.05f), glass, Vector3.zero);
                Part(visualRoot, "RearWing", PrimitiveType.Cube, new Vector3(0f, 1.06f, -1.92f), new Vector3(1.86f, 0.08f, 0.34f), dark, Vector3.zero);
            }

            Part(visualRoot, "Headlights", PrimitiveType.Cube, new Vector3(0f, 0.62f + liftY, 2.09f), new Vector3(1.56f, 0.14f, 0.06f), head, Vector3.zero);
            Part(visualRoot, "Taillights", PrimitiveType.Cube, new Vector3(0f, 0.62f + liftY, -2.09f), new Vector3(1.56f, 0.14f, 0.06f), tail, Vector3.zero);

            handlebarPivot = new GameObject("SteerPivot").transform;
            handlebarPivot.SetParent(visualRoot, false);
            frontWheelVis = BuildWheel(visualRoot, "FL", new Vector3(-0.98f, wheelR, 1.32f), wheelR, monster ? 0.42f : 0.24f, rubber, chrome);
            BuildWheel(visualRoot, "FR", new Vector3(0.98f, wheelR, 1.32f), wheelR, monster ? 0.42f : 0.24f, rubber, chrome);
            rearWheelVis = BuildWheel(visualRoot, "RL", new Vector3(-0.98f, wheelR, -1.32f), wheelR, monster ? 0.42f : 0.24f, rubber, chrome);
            BuildWheel(visualRoot, "RR", new Vector3(0.98f, wheelR, -1.32f), wheelR, monster ? 0.42f : 0.24f, rubber, chrome);

            riderTorsoPivot = new GameObject("DriverSeat").transform;
            riderTorsoPivot.SetParent(visualRoot, false);
        }

        private static Transform BuildWheel(Transform parent, string name, Vector3 localPos, float radius, float width, Material tireMat, Material rimMat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;
            Part(pivot.transform, "Tire", PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f), tireMat, new Vector3(0f, 0f, 90f));
            Part(pivot.transform, "AlloyRim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 1.32f, width * 0.54f, radius * 1.32f), rimMat, new Vector3(0f, 0f, 90f));
            return pivot.transform;
        }

        public static Transform BuildRider(Transform parent, Color accent, Material leatherMat, Material visorMat, Material chromeMat, bool wearHelmet = true)
        {
            Material jacketMat = MakePBR(new Color(0.14f, 0.15f, 0.18f), 0.1f, 0.42f);
            Material accentStrip = MakePBR(accent, 0.35f, 0.65f);
            Material helmetShell = MakePBR(new Color(0.88f, 0.90f, 0.92f), 0.3f, 0.88f);
            Material skinMat = MakePBR(new Color(0.55f, 0.35f, 0.24f), 0f, 0.45f);

            GameObject riderRoot = new GameObject("RiderPivot");
            riderRoot.transform.SetParent(parent, false);
            riderRoot.transform.localPosition = wearHelmet ? new Vector3(0f, 0.78f, -0.20f) : Vector3.zero;

            Part(riderRoot.transform, "RiderPelvis", PrimitiveType.Sphere, new Vector3(0f, wearHelmet ? 0.04f : 0.88f, 0f), new Vector3(0.32f, 0.20f, 0.24f), leatherMat, Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                if (wearHelmet)
                {
                    Part(riderRoot.transform, "Thigh" + s, PrimitiveType.Capsule, new Vector3(s * 0.16f, -0.06f, 0.18f), new Vector3(0.14f, 0.22f, 0.14f), leatherMat, new Vector3(68f, 0f, s * 10f));
                    Part(riderRoot.transform, "Shin" + s, PrimitiveType.Capsule, new Vector3(s * 0.18f, -0.26f, 0.14f), new Vector3(0.12f, 0.20f, 0.12f), leatherMat, new Vector3(-24f, 0f, 0f));
                    Part(riderRoot.transform, "Boot" + s, PrimitiveType.Cube, new Vector3(s * 0.18f, -0.40f, 0.18f), new Vector3(0.11f, 0.11f, 0.24f), chromeMat, Vector3.zero);
                }
                else
                {
                    Part(riderRoot.transform, "Leg" + s, PrimitiveType.Capsule, new Vector3(s * 0.12f, 0.45f, 0f), new Vector3(0.15f, 0.42f, 0.15f), leatherMat, Vector3.zero);
                    Part(riderRoot.transform, "Shoe" + s, PrimitiveType.Cube, new Vector3(s * 0.12f, 0.06f, 0.04f), new Vector3(0.12f, 0.11f, 0.24f), chromeMat, Vector3.zero);
                }
            }

            GameObject torso = new GameObject("RiderTorso");
            torso.transform.SetParent(riderRoot.transform, false);
            torso.transform.localPosition = new Vector3(0f, wearHelmet ? 0.10f : 0.94f, 0.02f);
            torso.transform.localRotation = Quaternion.Euler(wearHelmet ? 34f : 0f, 0f, 0f);

            Part(torso.transform, "Jacket", PrimitiveType.Capsule, new Vector3(0f, 0.26f, 0f), new Vector3(0.38f, 0.30f, 0.24f), jacketMat, Vector3.zero);
            Part(torso.transform, "JacketStripe", PrimitiveType.Cube, new Vector3(0f, 0.28f, -0.10f), new Vector3(0.14f, 0.34f, 0.06f), accentStrip, Vector3.zero);

            if (wearHelmet)
            {
                Part(torso.transform, "Helmet", PrimitiveType.Sphere, new Vector3(0f, 0.64f, 0.05f), new Vector3(0.28f, 0.30f, 0.32f), helmetShell, Vector3.zero);
                Part(torso.transform, "HelmetVisor", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0.18f), new Vector3(0.22f, 0.11f, 0.08f), visorMat, Vector3.zero);
            }
            else
            {
                Part(torso.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.64f, 0f), new Vector3(0.24f, 0.27f, 0.25f), skinMat, Vector3.zero);
                Part(torso.transform, "Hair", PrimitiveType.Sphere, new Vector3(0f, 0.72f, -0.02f), new Vector3(0.25f, 0.18f, 0.26f), leatherMat, Vector3.zero);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                if (wearHelmet)
                {
                    Part(torso.transform, "Arm" + s, PrimitiveType.Capsule, new Vector3(s * 0.22f, 0.36f, 0.24f), new Vector3(0.11f, 0.26f, 0.11f), jacketMat, new Vector3(56f, s * -12f, 0f));
                    Part(torso.transform, "Glove" + s, PrimitiveType.Sphere, new Vector3(s * 0.26f, 0.20f, 0.44f), new Vector3(0.09f, 0.09f, 0.10f), leatherMat, Vector3.zero);
                }
                else
                {
                    Part(torso.transform, "Arm" + s, PrimitiveType.Capsule, new Vector3(s * 0.24f, 0.24f, 0f), new Vector3(0.11f, 0.26f, 0.11f), jacketMat, Vector3.zero);
                }
            }

            return riderRoot.transform;
        }

        private static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 rotDeg)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(rotDeg);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }
    }
}