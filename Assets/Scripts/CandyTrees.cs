using UnityEngine;

// Bahcedeki agaclarin ayarlari. Ruzgar hemen degisir;
// digerleri icin Inspector'daki "Rebuild Trees" butonuna bas.
[ExecuteAlways]
public class CandyTrees : MonoBehaviour
{
    [Range(0f, 3f)] public float windStrength = 1f;

    // 0: modelin kendi hali, 1: yandan basik agaclar onden gorundugu kadar dolgun.
    [Range(0f, 1f)] public float fullness = 1f;

    [Header("Rainbow guardians")]
    [Range(4f, 20f)] public float rainbowHeight = 10f;

    [Header("Other trees")]
    [Range(0, 15)] public int countPerType = 6;
    [Range(1f, 8f)] public float minHeight = 3.5f;
    [Range(1f, 8f)] public float maxHeight = 5f;
    public int seed = 3;

    static readonly int WindId = Shader.PropertyToID("_CandyWindStrength");

    void OnEnable()
    {
        ApplyWind();
    }

    void OnValidate()
    {
        ApplyWind();
    }

    void ApplyWind()
    {
        Shader.SetGlobalFloat(WindId, windStrength);
    }
}
