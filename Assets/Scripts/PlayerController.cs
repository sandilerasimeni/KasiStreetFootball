using UnityEngine;

namespace KasiStreetFootball
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float sprintSpeed = 7.5f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -25f;
        [SerializeField] private Transform movementCamera;

        [Header("Ball")]
        [SerializeField] private Transform dribbleAnchor;
        [SerializeField] private int teamId;

        private CharacterController characterController;
        private Vector2 moveInput;
        private Vector3 worldMoveDirection;
        private Vector3 externalVelocity;
        private float verticalVelocity;
        private float burstMultiplier = 1f;
        private float burstEndTime;
        private float movementSpeedMultiplier = 1f;
        private float worldDirectionEndTime = float.PositiveInfinity;
        private bool hasWorldMoveDirection;
        private bool sprinting;

        public int TeamId => teamId;
        public Transform DribbleAnchor => dribbleAnchor;
        public BallController PossessedBall { get; private set; }
        public bool HasBall => PossessedBall != null && PossessedBall.Owner == this;
        public bool IsSprinting => sprinting;
        public Vector3 MovementDirection { get; private set; }
        public float CurrentSpeed { get; private set; }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (movementCamera == null && Camera.main != null)
                movementCamera = Camera.main.transform;
            if (dribbleAnchor == null)
            {
                GameObject anchorObject = new GameObject("Dribble Anchor");
                dribbleAnchor = anchorObject.transform;
                dribbleAnchor.SetParent(transform, false);
                dribbleAnchor.localPosition = new Vector3(0f, -0.72f, 0.65f);
            }
        }

        private void Update()
        {
            if (hasWorldMoveDirection && Time.time >= worldDirectionEndTime)
                hasWorldMoveDirection = false;

            Vector3 direction = hasWorldMoveDirection ? worldMoveDirection : ResolveInputDirection(moveInput);
            direction.y = 0f;
            if (direction.sqrMagnitude > 1f)
                direction.Normalize();

            float speed = sprinting ? sprintSpeed : moveSpeed;
            speed *= movementSpeedMultiplier;
            if (Time.time < burstEndTime)
                speed *= burstMultiplier;

            MovementDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.zero;
            CurrentSpeed = direction.magnitude * speed;

            if (MovementDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(MovementDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime);
            }

            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            externalVelocity = Vector3.MoveTowards(
                externalVelocity,
                Vector3.zero,
                12f * Time.deltaTime);

            Vector3 motion = direction * speed + externalVelocity;
            motion.y = verticalVelocity;
            characterController.Move(motion * Time.deltaTime);
        }

        public void SetMoveInput(Vector2 input)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
            hasWorldMoveDirection = false;
        }

        public void SetWorldMoveDirection(Vector3 direction)
        {
            direction.y = 0f;
            worldMoveDirection = Vector3.ClampMagnitude(direction, 1f);
            hasWorldMoveDirection = true;
            worldDirectionEndTime = float.PositiveInfinity;
        }

        public void SetWorldMoveDirection(Vector3 direction, float duration)
        {
            direction.y = 0f;
            worldMoveDirection = Vector3.ClampMagnitude(direction, 1f);
            hasWorldMoveDirection = true;
            worldDirectionEndTime = Time.time + Mathf.Max(0f, duration);
        }

        public Vector3 ResolveInputDirection(Vector2 input)
        {
            Vector3 forward = movementCamera != null ? movementCamera.forward : transform.forward;
            Vector3 right = movementCamera != null ? movementCamera.right : transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            return Vector3.ClampMagnitude(right * input.x + forward * input.y, 1f);
        }

        public Vector3 GetPlanarVelocity()
        {
            Vector3 velocity = characterController.velocity;
            velocity.y = 0f;
            return velocity;
        }

        public void SetSprinting(bool value)
        {
            sprinting = value;
        }

        public void SetMovementSpeedMultiplier(float multiplier)
        {
            movementSpeedMultiplier = Mathf.Clamp(multiplier, 0.5f, 1.25f);
        }

        public void ToggleSprint()
        {
            sprinting = !sprinting;
        }

        public void ApplySpeedBurst(float multiplier, float duration)
        {
            burstMultiplier = Time.time >= burstEndTime
                ? Mathf.Max(1f, multiplier)
                : Mathf.Max(burstMultiplier, multiplier);
            burstEndTime = Mathf.Max(burstEndTime, Time.time + Mathf.Max(0f, duration));
        }

        public void AddExternalImpulse(Vector3 impulse)
        {
            externalVelocity += impulse;
        }

        public bool TryPossess(BallController ball)
        {
            return ball != null && ball.TryPossess(this);
        }

        public bool PassBall(Vector2 aim, float power, bool lofted)
        {
            return HasBall && PossessedBall.Pass(this, aim, power, lofted);
        }

        public bool Shoot(Vector2 aim, float power, float curve)
        {
            return HasBall && PossessedBall.Shoot(this, aim, power, curve);
        }

        public bool KnockBallAhead(float force)
        {
            return HasBall && PossessedBall.KnockAhead(this, force);
        }

        public void SetPossessedBall(BallController ball)
        {
            PossessedBall = ball;
        }

        public void ClearPossessedBall(BallController ball)
        {
            if (PossessedBall == ball)
                PossessedBall = null;
        }
    }
}
