using UnityEngine;

namespace PI3JC.Scenario
{
    /// <summary>
    /// Alterna a emissao dos dois grupos de lampadas opacas (Mat_Bulb_A e Mat_Bulb_B)
    /// para criar o efeito de pisca-pisca na Unity.
    /// </summary>
    public class FairyLightsBlink : MonoBehaviour
    {
        [Header("Materiais das Lampadas")]
        public Material materialGroupA;
        public Material materialGroupB;

        [Header("Configuracao do Pisca")]
        [ColorUsage(false, true)]
        public Color emissionColorOn = new Color(1.0f, 0.82f, 0.42f, 1.0f) * 2.2f;
        public float intervalSeconds = 0.75f;
        public bool smoothPulse = true;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private float _timer;
        private bool _groupAOn = true;

        private void Start()
        {
            if (materialGroupA != null) materialGroupA.EnableKeyword("_EMISSION");
            if (materialGroupB != null) materialGroupB.EnableKeyword("_EMISSION");
            ApplyEmission(1f, 0f);
        }

        private void Update()
        {
            if (materialGroupA == null && materialGroupB == null) return;

            if (smoothPulse)
            {
                float t = Mathf.PingPong(Time.time / Mathf.Max(0.1f, intervalSeconds), 1f);
                ApplyEmission(t, 1f - t);
            }
            else
            {
                _timer += Time.deltaTime;
                if (_timer >= intervalSeconds)
                {
                    _timer = 0f;
                    _groupAOn = !_groupAOn;
                    ApplyEmission(_groupAOn ? 1f : 0f, _groupAOn ? 0f : 1f);
                }
            }
        }

        private void ApplyEmission(float weightA, float weightB)
        {
            if (materialGroupA != null)
                materialGroupA.SetColor(EmissionColorId, emissionColorOn * weightA);
            if (materialGroupB != null)
                materialGroupB.SetColor(EmissionColorId, emissionColorOn * weightB);
        }
    }
}
