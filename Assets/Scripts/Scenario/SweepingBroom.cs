using UnityEngine;

namespace PI3JC.Scenario
{
    /// <summary>
    /// Anima uma vassoura decorativa varrendo o chão suavemente, sem interação.
    /// </summary>
    public class SweepingBroom : MonoBehaviour
    {
        [Header("Movimento de Varredura")]
        [SerializeField, Min(0f)] private float sweepSpeed = 2.4f;
        [SerializeField, Min(0f)] private float sweepDistance = 0.22f;
        [SerializeField, Min(0f)] private float sweepAngle = 16f;
        [SerializeField, Min(0f)] private float tiltAngle = 5f;
        [SerializeField, Min(0f)] private float liftHeight = 0.035f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 baseLocalPosition;
        private Quaternion baseLocalRotation;
        private Vector3 sweepAxis;

        private void Awake()
        {
            baseLocalPosition = transform.localPosition;
            baseLocalRotation = transform.localRotation;

            // Define um eixo horizontal perpendicular à orientação atual para varrer de um lado ao outro.
            Vector3 forward = baseLocalRotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.right;
            sweepAxis = Vector3.Cross(Vector3.up, forward.normalized).normalized;
        }

        private void Update()
        {
            float t = Time.time * sweepSpeed + phaseOffset;
            float sway = Mathf.Sin(t);
            float lift = 0.5f * (1f - Mathf.Cos(2f * t));

            transform.localPosition = baseLocalPosition
                + sweepAxis * (sway * sweepDistance)
                + Vector3.up * (lift * liftHeight);

            Quaternion yaw = Quaternion.AngleAxis(sway * sweepAngle, Vector3.up);
            Quaternion tilt = Quaternion.AngleAxis(Mathf.Cos(t) * tiltAngle, sweepAxis);
            transform.localRotation = yaw * tilt * baseLocalRotation;
        }
    }
}
