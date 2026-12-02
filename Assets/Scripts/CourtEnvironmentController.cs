using UnityEngine;
using UnityEngine.Events;

namespace KasiStreetFootball
{
    public class CourtEnvironmentController : MonoBehaviour
    {
        [SerializeField] private ParticleSystem dustPuff;
        [SerializeField] private KasiBroadcastCamera broadcastCamera;
        [SerializeField] private AudioSource crowdAudio;
        [SerializeField] private AudioSource impactAudio;
        [SerializeField] private AudioClip skillHypeClip;
        [SerializeField] private AudioClip goalHypeClip;
        [SerializeField] private AudioClip cageImpactClip;
        [SerializeField] private string cageTag = "Cage";
        [SerializeField] private string goalpostTag = "Goalpost";
        [SerializeField] private string goalTag = "Goal";
        [SerializeField] private float impactShake = 0.35f;
        [SerializeField] private float goalShake = 0.8f;

        public UnityEvent OnGoalScored = new UnityEvent();

        private void OnEnable()
        {
            BallController.CollisionOccurred += HandleBallCollision;
            BallController.TriggerEntered += HandleBallTrigger;
            SkillMoveController.SkillMoveExecuted += HandleSkillMove;
        }

        private void OnDisable()
        {
            BallController.CollisionOccurred -= HandleBallCollision;
            BallController.TriggerEntered -= HandleBallTrigger;
            SkillMoveController.SkillMoveExecuted -= HandleSkillMove;
        }

        private void HandleSkillMove(SkillMoveController source, SkillMoveType move)
        {
            PlaySkillHype(move);
            if (source != null)
                SpawnDust(source.transform.position);
        }

        private void HandleBallCollision(BallController source, Collision collision)
        {
            string objectTag = collision.collider.tag;
            if (objectTag != cageTag && objectTag != goalpostTag)
                return;

            Vector3 contactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;
            broadcastCamera?.AddShake(impactShake);
            if (impactAudio != null && cageImpactClip != null)
                impactAudio.PlayOneShot(cageImpactClip);
            SpawnDust(contactPoint);
        }

        private void HandleBallTrigger(BallController source, Collider other)
        {
            if (other.tag != goalTag)
                return;

            broadcastCamera?.AddShake(goalShake);
            if (crowdAudio != null && goalHypeClip != null)
                crowdAudio.PlayOneShot(goalHypeClip);
            OnGoalScored.Invoke();
        }

        public void PlayHardCutDust(Vector3 position)
        {
            SpawnDust(position);
        }

        public void PlaySkillHype(SkillMoveType move)
        {
            if (crowdAudio != null && skillHypeClip != null)
                crowdAudio.PlayOneShot(skillHypeClip);
        }

        public void PlayGoalHype()
        {
            if (crowdAudio != null && goalHypeClip != null)
                crowdAudio.PlayOneShot(goalHypeClip);
            broadcastCamera?.AddShake(goalShake);
            OnGoalScored.Invoke();
        }

        public void ShakeCamera(float strength)
        {
            broadcastCamera?.AddShake(strength);
        }

        private void SpawnDust(Vector3 position)
        {
            if (dustPuff == null)
                return;

            dustPuff.transform.position = position;
            dustPuff.Play();
        }
    }
}
