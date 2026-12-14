using UnityEngine;

// Haritada suzulen guc ikonu. Prenses yaklasinca alinir, alinmazsa kaybolur.
public class PowerUp : MonoBehaviour
{
    const float Size = 1.7f;
    const float CollectDistance = 1.4f;

    PowerUps owner;
    PowerType type;
    Transform player;
    SpriteRenderer icon;
    Vector3 ground;
    float baseScale;
    float age;
    float stayTime;

    public void Setup(PowerUps newOwner, PowerType newType, Vector3 spot, Transform newPlayer, float newStayTime)
    {
        owner = newOwner;
        type = newType;
        ground = spot;
        player = newPlayer;
        stayTime = newStayTime;

        icon = gameObject.AddComponent<SpriteRenderer>();
        icon.sprite = owner.GetIcon(type);
        baseScale = Size / icon.sprite.bounds.size.x;
        transform.localScale = Vector3.zero;
        LateUpdate();
    }

    void Update()
    {
        // Kart acilirken oyun donuktur, o sirada alinmaz.
        if (Time.timeScale == 0f || GameManager.Instance.Entering) return;
        age += Time.deltaTime;

        Vector3 toPlayer = player.position - ground;
        toPlayer.y = 0f;
        if (toPlayer.magnitude < CollectDistance)
        {
            GameAudio.Play("Power");
            owner.Collect(type);
            Destroy(gameObject);
        }
        else if (age > stayTime)
        {
            Destroy(gameObject);
        }
    }

    void LateUpdate()
    {
        // Kameraya bakar, asagi yukari suzulur, hafifce buyuyup kuculur.
        transform.rotation = Camera.main.transform.rotation;
        transform.position = ground + Vector3.up * (1.4f + Mathf.Sin(age * 3f) * 0.2f);

        float appear = Mathf.SmoothStep(0f, 1f, age / 0.4f);
        float pulse = 1f + Mathf.Sin(age * 5f) * 0.06f;
        transform.localScale = Vector3.one * (baseScale * appear * pulse);

        // Son 3 saniyede yanip soner.
        float left = stayTime - age;
        icon.enabled = left > 3f || Mathf.Repeat(left, 0.4f) > 0.15f;
    }
}
