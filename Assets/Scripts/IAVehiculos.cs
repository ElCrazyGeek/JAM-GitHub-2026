using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VehicleAI : MonoBehaviour
{
    public enum DriveState { Driving, Overtaking, Fleeing, Crashed }

    public static readonly List<VehicleAI> ActiveAccidents = new List<VehicleAI>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => ActiveAccidents.Clear();

    [Header("Perfil de Conductor")]
    public DriverProfile profile;
    public Renderer indicatorRenderer;
    public GameObject crashIconObject;
    public Sprite crashSprite; // Arrastra aquí la imagen 'Choque' una sola vez// Arrastra aquí el hijo 'IconoChoque'

    [Header("Ruta")]
    public Waypoint currentWaypoint;
    public float waypointReachDistance = 0.6f;

    [Header("Parámetros Base")]
    public float maxSpeed = 8f;
    public float turnSpeed = 6f;
    public float acceleration = 10f;
    public float brakeDeceleration = 20f;

    [Header("Sensores Raycast")]
    public Transform rayOrigin; // Punto vacío al frente del cofre
    public float detectionDistance = 4.5f;
    public LayerMask vehicleLayer; // Capa asignada a todos los vehículos

    [Header("Semáforo y Paciencia")]
    public float stopLineMargin = 3f;
    public float overtakeTriggerRange = 30f;
    public float waitStepInterval = 4f;     // Cada cuántos segundos cobra multa (4s)
    public float maxPatienceTime = 32f;     // A los 32s se harta y se pasa el rojo

    private float totalWaitTime = 0f;
    private int waitPenaltyStep = 0;
    private bool patienceSnapped = false;
    private bool hornTriggeredByWait = false;
    private bool tantrumTriggeredByWait = false;


    [Header("Choques")]
    public float crashDuration = 15f;
    public float spawnGraceTime = 1f;
    public float hazardBlinkInterval = 0.4f;

    [Header("Luces")]
    public float brakeLightMultiplier = 2f;




    public float CurrentSpeed => currentSpeed;
    public DriveState State => state;
    public bool IsCrashed => state == DriveState.Crashed;

    private const float LateralShiftRate = 3f;
    private const float SwerveShiftRate = 9f;
    private const float MoveAsideOffset = 0.8f;

    private float currentSpeed = 0f;
    private DriveState state = DriveState.Driving;
    private float spawnTime;

    private Vector3 segmentStart;
    private float lateralOffset;
    private float swerveOffset;
    private float swerveTarget;
    private float swerveEndTime;
    private float swerveCooldownEnd;
    private float moveAsideUntil;
    private float dodgeUntil;

    private bool rawObstacle;
    private bool perceivedObstacle;
    private float rawChangeTime;

    private LucesSemaforo stoppingForLight;
    private LucesSemaforo committedLight;
    private LucesSemaforo redRolledLight;
    private bool runsThisRed;

    private Waypoint overtakeLine;
    private bool overtakePassedLine;
    private float overtakeStartTime;
    private float fleeUntil;

    private float suddenBrakeUntil;
    private float distractedUntil;

    private readonly List<Light> brakeLights = new List<Light>();
    private readonly List<float> brakeLightBase = new List<float>();
    private readonly List<Light> hazardLights = new List<Light>();

    private Vector3 rearLocalPoint;
    private VehicleAudio vehicleAudio;

    private void Awake()
    {
        spawnTime = Time.time;
        segmentStart = transform.position;
        vehicleAudio = GetComponent<VehicleAudio>();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        BoxCollider box = GetComponent<BoxCollider>();
        rearLocalPoint = box != null
            ? new Vector3(box.center.x, box.center.y, box.center.z - box.size.z * 0.5f - 0.05f)
            : new Vector3(0f, 1f, -3f);

        if (indicatorRenderer == null)
        {
            Transform t = FindChildRecursive(transform, "Estado conductor");
            if (t != null) indicatorRenderer = t.GetComponent<Renderer>();
        }

        foreach (Light l in GetComponentsInChildren<Light>(true))
        {
            if (l.name.Contains("Direccional"))
                hazardLights.Add(l);
            else if (transform.InverseTransformPoint(l.transform.position).z < 0f)
            {
                brakeLights.Add(l);
                brakeLightBase.Add(l.intensity);
                hazardLights.Add(l);
            }
        }

        if (crashIconObject == null)
        {
            Transform c = FindChildRecursive(transform, "IconoChoque");
            if (c != null) crashIconObject = c.gameObject;
        }
        if (crashIconObject != null)
            crashIconObject.SetActive(false);

        if (crashIconObject == null && crashSprite != null)
        {
            crashIconObject = new GameObject("IconoChoque");
            crashIconObject.transform.SetParent(transform);
            crashIconObject.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            crashIconObject.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

            SpriteRenderer sr = crashIconObject.AddComponent<SpriteRenderer>();
            sr.sprite = crashSprite;
            crashIconObject.SetActive(false);
        }

    }

    private void Start()
    {
        if (profile == null)
            ApplyProfile(DriverProfile.CreatePreset(DriverType.Responsable));
        else
            ApplyProfile(profile);
    }

    public void ApplyProfile(DriverProfile newProfile)
    {
        if (newProfile == null) return;
        profile = newProfile;

        turnSpeed = profile.turnSpeed;
        acceleration = profile.acceleration;
        brakeDeceleration = profile.brakeDeceleration;
        detectionDistance = profile.followDistance;

        if (indicatorRenderer != null)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            indicatorRenderer.GetPropertyBlock(block);
            block.SetColor("_Color", profile.indicatorColor);
            block.SetColor("_BaseColor", profile.indicatorColor);
            indicatorRenderer.SetPropertyBlock(block);
        }
    }

    private float CruiseSpeed => maxSpeed * profile.speedMultiplier;

    private void Update()
    {
        if (state == DriveState.Crashed)
        {
            if (crashIconObject != null && Camera.main != null)
                crashIconObject.transform.rotation = Camera.main.transform.rotation;
            return;
        }

        if (profile == null)
            return;

        if (currentWaypoint == null)
        {
            Destroy(gameObject);
            return;
        }

        UpdateRandomEvents();
        UpdateFlee();
        TryStartOvertake();
        CheckRear();

        bool lightStop = CheckTrafficLight();
        float aheadCap = CheckVehicleAhead(out bool vehicleBlocking);

        bool newRaw = lightStop || vehicleBlocking;
        if (newRaw != rawObstacle)
        {
            rawObstacle = newRaw;
            rawChangeTime = Time.time;
        }

        float delay = profile.reactionTime;
        if (!rawObstacle && currentSpeed < 0.5f) delay += profile.greenStartDelay;
        if (perceivedObstacle != rawObstacle && Time.time - rawChangeTime >= delay)
            perceivedObstacle = rawObstacle;

        // --- Velocidad objetivo ---
        float targetSpeed = CruiseSpeed;

        if (currentWaypoint.direction != Waypoint.TurnDirection.Straight)
            targetSpeed *= profile.turnSlowdown;

        if (state == DriveState.Overtaking) targetSpeed *= profile.overtakeSpeedBoost;
        else if (state == DriveState.Fleeing) targetSpeed *= profile.fleeSpeedBoost;

        if (perceivedObstacle)
        {
            if (rawObstacle)
            {
                if (lightStop) targetSpeed = 0f;
                if (vehicleBlocking) targetSpeed = Mathf.Min(targetSpeed, aheadCap);
            }
            else
            {
                targetSpeed = Mathf.Min(targetSpeed, currentSpeed);
            }
        }

        if (Time.time < suddenBrakeUntil)
            targetSpeed = 0f; // Frenazo repentino

        float rate = targetSpeed < currentSpeed ? brakeDeceleration : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.deltaTime);

        UpdateLateralOffset();
        MoveTowardsWaypoint();
        UpdateBrakeLights(targetSpeed < currentSpeed - 0.05f || currentSpeed < 0.1f);

        // --- Temporizador de paciencia, cláxon (8s), discusión (12s) y ruptura de rojo (32s) ---
        if (currentSpeed < 0.3f && currentWaypoint != null && !patienceSnapped)
        {
            totalWaitTime += Time.deltaTime;

            // A los 8 segundos: tocar cláxon de impaciencia
            if (!hornTriggeredByWait && totalWaitTime >= 8f)
            {
                hornTriggeredByWait = true;
                if (vehicleAudio != null) vehicleAudio.TryPlayHorn();
            }

            // A los 12 segundos: discusión acelerada + onomatopeya encima del coche
            if (!tantrumTriggeredByWait && totalWaitTime >= 12f)
            {
                tantrumTriggeredByWait = true;
                if (vehicleAudio != null) vehicleAudio.TriggerWaitTantrum();
            }

            int expectedStep = Mathf.FloorToInt(totalWaitTime / waitStepInterval);

            if (expectedStep > waitPenaltyStep)
            {
                waitPenaltyStep = expectedStep;
                // Escalón 1 (4s) = 2 pts, Escalón 2 (8s) = 4 pts, ..., Escalón 8 (32s) = 16 pts
                int penalty = waitPenaltyStep * (GameManager.Instance != null ? GameManager.Instance.waitPenalty : 2);

                if (totalWaitTime >= maxPatienceTime)
                {
                    patienceSnapped = true;
                    stoppingForLight = null;
                    if (vehicleAudio != null) vehicleAudio.TryPlayHorn();
                }

                if (GameManager.Instance != null)
                    GameManager.Instance.RegisterWaitPenalty(transform.position, penalty, patienceSnapped);
            }
        }
        else if (currentSpeed >= 1.5f && !patienceSnapped)
        {
            // Reinicia su paciencia y alertas si logra avanzar de verdad
            totalWaitTime = 0f;
            waitPenaltyStep = 0;
            hornTriggeredByWait = false;
            tantrumTriggeredByWait = false;
        }
    }

    // ------------------------------------------------------------------
    // Movimiento
    // ------------------------------------------------------------------

    private void MoveTowardsWaypoint()
    {
        Vector3 pos = transform.position;
        Vector3 segEnd = currentWaypoint.transform.position;
        segEnd.y = pos.y; // Mantener altura
        Vector3 segStart = segmentStart;
        segStart.y = pos.y;

        Vector3 segVec = segEnd - segStart;
        float segLen = segVec.magnitude;
        Vector3 segDir = segLen > 0.01f ? segVec / segLen : transform.forward;
        Vector3 right = Vector3.Cross(Vector3.up, segDir);

        // Persecución de un punto adelante sobre el segmento
        float along = Vector3.Dot(pos - segStart, segDir);
        float lookAhead = Mathf.Max(4f, currentSpeed * 0.6f);
        float targetAlong = Mathf.Min(along + lookAhead, segLen);
        Vector3 targetPos = segStart + segDir * targetAlong + right * (lateralOffset + swerveOffset);
        targetPos.y = pos.y;

        Vector3 direction = (targetPos - pos).normalized;
        if (direction != Vector3.zero)
        {
            float steer = turnSpeed;
            if (Mathf.Abs(swerveOffset) > 0.05f) steer *= 3f; // volantazo brusco
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, steer * Time.deltaTime);
        }

        transform.position += transform.forward * currentSpeed * Time.deltaTime;

        float newAlong = Vector3.Dot(transform.position - segStart, segDir);
        bool reached = Vector3.Distance(transform.position, segEnd) <= waypointReachDistance
                       || newAlong >= segLen - waypointReachDistance;
        if (reached)
            AdvanceWaypoint();
    }

    private void AdvanceWaypoint()
    {
        if (state == DriveState.Overtaking && currentWaypoint == overtakeLine)
            overtakePassedLine = true;

        if (currentWaypoint.trafficLight != null)
        {
            stoppingForLight = null;
            committedLight = null;
            redRolledLight = null;
        }

        segmentStart = currentWaypoint.transform.position;
        currentWaypoint = currentWaypoint.GetNextWaypoint();
    }

    private void UpdateLateralOffset()
    {
        float desired = 0f;

        if (state == DriveState.Overtaking && !overtakePassedLine)
            desired = -profile.overtakeLateralOffset;
        else if (state == DriveState.Fleeing && Time.time < dodgeUntil)
            desired = -profile.overtakeLateralOffset;
        else if (Time.time < moveAsideUntil)
            desired = MoveAsideOffset;

        lateralOffset = Mathf.MoveTowards(lateralOffset, desired, LateralShiftRate * Time.deltaTime);

        if (Time.time >= swerveEndTime) swerveTarget = 0f;
        swerveOffset = Mathf.MoveTowards(swerveOffset, swerveTarget, SwerveShiftRate * Time.deltaTime);

        if (state == DriveState.Overtaking)
        {
            bool backInLane = overtakePassedLine && Mathf.Abs(lateralOffset) < 0.1f;
            bool timeout = Time.time - overtakeStartTime > 10f;
            if (backInLane || timeout)
            {
                state = DriveState.Driving;
                overtakeLine = null;
            }
        }
    }

    // ------------------------------------------------------------------
    // Semáforo
    // ------------------------------------------------------------------

    private bool CheckTrafficLight()
    {
        LucesSemaforo light = currentWaypoint.trafficLight;
        if (light == null)
            return false;

        if (patienceSnapped)
            return false; // Se le acabó la paciencia a los 32s: ignora el rojo y arranca

        if (state == DriveState.Overtaking || state == DriveState.Fleeing)
            return false;

        if (light.currentState == LucesSemaforo.LightState.Green)
        {
            stoppingForLight = null;
            committedLight = null;
            return false;
        }

        // Ya se detuvo por este semáforo
        if (stoppingForLight == light)
            return true;

        if (committedLight == light)
            return false;

        float distToLine = FlatDistance(transform.position, currentWaypoint.transform.position);
        float stoppingDist = currentSpeed * currentSpeed / (2f * Mathf.Max(0.1f, brakeDeceleration));
        float triggerDist = stopLineMargin + currentSpeed * profile.reactionTime + stoppingDist;
        if (distToLine > triggerDist)
            return false;

        if (light.currentState == LucesSemaforo.LightState.Red)
        {
            if (redRolledLight != light)
            {
                redRolledLight = light;
                runsThisRed = Random.value < profile.redLightRunChance;
            }
            if (runsThisRed)
            {
                committedLight = light;
                return false;
            }
            stoppingForLight = light;
            return true;
        }

        // Amarillo
        if (!profile.stopsOnYellow)
        {
            committedLight = light;
            return false;
        }

        if (profile.yellowSafeStop && currentSpeed > 1f && stoppingDist > distToLine - 0.5f)
        {
            committedLight = light; // Ya no alcanza a frenar
            return false;
        }

        stoppingForLight = light;
        return true;
    }

    // ------------------------------------------------------------------
    // Sensores
    // ------------------------------------------------------------------

    private Vector3 FrontOrigin => rayOrigin != null ? rayOrigin.position : transform.position + Vector3.up * 0.5f;
    private Vector3 RearOrigin => transform.TransformPoint(rearLocalPoint);

    private float CheckVehicleAhead(out bool blocking)
    {
        blocking = false;

        if (state == DriveState.Overtaking) return float.MaxValue; // Va por el carril contrario
        if (profile.ignoresVehiclesAhead) return float.MaxValue;   // Lento: sigue aunque choque
        if (Time.time < distractedUntil) return float.MaxValue;    // Inseguro distraído

        float stoppingDist = currentSpeed * currentSpeed / (2f * Mathf.Max(0.1f, brakeDeceleration));
        float lookDist = detectionDistance + currentSpeed * profile.reactionTime + stoppingDist + 0.5f;

        if (!RaycastVehicle(FrontOrigin, transform.forward, lookDist, out RaycastHit hit, out VehicleAI other))
            return float.MaxValue;

        if (state == DriveState.Fleeing && other != null && other.IsCrashed)
        {
            dodgeUntil = Time.time + 1.5f;
            return float.MaxValue;
        }

        blocking = true;

        if (!profile.progressiveBraking)
            return 0f;

        // Frenado progresivo
        float room = Mathf.Max(0f, hit.distance - detectionDistance);
        float cap = Mathf.Sqrt(2f * brakeDeceleration * 0.6f * room);
        if (other != null && room > 0f) cap = Mathf.Max(cap, other.CurrentSpeed); // Iguala al de adelante
        return cap < 0.3f ? 0f : cap;
    }

    private bool RaycastVehicle(Vector3 origin, Vector3 dir, float dist, out RaycastHit hit, out VehicleAI other)
    {
        other = null;
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, dist, vehicleLayer, QueryTriggerInteraction.Collide);
        float best = float.MaxValue;
        hit = default;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance < best)
            {
                best = h.distance;
                hit = h;
            }
        }
        if (best == float.MaxValue) return false;
        other = hit.collider.GetComponentInParent<VehicleAI>();
        return true;
    }

    private int CountVehiclesAhead(float dist)
    {
        HashSet<VehicleAI> found = new HashSet<VehicleAI>();
        RaycastHit[] hits = Physics.RaycastAll(FrontOrigin, transform.forward, dist, vehicleLayer, QueryTriggerInteraction.Collide);
        foreach (RaycastHit h in hits)
        {
            VehicleAI v = h.collider.GetComponentInParent<VehicleAI>();
            if (v != null && v != this) found.Add(v);
        }
        return found.Count;
    }

    private void CheckRear()
    {
        if (!profile.watchesRear || profile.rearReaction == RearReaction.None)
            return;

        if (!RaycastVehicle(RearOrigin, -transform.forward, profile.rearDetectionDistance, out _, out VehicleAI other))
            return;
        if (other == null || other.IsCrashed)
            return;
        if (other.CurrentSpeed - currentSpeed < profile.fastRearSpeedDelta)
            return;

        switch (profile.rearReaction)
        {
            case RearReaction.MoveAside:
                moveAsideUntil = Time.time + 1.5f;
                break;

            case RearReaction.Swerve:
                if (Time.time >= swerveCooldownEnd)
                {
                    swerveTarget = (Random.value < 0.5f ? -1f : 1f) * profile.swerveAmplitude;
                    swerveEndTime = Time.time + 0.5f;
                    swerveCooldownEnd = Time.time + 2.5f;
                }
                break;
        }
    }

    // ------------------------------------------------------------------
    // Comportamientos por perfil
    // ------------------------------------------------------------------

    private void UpdateRandomEvents()
    {
        float dt = Time.deltaTime;

        if (currentSpeed > 2f && Time.time >= suddenBrakeUntil
            && Random.value < profile.suddenBrakeChancePerSec * dt)
            suddenBrakeUntil = Time.time + profile.suddenBrakeDuration;

        if (Time.time >= distractedUntil && Random.value < profile.distractionChancePerSec * dt)
            distractedUntil = Time.time + profile.distractionDuration;
    }

    private void TryStartOvertake()
    {
        if (!profile.overtakesOnYellow || state != DriveState.Driving)
            return;

        LucesSemaforo light = currentWaypoint.trafficLight;
        if (light == null || light.currentState != LucesSemaforo.LightState.Yellow)
            return;

        float distToLine = FlatDistance(transform.position, currentWaypoint.transform.position);
        if (distToLine > overtakeTriggerRange)
            return;

        if (CountVehiclesAhead(distToLine + 1f) < profile.minCarsToOvertake)
            return;

        state = DriveState.Overtaking;
        overtakeLine = currentWaypoint;
        overtakePassedLine = false;
        overtakeStartTime = Time.time;
        perceivedObstacle = false;
        rawObstacle = false;
    }

    private void UpdateFlee()
    {
        if (!profile.fleesAccidents || state == DriveState.Overtaking)
            return;

        float r2 = profile.fleeRadius * profile.fleeRadius;
        foreach (VehicleAI accident in ActiveAccidents)
        {
            if (accident == null || accident == this) continue;
            if ((accident.transform.position - transform.position).sqrMagnitude <= r2)
            {
                state = DriveState.Fleeing;
                fleeUntil = Time.time + 3f;
                return;
            }
        }

        if (state == DriveState.Fleeing && Time.time > fleeUntil)
            state = DriveState.Driving;
    }

    // ------------------------------------------------------------------
    // Choques
    // ------------------------------------------------------------------

    private void OnTriggerEnter(Collider other)
    {
        VehicleAI v = other.GetComponentInParent<VehicleAI>();
        if (v == null || v == this) return;
        if (Time.time - spawnTime < spawnGraceTime || Time.time - v.spawnTime < v.spawnGraceTime) return;

        if (state != DriveState.Crashed && v.state != DriveState.Crashed)
        {
            if (GameManager.Instance != null)
            {
                int actualPenalty = GameManager.Instance.RegisterCrash();
                Vector3 impactPos = (transform.position + v.transform.position) * 0.5f;
                GameManager.Instance.SpawnFloatingText(
                    impactPos,
                    $"¡CHOQUE! -{actualPenalty}",
                    GameManager.Instance.crashGlowColor
                );
            }
        }

        Crash();
        v.Crash();
    }

    public void Crash()
    {
        if (state == DriveState.Crashed) return;

        state = DriveState.Crashed;
        currentSpeed = 0f;

        if (indicatorRenderer != null)
            indicatorRenderer.gameObject.SetActive(false);
        if (crashIconObject != null)
            crashIconObject.SetActive(true);

        if (!ActiveAccidents.Contains(this)) ActiveAccidents.Add(this);
        StartCoroutine(CrashRoutine());
    }

    private IEnumerator CrashRoutine()
    {
        float end = Time.time + crashDuration;
        bool on = true;
        while (Time.time < end)
        {
            foreach (Light l in hazardLights)
                if (l != null) l.enabled = on;
            on = !on;
            yield return new WaitForSeconds(hazardBlinkInterval);
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        ActiveAccidents.Remove(this);
    }

    // ------------------------------------------------------------------
    // Utilidades
    // ------------------------------------------------------------------

    private void UpdateBrakeLights(bool braking)
    {
        for (int i = 0; i < brakeLights.Count; i++)
        {
            if (brakeLights[i] != null)
                brakeLights[i].intensity = braking ? brakeLightBase[i] * brakeLightMultiplier : brakeLightBase[i];
        }
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName) return child;
            Transform found = FindChildRecursive(child, childName);
            if (found != null) return found;
        }
        return null;
    }

    // Dibuja los sensores en la vista de Escena
    private void OnDrawGizmosSelected()
    {
        Vector3 origin = rayOrigin != null ? rayOrigin.position : transform.position + Vector3.up * 0.5f;
        Gizmos.color = state == DriveState.Crashed ? Color.black
                     : state == DriveState.Overtaking ? Color.red
                     : state == DriveState.Fleeing ? new Color(1f, 0.5f, 0f)
                     : Color.magenta;
        Gizmos.DrawLine(origin, origin + transform.forward * detectionDistance);

        if (profile != null && profile.watchesRear)
        {
            Gizmos.color = Color.cyan;
            Vector3 rear = Application.isPlaying ? RearOrigin : transform.position - transform.forward * 3f + Vector3.up;
            Gizmos.DrawLine(rear, rear - transform.forward * profile.rearDetectionDistance);
        }
    }
}
