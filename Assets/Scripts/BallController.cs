using System;
using UnityEngine;

namespace KasiStreetFootball
{
    [RequireComponent(typeof(Rigidbody))]
    public class BallController : MonoBehaviour
    {
        public static event Action<BallController, PlayerController, PlayerController> PossessionChanged;
        public static event Action<BallController, Collision> CollisionOccurred;
        public static event Action<BallController, Collider> TriggerEntered;

        [Header("Dribbling")]
        [SerializeField] private float possessionDistance = 1.5f;
        [SerializeField] private float dribbleLerpSpeed = 18f;
        [SerializeField] private float ballRadius = 0.11f;

        [Header("Passing")]
        [SerializeField] private float groundPassMinForce = 5f;
        [SerializeField] private float groundPassMaxForce = 13f;
        [SerializeField] private float loftPassMinForce = 7f;
        [SerializeField] private float loftPassMaxForce = 15f;
        [SerializeField, Range(1f, 180f)] private float passConeAngle = 100f;
        [SerializeField] private float passLeadTime = 0.45f;

        [Header("Shooting")]
        [SerializeField] private float shotMinForce = 10f;
        [SerializeField] private float shotMaxForce = 24f;
        [SerializeField] private float magnusCoefficient = 0.025f;

        private Rigidbody body;
        private float curveInput;
        private float possessionLockUntil;
        private Vector3 lastDribbleDirection;

        public PlayerController Owner { get; private set; }
        public int LastTouchTeamId { get; private set; } = -1;
        public Rigidbody Body => body;
        public bool IsPossessed => Owner != null;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void LateUpdate()
        {
            if (Owner == null)
                return;

            Transform anchor = Owner.DribbleAnchor;
            if (anchor == null)
                return;

            transform.position = Vector3.Lerp(
                transform.position,
                anchor.position,
                1f - Mathf.Exp(-dribbleLerpSpeed * Time.deltaTime));

            Vector3 movement = Owner.MovementDirection;
            if (movement.sqrMagnitude > 0.0001f)
                lastDribbleDirection = movement;

            float speed = Owner.CurrentSpeed;
            if (speed > 0.01f && lastDribbleDirection.sqrMagnitude > 0.0001f)
            {
                Vector3 rollAxis = Vector3.Cross(Vector3.up, lastDribbleDirection).normalized;
                float rollAngle = speed / Mathf.Max(ballRadius, 0.01f) * Mathf.Rad2Deg * Time.deltaTime;
                transform.rotation = Quaternion.AngleAxis(rollAngle, rollAxis) * transform.rotation;
            }
        }

        private void FixedUpdate()
        {
            if (Mathf.Abs(curveInput) < 0.001f || body.isKinematic)
                return;

            Vector3 angularVelocity = Vector3.up * curveInput;
            body.AddForce(
                Vector3.Cross(angularVelocity, body.linearVelocity) * magnusCoefficient,
                ForceMode.Acceleration);
        }

        private void OnCollisionEnter(Collision collision)
        {
            CollisionOccurred?.Invoke(this, collision);
            PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
            if (player != null)
                TryPossess(player);
        }

        private void OnTriggerEnter(Collider other)
        {
            TriggerEntered?.Invoke(this, other);
        }

        public bool TryPossess(PlayerController player)
        {
            if (player == null || Owner != null || Time.time < possessionLockUntil)
                return false;

            if (Vector3.Distance(player.transform.position, transform.position) > possessionDistance)
                return false;

            AttachToPlayer(player);
            return true;
        }

        public void AttachToPlayer(PlayerController player)
        {
            if (player == null)
                return;

            PlayerController previousOwner = Owner;
            if (previousOwner != null)
                previousOwner.ClearPossessedBall(this);

            Owner = player;
            Owner.SetPossessedBall(this);
            LastTouchTeamId = player.TeamId;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            curveInput = 0f;
            possessionLockUntil = 0f;
            PossessionChanged?.Invoke(this, previousOwner, Owner);
        }

        public void Detach(float relockDuration = 0.12f)
        {
            if (Owner == null)
                return;

            PlayerController previousOwner = Owner;
            Owner.ClearPossessedBall(this);
            Owner = null;
            transform.SetParent(null, true);
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            curveInput = 0f;
            possessionLockUntil = Time.time + Mathf.Max(0f, relockDuration);
            PossessionChanged?.Invoke(this, previousOwner, null);
        }

        public void FreezeForRestart()
        {
            if (Owner != null)
                Detach(0f);

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            curveInput = 0f;
        }

        public bool Pass(PlayerController passer, Vector2 aim, float power, bool lofted)
        {
            if (passer == null || Owner != passer)
                return false;

            Vector3 requestedDirection = passer.ResolveInputDirection(aim);
            if (requestedDirection.sqrMagnitude < 0.001f)
                requestedDirection = passer.transform.forward;
            requestedDirection.y = 0f;
            requestedDirection.Normalize();

            PlayerController target = FindPassTarget(passer, requestedDirection);
            Vector3 direction = requestedDirection;
            if (target != null)
            {
                Vector3 leadPosition = target.transform.position
                    + target.GetPlanarVelocity() * passLeadTime;
                direction = leadPosition - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f)
                    direction.Normalize();
            }

            float normalizedPower = Mathf.Clamp01(power);
            float force = lofted
                ? Mathf.Lerp(loftPassMinForce, loftPassMaxForce, normalizedPower)
                : Mathf.Lerp(groundPassMinForce, groundPassMaxForce, normalizedPower);

            Detach();
            Vector3 impulse = direction * force;
            if (lofted)
                impulse += Vector3.up * force * 0.38f;
            body.AddForce(impulse, ForceMode.Impulse);
            return true;
        }

        public bool Shoot(PlayerController shooter, Vector2 aim, float power, float curve)
        {
            if (shooter == null || Owner != shooter)
                return false;

            Vector3 direction = shooter.ResolveInputDirection(aim);
            if (direction.sqrMagnitude < 0.001f)
                direction = shooter.transform.forward;
            return ShootTowards(shooter, transform.position + direction * 20f, power, curve);
        }

        public bool ShootTowards(PlayerController shooter, Vector3 targetPosition, float power, float curve)
        {
            if (shooter == null || Owner != shooter)
                return false;

            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = shooter.transform.forward;
            direction.Normalize();

            float force = Mathf.Lerp(shotMinForce, shotMaxForce, Mathf.Clamp01(power));
            Detach();
            curveInput = Mathf.Clamp(curve, -1f, 1f) * 35f;
            body.AddForce(direction * force + Vector3.up * force * 0.12f, ForceMode.Impulse);
            body.AddTorque(Vector3.up * curveInput, ForceMode.Impulse);
            return true;
        }

        public bool KnockAhead(PlayerController player, float force)
        {
            if (player == null || Owner != player)
                return false;

            Vector3 direction = player.transform.forward;
            Detach(0.35f);
            body.AddForce(direction * Mathf.Max(0f, force) + Vector3.up * force * 0.04f, ForceMode.Impulse);
            return true;
        }

        public bool Tackle(PlayerController tackler, Vector3 knockDirection, float knockForce)
        {
            if (tackler == null || Owner == null || Owner.TeamId == tackler.TeamId)
                return false;

            Detach(0.35f);
            knockDirection.y = Mathf.Max(0.05f, knockDirection.y);
            if (knockDirection.sqrMagnitude < 0.001f)
                knockDirection = tackler.transform.forward;
            body.AddForce(knockDirection.normalized * Mathf.Max(0f, knockForce), ForceMode.Impulse);
            return true;
        }

        private PlayerController FindPassTarget(PlayerController passer, Vector3 direction)
        {
            PlayerController bestTarget = null;
            float bestScore = float.NegativeInfinity;
            float minimumDot = Mathf.Cos(passConeAngle * 0.5f * Mathf.Deg2Rad);

            PlayerController[] players = FindObjectsByType<PlayerController>();
            foreach (PlayerController candidate in players)
            {
                if (candidate == passer || candidate.TeamId != passer.TeamId)
                    continue;

                Vector3 toCandidate = candidate.transform.position - passer.transform.position;
                toCandidate.y = 0f;
                float distance = toCandidate.magnitude;
                if (distance < 0.1f)
                    continue;

                float alignment = Vector3.Dot(direction, toCandidate / distance);
                if (alignment < minimumDot)
                    continue;

                float score = alignment * 2f - distance * 0.025f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTarget = candidate;
                }
            }

            return bestTarget;
        }
    }
}
