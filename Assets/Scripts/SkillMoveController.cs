using System;
using UnityEngine;
using UnityEngine.Events;

namespace KasiStreetFootball
{
    public enum SkillMoveType
    {
        LaCroqueta,
        StepOver,
        Shibobo
    }

    [Serializable]
    public class SkillMoveEvent : UnityEvent<SkillMoveType> { }

    public class SkillMoveController : MonoBehaviour
    {
        public static event Action<SkillMoveController, SkillMoveType> SkillMoveExecuted;

        [SerializeField] private PlayerController player;
        [SerializeField] private float cooldown = 0.8f;
        [SerializeField] private float burstMultiplier = 1.45f;
        [SerializeField] private float burstDuration = 0.35f;
        [SerializeField] private float croquetaImpulse = 3.2f;
        [SerializeField] private float stepOverImpulse = 1.8f;
        [SerializeField] private float shiboboKnockForce = 5f;

        public SkillMoveEvent OnSkillMoveExecuted = new SkillMoveEvent();
        public UnityEvent OnDustBurst = new UnityEvent();

        private float nextMoveTime;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<PlayerController>();
        }

        public bool TryExecuteGesture(Vector3 swipeDirection, bool doubleTap)
        {
            if (doubleTap)
                return TryExecute(SkillMoveType.StepOver, Vector3.zero);

            if (swipeDirection.sqrMagnitude < 0.001f)
                return false;

            Vector3 forward = player != null ? player.transform.forward : transform.forward;
            float forwardDot = Vector3.Dot(forward, swipeDirection.normalized);
            SkillMoveType move = forwardDot > 0.55f
                ? SkillMoveType.Shibobo
                : SkillMoveType.LaCroqueta;
            return TryExecute(move, swipeDirection);
        }

        public bool TryExecute(SkillMoveType move, Vector3 direction)
        {
            if (player == null || Time.time < nextMoveTime)
                return false;
            if (move == SkillMoveType.Shibobo && !player.HasBall)
                return false;

            nextMoveTime = Time.time + cooldown;
            Vector3 forward = player.transform.forward;
            Vector3 right = player.transform.right;

            switch (move)
            {
                case SkillMoveType.LaCroqueta:
                    if (direction.sqrMagnitude < 0.001f)
                        direction = right;
                    player.AddExternalImpulse(direction.normalized * croquetaImpulse);
                    break;

                case SkillMoveType.StepOver:
                    player.AddExternalImpulse(right * stepOverImpulse);
                    break;

                case SkillMoveType.Shibobo:
                    if (!player.KnockBallAhead(shiboboKnockForce))
                        return false;
                    player.SetWorldMoveDirection(forward, burstDuration);
                    break;
            }

            player.ApplySpeedBurst(burstMultiplier, burstDuration);
            OnSkillMoveExecuted.Invoke(move);
            SkillMoveExecuted?.Invoke(this, move);
            OnDustBurst.Invoke();
            return true;
        }
    }
}
