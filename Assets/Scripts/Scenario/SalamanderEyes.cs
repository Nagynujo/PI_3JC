using UnityEngine;

namespace PI3JC.Scenario
{
    public class SalamanderEyes : MonoBehaviour
    {
        [SerializeField] private Transform bruna;
        [SerializeField] private Transform[] eyes;
        [SerializeField] private float targetHeight = 0.6f;
        [SerializeField, Min(0f)] private float turnSpeed = 360f;

        // A pupila está pintada no topo da malha, ligeiramente deslocada para -X.
        private static readonly Vector3 PupilDirection = new Vector3(-0.28f, 1f, 0f);
        private Quaternion[] restRotations;

        private void Awake()
        {
            restRotations = new Quaternion[eyes.Length];
            for (int i = 0; i < eyes.Length; i++)
            {
                if (eyes[i] != null)
                    restRotations[i] = eyes[i].localRotation;
            }
        }

        private void LateUpdate()
        {
            if (bruna == null) return;

            Vector3 target = bruna.position + Vector3.up * targetHeight;
            float turnStep = turnSpeed * Time.deltaTime;
            for (int i = 0; i < eyes.Length; i++)
            {
                Transform eye = eyes[i];
                if (eye == null) continue;

                Vector3 direction = eye.parent.InverseTransformVector(target - eye.position);
                if (direction.sqrMagnitude < 0.000001f) continue;

                Quaternion restRotation = restRotations[i];
                Vector3 pupilAtRest = restRotation * Vector3.Scale(PupilDirection, eye.localScale);
                Quaternion rotation = Quaternion.FromToRotation(pupilAtRest, direction) * restRotation;
                eye.localRotation = Quaternion.RotateTowards(eye.localRotation, rotation, turnStep);
            }
        }
    }
}
