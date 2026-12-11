using System.Collections;
using UnityEngine;

public class BridgeLever : MonoBehaviour
{
    public Transform player;
    public Transform bridge;
    public GameObject gapObstacle;
    public float interactDistance = 2f;
    public float raiseHeight = 3f;
    public float moveTime = 1f;

    bool isUp;
    bool moving;
    Vector3 downPos;

    void Start()
    {
        downPos = bridge.position;
        gapObstacle.SetActive(false);
    }

    void Update()
    {
        if (moving) return;
        if (Vector3.Distance(player.position, transform.position) > interactDistance) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            isUp = !isUp;

            if (isUp) gapObstacle.SetActive(true);

            Vector3 target = isUp ? downPos + Vector3.up * raiseHeight : downPos;
            StartCoroutine(MoveBridge(target));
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