using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Oyunun sonundaki balo: herkes kalenin onunde dans eder, kamera etraflarinda doner.
public class DanceParty : MonoBehaviour
{
    public RuntimeAnimatorController princessDance;
    public RuntimeAnimatorController soldierDance;
    public Material confettiMaterial;
    public Mesh confettiMesh;

    public float introTime = 13f;
    public float princessTurnTime = 9f;
    public float togetherTime = 9f;

    static readonly Vector3 Center = new Vector3(0f, 0f, 10f);
    static readonly Vector3 PrincessSpot = new Vector3(0f, 1f, 9.2f);
    static readonly Vector3[] SoldierSpots = { new Vector3(-3.4f, 1f, 10.2f), new Vector3(3.4f, 1f, 10.2f) };
    static readonly Vector3[] SweetSpots =
    {
        new Vector3(-6.6f, 0.5f, 9f), new Vector3(6.6f, 0.5f, 9f), new Vector3(-5.2f, 0.5f, 12f),
        new Vector3(5.2f, 0.5f, 12f), new Vector3(1.7f, 0.5f, 12.4f)
    };

    Transform player;
    Vector3 playerScale;
    Sweet[] sweets;
    Vector3[] sweetScales;
    SoldierAI[] soldiers;

    Animator princess;
    Animator[] guards;
    ParticleSystem rain;
    ParticleSystem cannon;
    Transform cam;
    Vector3 lookPoint;
    Light[] spots;

    void Start()
    {
        // Kaleye girerken kuculmeden once gercek boylari hatirlar.
        player = GameObject.FindWithTag("Player").transform;
        playerScale = player.localScale;
        sweets = FindObjectsByType<Sweet>(FindObjectsSortMode.None);
        sweetScales = new Vector3[sweets.Length];
        for (int i = 0; i < sweets.Length; i++) sweetScales[i] = sweets[i].transform.localScale;
        soldiers = FindObjectsByType<SoldierAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    public void Begin()
    {
        Time.timeScale = 1f;
        GameAudio.PlayMusic("PartyMusic");
        PrepareMap();
        PlaceEveryone();
        CreateLights();
        rain = CreateConfetti("ConfettiRain", true);
        cannon = CreateConfetti("ConfettiCannon", false);
        StartCoroutine(PartyRoutine());
        StartCoroutine(CannonRoutine());
    }

    void PrepareMap()
    {
        cam = Camera.main.transform;
        cam.GetComponent<CameraFollow>().enabled = false;

        // Dans pisti bos kalsin: onundeki calilar ve ikonlar kalkar, kopru iner.
        foreach (string hedge in new[] { "Hedge_3", "Hedge_4" })
        {
            GameObject go = GameObject.Find(hedge);
            if (go != null) go.SetActive(false);
        }
        PowerUps powers = FindAnyObjectByType<PowerUps>();
        if (powers != null) powers.StopAllCoroutines();
        foreach (PowerUp item in FindObjectsByType<PowerUp>(FindObjectsSortMode.None)) Destroy(item.gameObject);
        foreach (CandyBall ball in FindObjectsByType<CandyBall>(FindObjectsSortMode.None)) Destroy(ball.gameObject);

        BridgeLever lever = FindAnyObjectByType<BridgeLever>();
        if (lever != null)
        {
            lever.StopAllCoroutines();
            Vector3 position = lever.bridge.position;
            lever.bridge.position = new Vector3(position.x, 0f, position.z);
            lever.gameObject.SetActive(false);
        }

        CastleGate gate = FindAnyObjectByType<CastleGate>();
        if (gate != null) gate.SetOpen(true);
    }

    void PlaceEveryone()
    {
        Quaternion facing = Quaternion.Euler(0f, 180f, 0f);

        player.GetComponent<PlayerMove>().enabled = false;
        player.GetComponent<NavMeshAgent>().enabled = false;
        player.GetComponent<Rigidbody>().isKinematic = true;
        player.SetPositionAndRotation(PrincessSpot, facing);
        player.localScale = playerScale;
        PrincessAnim princessAnim = player.GetComponentInChildren<PrincessAnim>();
        princessAnim.enabled = false;
        princess = SetDancer(princessAnim.gameObject, princessDance);

        guards = new Animator[soldiers.Length];
        for (int i = 0; i < soldiers.Length; i++)
        {
            SoldierAI soldier = soldiers[i];
            soldier.gameObject.SetActive(true);
            soldier.ResetSoldier(1f);
            soldier.StopAllCoroutines();
            soldier.enabled = false;
            soldier.GetComponent<NavMeshAgent>().enabled = false;
            soldier.transform.SetPositionAndRotation(SoldierSpots[i % SoldierSpots.Length], facing);
            SoldierAnim anim = soldier.GetComponentInChildren<SoldierAnim>();
            anim.enabled = false;
            guards[i] = SetDancer(anim.gameObject, soldierDance);
        }

        for (int i = 0; i < sweets.Length; i++)
        {
            sweets[i].enabled = false;
            sweets[i].GetComponent<NavMeshAgent>().enabled = false;
            sweets[i].transform.SetPositionAndRotation(SweetSpots[i % SweetSpots.Length], facing);
            sweets[i].transform.localScale = sweetScales[i];
            sweets[i].GetComponent<SweetAnim>().Dancing = true;
        }
    }

    static Animator SetDancer(GameObject model, RuntimeAnimatorController controller)
    {
        Animator animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.speed = 1f;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return animator;
    }

    IEnumerator PartyRoutine()
    {
        // Kamera arkadan baslar, bir bucuk tur atip onde durur.
        lookPoint = Center + Vector3.up * 1.6f;
        for (float time = 0f; time < introTime; time += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, time / introTime);
            cam.position = OrbitPoint(t * 540f);
            cam.LookAt(lookPoint);
            yield return null;
        }

        while (true)
        {
            // Askerlerin kisa danslari ikiser kez oynar.
            yield return Turn("Dance1", null, princessTurnTime);
            yield return Turn(null, "Dance1", 8.2f);
            yield return Turn("Dance2", null, princessTurnTime);
            yield return Turn(null, "Dance2", 10f);
            // Hep birlikte: prenses ikinci dansinin devamini yapar.
            yield return Turn("Dance2", "Dance1", togetherTime, princessTurnTime);
        }
    }

    // Sirasi gelen dans eder, digerleri yerinde durur.
    IEnumerator Turn(string princessMove, string soldierMove, float duration, float princessStart = 0f)
    {
        FireCannons();
        Play(princess, princessMove, princessStart);
        foreach (Animator guard in guards) Play(guard, soldierMove, 0f);

        bool together = princessMove != null && soldierMove != null;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float sway = Mathf.Sin(time * 0.7f);
            Vector3 target;
            Vector3 look;
            if (together)
            {
                target = OrbitPoint(180f + sway * 55f);
                look = Center + Vector3.up * 1.6f;
            }
            else if (princessMove != null)
            {
                target = new Vector3(sway * 3f, 2.6f, 3.2f);
                look = new Vector3(0f, 1.7f, 9.2f);
            }
            else
            {
                target = new Vector3(sway * 4f, 3.2f, 0.8f);
                look = new Vector3(0f, 1.5f, 10f);
            }
            cam.position = Vector3.Lerp(cam.position, target, Time.deltaTime * 2f);
            lookPoint = Vector3.Lerp(lookPoint, look, Time.deltaTime * 2f);
            cam.LookAt(lookPoint);
            yield return null;
        }
    }

    static void Play(Animator animator, string move, float startTime)
    {
        animator.CrossFadeInFixedTime(move ?? "Idle", 0.3f, 0, startTime);
    }

    // 0 derece arkada (kale tarafi), 180 onde. Arkada kaleye girmesin diye yakindan gecer.
    static Vector3 OrbitPoint(float degrees)
    {
        float angle = degrees * Mathf.Deg2Rad;
        float depth = Mathf.Cos(angle);
        float front = Mathf.Clamp01(0.5f - depth * 0.5f);
        return Center + new Vector3(Mathf.Sin(angle) * 10.5f, Mathf.Lerp(3.6f, 4.4f, front), depth * (depth > 0f ? 4.3f : 10.5f));
    }

    void Update()
    {
        if (spots == null) return;
        // Renkli spotlar pistin ustunde gezer.
        for (int i = 0; i < spots.Length; i++)
        {
            float time = Time.time * 1.3f + i * 1.6f;
            Vector3 target = Center + new Vector3(Mathf.Sin(time) * 5f, 0f, Mathf.Cos(time * 0.8f) * 2.5f);
            spots[i].transform.LookAt(target);
        }
    }

    void CreateLights()
    {
        // Gunes biraz kisilir, aksam balosu havasi olur.
        foreach (Light sun in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (sun.type != LightType.Directional) continue;
            sun.intensity *= 0.6f;
            sun.color = new Color(1f, 0.82f, 0.9f);
        }

        spots = new Light[4];
        for (int i = 0; i < spots.Length; i++)
        {
            Light spot = new GameObject("PartyLight").AddComponent<Light>();
            spot.transform.SetParent(transform, false);
            spot.transform.position = new Vector3(-7.5f + i * 5f, 9f, 5f);
            spot.type = LightType.Spot;
            spot.color = Color.Lerp(UiKit.Candy[i], UiKit.Candy[i] * UiKit.Candy[i], 0.8f);
            spot.range = 18f;
            spot.spotAngle = 38f;
            spot.intensity = 70f;
            spots[i] = spot;
        }
    }

    ParticleSystem CreateConfetti(string objectName, bool falling)
    {
        ParticleSystem system = new GameObject(objectName).AddComponent<ParticleSystem>();
        system.Stop();
        system.transform.SetParent(transform, false);

        ParticleSystem.MainModule main = system.main;
        main.loop = falling;
        main.playOnAwake = false;
        main.maxParticles = 1500;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = falling ? 7f : 4.5f;
        main.startSpeed = falling ? new ParticleSystem.MinMaxCurve(0f, 0.5f) : new ParticleSystem.MinMaxCurve(8f, 15f);
        main.gravityModifier = falling ? 0.06f : 0.55f;
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(0.1f, 0.2f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(0.16f, 0.3f);
        main.startSizeZ = 1f;
        main.startRotation3D = true;
        ParticleSystem.MinMaxCurve anyAngle = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationX = main.startRotationY = main.startRotationZ = anyAngle;

        // Her parca seker renklerinden birini alir.
        Gradient gradient = new Gradient { mode = GradientMode.Fixed };
        GradientColorKey[] keys = new GradientColorKey[UiKit.Candy.Length];
        for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(UiKit.Candy[i], (i + 1f) / keys.Length);
        gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = falling ? 70f : 0f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = falling ? ParticleSystemShapeType.Box : ParticleSystemShapeType.Cone;
        if (falling)
        {
            shape.position = Center + Vector3.up * 11f;
            shape.scale = new Vector3(22f, 0.5f, 14f);
        }
        else
        {
            shape.angle = 20f;
            shape.radius = 0.2f;
        }

        ParticleSystem.LimitVelocityOverLifetimeModule drag = system.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.dampen = 0f;
        drag.drag = falling ? 0.5f : 1.1f;

        ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        spin.x = spin.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
        spin.z = new ParticleSystem.MinMaxCurve(-2f, 2f);

        ParticleSystem.NoiseModule noise = system.noise;
        noise.enabled = true;
        noise.strength = 0.5f;

        ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = confettiMesh;
        renderer.sharedMaterial = confettiMaterial;
        renderer.alignment = ParticleSystemRenderSpace.World;

        if (falling) system.Play();
        return system;
    }

    IEnumerator CannonRoutine()
    {
        yield return new WaitForSeconds(0.6f);
        while (true)
        {
            FireCannons();
            yield return new WaitForSeconds(Random.Range(2.5f, 4f));
        }
    }

    // Pistin iki yanindan konfeti patlatir.
    void FireCannons()
    {
        GameAudio.Play("Confetti", 0.6f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 position = new Vector3(side * 8.5f, 0.6f, 11f);
            cannon.transform.SetPositionAndRotation(position, Quaternion.LookRotation(new Vector3(-side * 0.45f, 1f, -0.15f)));
            cannon.Emit(90);
            Sparkles.Burst(position + Vector3.up, UiKit.Candy[side < 0 ? 0 : 1]);
        }
    }
}
