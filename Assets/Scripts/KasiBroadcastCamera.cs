using UnityEngine;

namespace KasiStreetFootball
{
    public class KasiBroadcastCamera : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private Vector3 elevatedSideOffset = new Vector3(16f, 12f, -3f);
        [SerializeField] private float followSmoothTime = 0.35f;
        [SerializeField] private float rotationSharpness = 5f;
        [SerializeField] private float lookAheadDistance = 2.5f;
        [SerializeField] private float shakeDecay = 2.5f;

        private Vector3 positionVelocity;
        private float shakeMagnitude;

        private void Awake()
        {
            if (ball == null)
                ball = FindAnyObjectByType<BallController>();
        }

        private void LateUpdate()
        {
            if (ball == null)
                return;

            Vector3 attackDirection = ball.Owner != null
                ? ball.Owner.transform.forward
                : Vector3.forward;
            attackDirection.y = 0f;
            if (attackDirection.sqrMagnitude < 0.001f)
                attackDirection = Vector3.forward;
            attackDirection.Normalize();

            Vector3 targetPosition = ball.transform.position
                + elevatedSideOffset
                + attackDirection * lookAheadDistance * 0.35f;
            if (shakeMagnitude > 0.001f)
            {
                targetPosition += Random.insideUnitSphere * shakeMagnitude;
                shakeMagnitude = Mathf.MoveTowards(shakeMagnitude, 0f, shakeDecay * Time.deltaTime);
            }

            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPosition,
                ref positionVelocity,
                followSmoothTime);

            Vector3 lookPoint = ball.transform.position + attackDirection * lookAheadDistance;
            Quaternion targetRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSharpness * Time.deltaTime);
        }

        public void AddShake(float strength)
        {
            shakeMagnitude = Mathf.Max(shakeMagnitude, Mathf.Max(0f, strength));
        }
    }
}
