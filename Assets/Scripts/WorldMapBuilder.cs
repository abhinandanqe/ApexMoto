using UnityEngine;

namespace ApexMoto
{
    /// <summary>
    /// Open-World Map: Player's Villa House, City Skyscrapers, Highway Loop, Airport Runway,
    /// Mega Stunt Park, Asphalt Lane Markings, Trees, and Day/Sunset/Night Lighting.
    /// </summary>
    public class WorldMapBuilder : MonoBehaviour
    {
        public static WorldMapBuilder Instance { get; private set; }

        public Vector3[] HighwayWaypoints { get; private set; }
        public Vector3[] DeliveryPoints { get; private set; }
        public Vector3[] CoinPathPoints { get; private set; }

        private int _timeOfDay; // 0 = Day, 1 = Sunset, 2 = Night
        private Light _sunLight;

        private void Awake()
        {
            Instance = this;
            _sunLight = FindFirstObjectByType<Light>();
            SetupWaypoints();
            BuildWorld();
            ApplyTimeOfDay(0);
        }

        public void CycleTimeOfDay()
        {
            _timeOfDay = (_timeOfDay + 1) % 3;
            ApplyTimeOfDay(_timeOfDay);
        }

        private void ApplyTimeOfDay(int mode)
        {
            Color sky;
            Color amb;
            Color sunCol;
            float sunInt;
            float sunPitch;

            if (mode == 1) // Golden Sunset
            {
                sky = new Color(0.85f, 0.48f, 0.28f);
                amb = new Color(0.45f, 0.32f, 0.26f);
                sunCol = new Color(1f, 0.65f, 0.35f);
                sunInt = 1.05f;
                sunPitch = 14f;
            }
            else if (mode == 2) // Realistic Night
            {
                sky = new Color(0.04f, 0.06f, 0.12f);
                amb = new Color(0.10f, 0.13f, 0.20f);
                sunCol = new Color(0.45f, 0.58f, 0.85f);
                sunInt = 0.45f;
                sunPitch = 35f;
            }
            else // Crisp Realistic Daylight
            {
                sky = new Color(0.58f, 0.75f, 0.92f);
                amb = new Color(0.44f, 0.50f, 0.58f);
                sunCol = new Color(1f, 0.96f, 0.88f);
                sunInt = 1.25f;
                sunPitch = 48f;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = mode == 2 ? 0.0032f : 0.0022f;
            RenderSettings.ambientLight = amb;

            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = sky;
                Camera.main.farClipPlane = 550f;
            }
            if (_sunLight != null)
            {
                _sunLight.color = sunCol;
                _sunLight.intensity = sunInt;
                _sunLight.transform.rotation = Quaternion.Euler(sunPitch, 35f, 0f);
            }
        }

        private void SetupWaypoints()
        {
            HighwayWaypoints = new Vector3[]
            {
                new Vector3(-120f, 0.1f, -120f),
                new Vector3(0f, 0.1f, -120f),
                new Vector3(120f, 0.1f, -120f),
                new Vector3(120f, 0.1f, 0f),
                new Vector3(120f, 0.1f, 120f),
                new Vector3(0f, 0.1f, 120f),
                new Vector3(-120f, 0.1f, 120f),
                new Vector3(-120f, 0.1f, 0f)
            };

            DeliveryPoints = new Vector3[]
            {
                new Vector3(185f, 0.2f, 0f),     // Airport Runway
                new Vector3(45f, 0.2f, 114f),
                new Vector3(-114f, 0.2f, 45f),
                new Vector3(0f, 0.2f, -114f),
                new Vector3(-22f, 0.2f, -18f)    // Villa Driveway
            };

            CoinPathPoints = new Vector3[]
            {
                new Vector3(0f, 1.1f, 35f), new Vector3(0f, 1.1f, 75f),
                new Vector3(40f, 1.1f, 120f), new Vector3(95f, 1.1f, 120f),
                new Vector3(120f, 1.1f, 65f), new Vector3(120f, 1.1f, -45f),
                new Vector3(80f, 1.1f, -120f), new Vector3(-55f, 1.1f, -120f),
                new Vector3(-120f, 1.1f, -40f), new Vector3(-120f, 1.1f, 70f),
                new Vector3(165f, 1.1f, 0f), new Vector3(225f, 1.1f, 0f)
            };
        }

        private void BuildWorld()
        {
            GameObject root = new GameObject("CityHighwayWorld");

            Texture2D groundTex = BuildGroundTexture();
            Material groundMat = Garage.MakePBR(Color.white, 0f, 0.14f, null, groundTex, 32f);
            CreateStaticBox(root.transform, "TerrainGround", new Vector3(0f, -0.5f, 0f), new Vector3(680f, 1f, 680f), groundMat);

            Texture2D roadTex = BuildAsphaltTexture();
            Material roadNS = Garage.MakePBR(Color.white, 0.05f, 0.35f, null, roadTex, 1f);
            roadNS.mainTextureScale = new Vector2(1f, 22f);
            Material roadEW = Garage.MakePBR(Color.white, 0.05f, 0.35f, null, roadTex, 1f);
            roadEW.mainTextureScale = new Vector2(1f, 22f);

            // Highway Outer Loop
            CreateStaticBox(root.transform, "Highway_S", new Vector3(0f, 0.02f, -120f), new Vector3(260f, 0.08f, 18f), roadEW, new Vector3(0f, 90f, 0f));
            CreateStaticBox(root.transform, "Highway_N", new Vector3(0f, 0.02f, 120f), new Vector3(260f, 0.08f, 18f), roadEW, new Vector3(0f, 90f, 0f));
            CreateStaticBox(root.transform, "Highway_W", new Vector3(-120f, 0.02f, 0f), new Vector3(18f, 0.08f, 260f), roadNS);
            CreateStaticBox(root.transform, "Highway_E", new Vector3(120f, 0.02f, 0f), new Vector3(18f, 0.08f, 260f), roadNS);

            // City Crossroads
            CreateStaticBox(root.transform, "CityRoad_NS", new Vector3(0f, 0.03f, 0f), new Vector3(14f, 0.08f, 236f), roadNS);
            CreateStaticBox(root.transform, "CityRoad_EW", new Vector3(0f, 0.03f, 0f), new Vector3(280f, 0.08f, 14f), roadEW, new Vector3(0f, 90f, 0f));

            // Airport Runway (East Zone X=130..310)
            CreateStaticBox(root.transform, "AirportRunway", new Vector3(220f, 0.04f, 0f), new Vector3(180f, 0.08f, 28f), roadEW, new Vector3(0f, 90f, 0f));
            Material hangarMat = Garage.MakePBR(new Color(0.32f, 0.35f, 0.40f), 0.4f, 0.45f);
            CreateStaticBox(root.transform, "AirportHangar", new Vector3(230f, 7f, 28f), new Vector3(32f, 14f, 22f), hangarMat);
            CreateStaticBox(root.transform, "AirportATC", new Vector3(175f, 14f, -26f), new Vector3(8f, 28f, 8f), hangarMat);

            // Player's Modern Villa House near Spawn (-24, 0, -24)
            BuildPlayerVilla(root.transform, new Vector3(-24f, 0f, -24f));

            // Stunt Ramps + Mega Sky Ramp
            Material rampMat = Garage.MakePBR(new Color(0.78f, 0.58f, 0.14f), 0.25f, 0.45f);
            CreateRamp(root.transform, new Vector3(0f, 0f, 52f), 0f, 6.5f, 9.5f, -16f, rampMat);
            CreateRamp(root.transform, new Vector3(58f, 0f, 120f), 90f, 6.5f, 9.5f, -16f, rampMat);
            CreateRamp(root.transform, new Vector3(195f, 0f, 0f), 90f, 8.5f, 18f, -22f, rampMat); // Airport Mega Jump!
            CreateRamp(root.transform, new Vector3(-65f, 0f, -120f), -90f, 6.5f, 9.5f, -16f, rampMat);

            // City Skyscrapers
            BuildCityDistrict(root.transform);

            // Trees
            Material trunkMat = Garage.MakePBR(new Color(0.32f, 0.21f, 0.12f), 0f, 0.12f);
            Material leafMat = Garage.MakePBR(new Color(0.14f, 0.36f, 0.14f), 0f, 0.22f);
            for (int i = -100; i <= 100; i += 25)
            {
                if (Mathf.Abs(i) < 28) continue;
                BuildTree(root.transform, new Vector3(11.5f, 0f, i), trunkMat, leafMat);
                BuildTree(root.transform, new Vector3(-11.5f, 0f, i), trunkMat, leafMat);
                BuildTree(root.transform, new Vector3(i, 0f, 108f), trunkMat, leafMat);
                BuildTree(root.transform, new Vector3(i, 0f, -108f), trunkMat, leafMat);
            }
        }

        private void BuildPlayerVilla(Transform parent, Vector3 c)
        {
            Material wall = Garage.MakePBR(new Color(0.84f, 0.82f, 0.78f), 0f, 0.3f);
            Material trim = Garage.MakePBR(new Color(0.18f, 0.20f, 0.24f), 0.3f, 0.5f);
            Material glass = Garage.MakePBR(new Color(0.18f, 0.34f, 0.48f), 0.7f, 0.92f);
            CreateStaticBox(parent, "VillaMain", c + new Vector3(0f, 3.2f, 0f), new Vector3(16f, 6.4f, 12f), wall);
            CreateStaticBox(parent, "VillaRoof", c + new Vector3(0f, 6.7f, 0f), new Vector3(17.5f, 0.6f, 13.5f), trim);
            CreateStaticBox(parent, "VillaWindow", c + new Vector3(3f, 3.4f, 6.1f), new Vector3(6.5f, 3.2f, 0.2f), glass);
            CreateStaticBox(parent, "VillaDriveway", c + new Vector3(8f, 0.04f, 8f), new Vector3(16f, 0.06f, 12f), trim);
        }

        private void BuildCityDistrict(Transform parent)
        {
            Material concreteA = Garage.MakePBR(new Color(0.46f, 0.48f, 0.52f), 0.1f, 0.35f);
            Material concreteB = Garage.MakePBR(new Color(0.34f, 0.36f, 0.40f), 0.15f, 0.40f);
            Material glassTower = Garage.MakePBR(new Color(0.18f, 0.32f, 0.46f), 0.72f, 0.90f);

            Vector2[] quads = { new Vector2(56, 56), new Vector2(-56, 56), new Vector2(56, -56), new Vector2(-58, -58) };
            for (int q = 0; q < quads.Length; q++)
            {
                Vector2 c = quads[q];
                CreateStaticBox(parent, $"Tower_{q}_A", new Vector3(c.x - 16f, 14f, c.y - 14f), new Vector3(18f, 28f, 18f), glassTower);
                CreateStaticBox(parent, $"Block_{q}_B", new Vector3(c.x + 18f, 9f, c.y + 16f), new Vector3(20f, 18f, 16f), concreteA);
                CreateStaticBox(parent, $"Block_{q}_C", new Vector3(c.x - 14f, 7f, c.y + 18f), new Vector3(16f, 14f, 16f), concreteB);
                CreateStaticBox(parent, $"Block_{q}_D", new Vector3(c.x + 16f, 11f, c.y - 16f), new Vector3(16f, 22f, 18f), concreteA);
            }
        }

        private void CreateRamp(Transform parent, Vector3 pos, float yaw, float w, float len, float pitch, Material mat)
        {
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "StuntRamp";
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = pos + new Vector3(0f, len * 0.14f, 0f);
            ramp.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            ramp.transform.localScale = new Vector3(w, 0.5f, len);
            ramp.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void BuildTree(Transform parent, Vector3 pos, Material trunkMat, Material leafMat)
        {
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(parent, false);
            trunk.transform.position = pos + new Vector3(0f, 2.0f, 0f);
            trunk.transform.localScale = new Vector3(0.55f, 2.0f, 0.55f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

            GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(canopy.GetComponent<Collider>());
            canopy.transform.SetParent(trunk.transform, false);
            canopy.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            canopy.transform.localScale = new Vector3(4.5f, 2.1f, 4.5f);
            canopy.GetComponent<Renderer>().sharedMaterial = leafMat;
        }

        private GameObject CreateStaticBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.rotation = Quaternion.Euler(rot.Value);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        private Texture2D BuildAsphaltTexture()
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float grain = Mathf.PerlinNoise(u * 28f, v * 28f) * 0.07f;
                    Color c = new Color(0.12f + grain, 0.13f + grain, 0.14f + grain, 1f);
                    if (u < 0.04f || u > 0.96f) c = new Color(0.85f, 0.85f, 0.82f, 1f);
                    else if (Mathf.Abs(u - 0.5f) < 0.02f && v < 0.52f) c = new Color(0.92f, 0.78f, 0.22f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D BuildGroundTexture()
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                    tex.SetPixel(x, y, Color.Lerp(new Color(0.18f, 0.29f, 0.14f), new Color(0.25f, 0.36f, 0.18f), n));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}