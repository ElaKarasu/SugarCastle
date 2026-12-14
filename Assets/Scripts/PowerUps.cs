using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public enum PowerType { Invisible, SlowSoldiers }

// Gucleri haritaya rastgele cikarir, alininca karti gosterir ve etkiyi baslatir.
public class PowerUps : MonoBehaviour
{
    static PowerUps instance;

    [Header("Effects")]
    public float duration = 5f;
    [Range(0.1f, 1f)] public float soldierSlowAmount = 0.4f;

    [Header("Spawning")]
    public float minWait = 8f;
    public float maxWait = 15f;
    public float stayTime = 12f;

    [Header("Set by Tools > Create Power Ups")]
    public Sprite invisibleIcon;
    public Sprite slowIcon;
    public Material ghostMaterial;
    public Material slowSoldierMaterial;
    public PowerCard card;

    Transform player;
    Renderer[] princess;
    Material[][] princessMaterials;
    bool ghostShown;
    float invisibleUntil;
    float slowUntil;
    bool showingCard;

    public static bool PlayerInvisible
    {
        get { return instance != null && Time.time < instance.invisibleUntil; }
    }

    public static bool SoldiersSlowed
    {
        get { return instance != null && Time.time < instance.slowUntil; }
    }

    public static Material SlowSoldierMaterial
    {
        get { return instance.slowSoldierMaterial; }
    }

    // Askerlerin hizi bununla carpilir.
    public static float SoldierSpeed
    {
        get { return SoldiersSlowed ? instance.soldierSlowAmount : 1f; }
    }

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        princess = player.GetComponentsInChildren<SkinnedMeshRenderer>();
        princessMaterials = new Material[princess.Length][];
        for (int i = 0; i < princess.Length; i++) princessMaterials[i] = princess[i].sharedMaterials;

        StartCoroutine(SpawnRoutine());
    }

    void Update()
    {
        float invisibleLeft = invisibleUntil - Time.time;
        float slowLeft = slowUntil - Time.time;

        // Son saniyede yanip soner: "bitiyor!"
        bool ghost = invisibleLeft > 1f || (invisibleLeft > 0f && Mathf.Repeat(invisibleLeft, 0.25f) > 0.12f);
        if (ghost != ghostShown) ShowGhost(ghost);

        card.ShowTimer(PowerType.Invisible, invisibleLeft / duration);
        card.ShowTimer(PowerType.SlowSoldiers, slowLeft / duration);
    }

    // Yakalaninca ve yeni turda etkiler biter.
    public static void ClearEffects()
    {
        if (instance == null) return;
        instance.invisibleUntil = 0f;
        instance.slowUntil = 0f;
    }

    public Sprite GetIcon(PowerType type)
    {
        return type == PowerType.Invisible ? invisibleIcon : slowIcon;
    }

    public void Collect(PowerType type)
    {
        if (!showingCard) StartCoroutine(CollectRoutine(type));
    }

    IEnumerator CollectRoutine(PowerType type)
    {
        // Kart ekrandayken oyun donar.
        showingCard = true;
        Time.timeScale = 0f;

        if (type == PowerType.Invisible)
            yield return card.Show(type, invisibleIcon, "INVISIBLE!", "Soldiers can't see you\nfor " + duration + " seconds");
        else
            yield return card.Show(type, slowIcon, "SLOW DOWN!", "Soldiers are slow\nfor " + duration + " seconds");

        Time.timeScale = 1f;
        showingCard = false;

        if (type == PowerType.Invisible) invisibleUntil = Time.time + duration;
        else slowUntil = Time.time + duration;
        GameManager.Instance.PowerUsed(type);
    }

    IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minWait, maxWait));
            if (GameManager.Instance.Waiting || !TryFindSpot(out Vector3 spot)) continue;

            PowerType type = Random.value < 0.5f ? PowerType.Invisible : PowerType.SlowSoldiers;
            PowerUp item = new GameObject("PowerUp_" + type).AddComponent<PowerUp>();
            item.Setup(this, type, spot, player, stayTime);

            // Ayni anda sadece bir tane olsun.
            while (item != null) yield return null;
        }
    }

    bool TryFindSpot(out Vector3 spot)
    {
        NavMeshPath path = new NavMeshPath();
        for (int i = 0; i < 30; i++)
        {
            Vector3 random = new Vector3(Random.Range(-13f, 13f), 0f, Random.Range(-18f, 14f));
            bool nearRiver = random.z > 0.5f && random.z < 7.5f;
            if (nearRiver || !NavMesh.SamplePosition(random, out NavMeshHit hit, 1f, NavMesh.AllAreas)) continue;

            Vector3 toPlayer = hit.position - player.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude < 6f) continue;

            // Prenses oraya gercekten gidebiliyor mu?
            if (NavMesh.CalculatePath(player.position, hit.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete)
            {
                spot = hit.position;
                return true;
            }
        }
        spot = Vector3.zero;
        return false;
    }

    void ShowGhost(bool ghost)
    {
        ghostShown = ghost;
        for (int i = 0; i < princess.Length; i++)
        {
            Material[] materials = (Material[])princessMaterials[i].Clone();
            if (ghost)
            {
                for (int m = 0; m < materials.Length; m++) materials[m] = ghostMaterial;
            }
            princess[i].sharedMaterials = materials;
        }
    }
}
