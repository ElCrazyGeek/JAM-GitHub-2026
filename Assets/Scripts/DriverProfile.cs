using UnityEngine;

public enum DriverType { Caotico, Responsable, Inseguro, Lento }

public enum RearReaction { None, MoveAside, Swerve }

[CreateAssetMenu(fileName = "NuevoPerfil", menuName = "Trafico/Perfil de Conductor")]
public class DriverProfile : ScriptableObject
{
    [Header("Identidad")]
    public DriverType type = DriverType.Responsable;
    public Color indicatorColor = Color.green;

    [Header("Manejo")]
    public float speedMultiplier = 1f;
    public float acceleration = 10f;
    public float brakeDeceleration = 20f;
    public float turnSpeed = 6f;
    [Range(0.1f, 1f)] public float turnSlowdown = 0.8f;
    public float reactionTime = 0.3f;
    public float greenStartDelay = 0f;

    [Header("Distancia con el de adelante")]
    public float followDistance = 4.5f;
    public bool progressiveBraking = false;
    public bool ignoresVehiclesAhead = false;

    [Header("Semáforo")]
    public bool stopsOnYellow = true;
    public bool yellowSafeStop = true;
    [Range(0f, 1f)] public float redLightRunChance = 0f;

    [Header("Atención atrás")]
    public bool watchesRear = false;
    public float rearDetectionDistance = 10f;
    public float fastRearSpeedDelta = 3f;
    public RearReaction rearReaction = RearReaction.None;

    [Header("Inseguridad / descuido")]
    [Range(0f, 1f)] public float suddenBrakeChancePerSec = 0f;
    public float suddenBrakeDuration = 0.6f;
    [Range(0f, 1f)] public float distractionChancePerSec = 0f;
    public float distractionDuration = 0.8f;
    public float swerveAmplitude = 1.2f;

    [Header("Caótico")]
    public bool overtakesOnYellow = false;
    public int minCarsToOvertake = 2;
    public float overtakeLateralOffset = 3.5f;
    public float overtakeSpeedBoost = 1.4f;
    public bool fleesAccidents = false;
    public float fleeRadius = 20f;
    public float fleeSpeedBoost = 1.5f;

    public static DriverProfile CreatePreset(DriverType type)
    {
        DriverProfile p = CreateInstance<DriverProfile>();
        p.name = type.ToString();
        p.type = type;

        switch (type)
        {
            case DriverType.Caotico:
                p.indicatorColor = Color.red;
                p.speedMultiplier = 1.3f;
                p.acceleration = 14f;
                p.brakeDeceleration = 24f;
                p.turnSpeed = 8f;
                p.turnSlowdown = 1f;
                p.reactionTime = 0.15f;
                p.followDistance = 3f;
                p.stopsOnYellow = false;
                p.redLightRunChance = 0.25f;
                p.overtakesOnYellow = true;
                p.fleesAccidents = true;
                break;

            case DriverType.Responsable:
                p.indicatorColor = Color.green;
                p.speedMultiplier = 1f;
                p.acceleration = 9f;
                p.brakeDeceleration = 18f;
                p.turnSpeed = 6f;
                p.turnSlowdown = 0.75f;
                p.reactionTime = 0.3f;
                p.followDistance = 7f;
                p.progressiveBraking = true;
                p.stopsOnYellow = true;
                p.yellowSafeStop = true;
                p.watchesRear = true;
                p.rearReaction = RearReaction.MoveAside;
                break;

            case DriverType.Inseguro:
                p.indicatorColor = Color.yellow;
                p.speedMultiplier = 0.9f;
                p.acceleration = 7f;
                p.brakeDeceleration = 30f;
                p.turnSpeed = 3.5f;
                p.turnSlowdown = 0.5f;
                p.reactionTime = 0.5f;
                p.greenStartDelay = 1f;
                p.followDistance = 5f;
                p.stopsOnYellow = true;
                p.yellowSafeStop = false;
                p.watchesRear = true;
                p.rearReaction = RearReaction.Swerve;
                p.suddenBrakeChancePerSec = 0.08f;
                p.distractionChancePerSec = 0.05f;
                break;

            case DriverType.Lento:
                p.indicatorColor = new Color(0.2f, 0.4f, 1f);
                p.speedMultiplier = 0.55f;
                p.acceleration = 4f;
                p.brakeDeceleration = 12f;
                p.turnSpeed = 3f;
                p.turnSlowdown = 0.6f;
                p.reactionTime = 1f;
                p.greenStartDelay = 0.5f;
                p.ignoresVehiclesAhead = true;
                p.stopsOnYellow = true;
                p.yellowSafeStop = true;
                break;
        }

        return p;
    }
}
