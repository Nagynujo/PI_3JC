using UnityEngine;

namespace PI3JC.Scenario
{
    [RequireComponent(typeof(StationBase))]
    public sealed class StationToolAnimation : MonoBehaviour
    {
        [SerializeField] private Transform ferramenta;

        [Header("Corte")]
        [SerializeField] private Vector3 bordaDaFaca = new Vector3(-0.16f, 0f, 0.09f);
        [SerializeField, Min(0f)] private float alturaDoGolpe = 0.18f;

        [Header("Moagem (no espaço local do almofariz)")]
        [SerializeField] private Vector3 centroDoGiro = new Vector3(0f, -0.052f, 0f);
        [SerializeField, Min(0f)] private float raioDoGiro = 0.021f;

        private StationBase estacao;
        private Vector3 posicaoDeRepouso;
        private Quaternion rotacaoDeRepouso;
        private Vector3 posicaoDeTrabalho;
        private Quaternion rotacaoDeTrabalho;
        private float peso;

        private void Awake()
        {
            estacao = GetComponent<StationBase>();
            if (ferramenta == null) return;

            posicaoDeRepouso = ferramenta.localPosition;
            rotacaoDeRepouso = ferramenta.localRotation;
        }

        private void LateUpdate()
        {
            if (ferramenta == null) return;

            bool processando = estacao.isActiveAndEnabled && estacao.estaProcessando && estacao.itemAtual != null;
            if (processando)
            {
                if (estacao.tipoAceito == ProcessType.Cortar)
                    PosarFaca();
                else
                    PosarPilao();
            }

            if (!processando && peso <= 0f) return;

            float transicao = processando ? 0.14f : 0.22f;
            peso = Mathf.MoveTowards(peso, processando ? 1f : 0f, Time.deltaTime / transicao);
            float suavizado = Mathf.SmoothStep(0f, 1f, peso);
            ferramenta.SetLocalPositionAndRotation(
                Vector3.Lerp(posicaoDeRepouso, posicaoDeTrabalho, suavizado),
                Quaternion.Slerp(rotacaoDeRepouso, rotacaoDeTrabalho, suavizado));
        }

        private void PosarFaca()
        {
            Bounds ingrediente = estacao.itemAtual.GetComponent<MeshRenderer>().bounds;
            float fase = estacao.TempoDecorrido * (2.6f * 2f * Mathf.PI);
            float altura = 0.5f + 0.5f * Mathf.Cos(fase);
            Vector3 contato = ingrediente.center;
            contato.y = Mathf.Lerp(
                ingrediente.min.y + Mathf.Max(0.02f, ingrediente.size.y * 0.48f),
                ingrediente.max.y + alturaDoGolpe,
                altura);

            // Vira a lâmina e posiciona o fio, em vez do pivô da faca, sobre o ingrediente.
            rotacaoDeTrabalho = rotacaoDeRepouso * Quaternion.AngleAxis(90f, Vector3.right);
            Vector3 deslocamentoDaBorda = rotacaoDeTrabalho * Vector3.Scale(bordaDaFaca, ferramenta.localScale);
            posicaoDeTrabalho = ferramenta.parent.InverseTransformPoint(contato) - deslocamentoDaBorda;
        }

        private void PosarPilao()
        {
            float angulo = estacao.TempoDecorrido * 540f;
            Quaternion giro = Quaternion.AngleAxis(angulo, Vector3.up);
            // O pivô está na ponta do pilão, que percorre o interior do almofariz.
            posicaoDeTrabalho = centroDoGiro + giro * (Vector3.right * raioDoGiro);
            rotacaoDeTrabalho = giro * Quaternion.AngleAxis(-8f, Vector3.forward);
        }

        private void OnDisable()
        {
            if (ferramenta != null && peso > 0f)
                ferramenta.SetLocalPositionAndRotation(posicaoDeRepouso, rotacaoDeRepouso);
            peso = 0f;
        }
    }
}
