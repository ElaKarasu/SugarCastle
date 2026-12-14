using UnityEngine;

// Kalenin iki kanatli kapisi. Acilinca iceriden sicak bir isik gelir.
public class CastleGate : MonoBehaviour
{
    public Transform leftLeaf;
    public Transform rightLeaf;
    public Light insideLight;
    public float openAngle = 110f;
    public float openTime = 1.2f;
    public float lightIntensity = 25f;

    bool open;
    float amount;

    public void SetOpen(bool newOpen)
    {
        open = newOpen;
    }

    void Update()
    {
        amount = Mathf.MoveTowards(amount, open ? 1f : 0f, Time.deltaTime / openTime);
        float smooth = Mathf.SmoothStep(0f, 1f, amount);
        leftLeaf.localRotation = Quaternion.Euler(0f, openAngle * smooth, 0f);
        rightLeaf.localRotation = Quaternion.Euler(0f, -openAngle * smooth, 0f);
        insideLight.intensity = lightIntensity * smooth;
    }
}
