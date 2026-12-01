using UnityEngine;

namespace ApexMoto
{
    /// <summary>
    /// In-Game Smartphone Cheat & Vehicle Spawner (Indian Open-World Sandbox style).
    /// Dial 4-digit codes to spawn bikes, cars, monster trucks, ramps, or toggle lighting/gravity.
    /// </summary>
    public static class VehicleSpawner
    {
        public static string ExecuteCheatCode(string code)
        {
            Transform refT = PlayerAvatar.Instance != null && PlayerAvatar.Instance.IsOnFoot
                ? PlayerAvatar.Instance.transform
                : (BikeController.Instance != null ? BikeController.Instance.transform : null);

            Vector3 spawnPos = refT != null
                ? refT.position + refT.forward * 4.5f + Vector3.up * 0.6f
                : new Vector3(4f, 0.6f, 4f);
            Quaternion spawnRot = refT != null ? refT.rotation : Quaternion.identity;

            switch (code.Trim())
            {
                case "1111":
                    BikeController.SpawnCustomVehicle(new BikeSpec { name = "CLASSIC-350", style = BikeStyle.Cruiser, isFourWheeler = false, baseTopSpeedKmh = 145f, baseMotorTorque = 1350f, baseHandling = 1.05f, primaryColor = new Color(0.16f, 0.16f, 0.18f), frameColor = new Color(0.82f, 0.84f, 0.88f) }, spawnPos, spawnRot);
                    return "SPAWNED: CLASSIC-350 CRUISER";
                case "2222":
                    BikeController.SpawnCustomVehicle(new BikeSpec { name = "TITAN-1000RR", style = BikeStyle.Superbike, isFourWheeler = false, baseTopSpeedKmh = 245f, baseMotorTorque = 2400f, baseHandling = 1.32f, primaryColor = new Color(0.75f, 0.12f, 0.10f), frameColor = new Color(0.12f, 0.12f, 0.14f) }, spawnPos, spawnRot);
                    return "SPAWNED: TITAN-1000RR SUPERBIKE";
                case "3333":
                    BikeController.SpawnCustomVehicle(new BikeSpec { name = "ENDURO-450", style = BikeStyle.Dirt, isFourWheeler = false, baseTopSpeedKmh = 160f, baseMotorTorque = 1680f, baseHandling = 1.28f, primaryColor = new Color(0.86f, 0.42f, 0.08f), frameColor = new Color(0.14f, 0.15f, 0.17f) }, spawnPos, spawnRot);
                    return "SPAWNED: ENDURO-450 DIRT BIKE";
                case "4444":
                    BikeController.SpawnCustomVehicle(new BikeSpec { name = "TERRA-4X4", style = BikeStyle.OffroadSUV, isFourWheeler = true, baseTopSpeedKmh = 165f, baseMotorTorque = 3600f, baseHandling = 1.05f, primaryColor = new Color(0.14f, 0.16f, 0.18f), frameColor = Color.black }, spawnPos, spawnRot);
                    return "SPAWNED: TERRA-4X4 SUV";
                case "5555":
                    BikeController.SpawnCustomVehicle(new BikeSpec { name = "APEX-GT", style = BikeStyle.SportsCar, isFourWheeler = true, baseTopSpeedKmh = 260f, baseMotorTorque = 4500f, baseHandling = 1.25f, primaryColor = new Color(0.82f, 0.62f, 0.12f), frameColor = Color.black }, spawnPos, spawnRot);
                    return "SPAWNED: APEX-GT SUPERCAR";
                case "6666":
                    BikeController.SpawnCustomVehicle(new BikeSpec { name = "GOLIATH-MT", style = BikeStyle.MonsterTruck, isFourWheeler = true, baseTopSpeedKmh = 150f, baseMotorTorque = 5800f, baseHandling = 0.95f, primaryColor = new Color(0.16f, 0.36f, 0.68f), frameColor = Color.black }, spawnPos, spawnRot);
                    return "SPAWNED: MONSTER TRUCK";
                case "7777":
                    SpawnMegaRamp(spawnPos + (refT != null ? refT.forward * 6f : Vector3.forward * 6f), spawnRot);
                    return "SPAWNED: MEGA STUNT RAMP";
                case "8888":
                    WorldMapBuilder.Instance?.CycleTimeOfDay();
                    return "TOGGLED DAY / SUNSET / NIGHT";
                case "9999":
                    Physics.gravity = Physics.gravity.y < -6f ? new Vector3(0f, -4.5f, 0f) : new Vector3(0f, -9.81f, 0f);
                    return Physics.gravity.y < -6f ? "NORMAL GRAVITY" : "MOON GRAVITY ON!";
                default:
                    return "INVALID CODE (TRY 1111 - 9999)";
            }
        }

        private static void SpawnMegaRamp(Vector3 pos, Quaternion rot)
        {
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "SpawnedMegaRamp";
            ramp.transform.position = pos + Vector3.up * 2.1f;
            ramp.transform.rotation = rot * Quaternion.Euler(-20f, 0f, 0f);
            ramp.transform.localScale = new Vector3(7f, 0.6f, 14f);
            ramp.GetComponent<Renderer>().sharedMaterial = Garage.MakePBR(new Color(0.76f, 0.56f, 0.14f), 0.25f, 0.45f);
        }
    }
}