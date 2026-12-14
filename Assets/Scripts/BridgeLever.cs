using System.Collections;
using UnityEngine;

public class BridgeLever : MonoBehaviour
{
    public Transform player;
    public Transform bridge;
    public GameObject gapObstacle;
    public SoldierAI[] soldiers;
    public float interactDistance = 2f;
    public float raiseHeight = 3f;
    public float moveTime = 1f;

    bool isUp;
    bool moving;
    Vector3 downPos;

    public bool IsUp
    {
        get { return isUp; }
    }

    // Prenses yeterince yakinsa ve kopru hareket etmiyorsa true olur.
    public bool CanUse
    {
        get
        {
            if (moving || GameManager.Instance.Waiting || GameManager.Instance.Entering) return false;
            return Vector3.Distance(player.position, transform.position) <= interactDistance;
        }
    }

    void Start()
    {
        downPos = bridge.position;
        gapObstacle.SetActive(false);
    }

    void Update()
    {
        if (!CanUse) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            isUp = !isUp;
            GameAudio.Play("Lever");

            if (isUp)
            {
                DropSoldiers();
                gapObstacle.SetActive(true);
            }

            Vector3 target = isUp ? downPos + Vector3.up * raiseHeight : downPos;
            StartCoroutine(MoveBridge(target));
        }
    }

    void DropSoldiers()
    {
        foreach (SoldierAI soldier in soldiers)
        {
            Vector3 offset = soldier.transform.position - downPos;
            if (Mathf.Abs(offset.x) < 1.7f && Mathf.Abs(offset.z) < 2.5f)
            {
                soldier.FallIntoRiver(downPos);
            }
        }
    }

    IEnumerator MoveBridge(Vector3 target)
    {
        moving = true;
        Vector3 start = bridge.position;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / moveTime;
            bridge.position = Vector3.Lerp(start, target, t);
            yield return null;
        }

        if (!isUp) gapObstacle.SetActive(false);
        moving = false;
    }
}