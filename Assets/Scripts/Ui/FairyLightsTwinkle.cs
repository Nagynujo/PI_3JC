using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pisca-pisca leve para luzes de UI (sem alocações, apenas altera alpha/escala suavemente).
/// </summary>
public class FairyLightsTwinkle : MonoBehaviour
{
    [SerializeField] private Graphic[] luzes;
    [SerializeField] private float velocidade = 2.2f;
    [SerializeField, Range(0f, 1f)] private float alphaMin = 0.35f;
    [SerializeField, Range(0f, 1f)] private float alphaMax = 1f;

    private Color[] coresBase;

    private void Awake()
    {
        if (luzes == null || luzes.Length == 0)
            luzes = GetComponentsInChildren<Graphic>(true);

        coresBase = new Color[luzes.Length];
        for (int i = 0; i < luzes.Length; i++)
        {
            if (luzes[i] != null)
                coresBase[i] = luzes[i].color;
        }
    }

    private void Update()
    {
        if (luzes == null || luzes.Length == 0) return;

        float t = Time.unscaledTime * velocidade;
        for (int i = 0; i < luzes.Length; i++)
        {
            Graphic g = luzes[i];
            if (g == null) continue;

            float wave = 0.5f + 0.5f * Mathf.Sin(t + i * 1.37f);
            Color c = coresBase[i];
            c.a = Mathf.Lerp(alphaMin, alphaMax, wave);
            g.color = c;
        }
    }
}
