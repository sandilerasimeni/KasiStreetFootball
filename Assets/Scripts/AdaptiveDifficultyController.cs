using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KasiStreetFootball
{
    public class AdaptiveDifficultyController : MonoBehaviour
    {
        [SerializeField] private int humanTeamId;
        [SerializeField] private float goodMoveDefenderDistance = 3.6f;
        [SerializeField] private int goodMovesPerDifficultyStep = 2;
        [SerializeField, Range(0f, 1f)] private float decreasePerStep = 0.14f;
        [SerializeField, Range(0.2f, 1f)] private float minimumDifficulty = 0.42f;
        [SerializeField] private Text statusLabel;

        public UnityEvent<int> OnGoodMoveCountChanged = new UnityEvent<int>();
        public UnityEvent<float> OnDifficultyChanged = new UnityEvent<float>();

        public int GoodMoveCount { get; private set; }
        public float CurrentDifficulty { get; private set; } = 1f;

        private void OnEnable()
        {
            SkillMoveController.SkillMoveExecuted += HandleSkillMove;
        }

        private void OnDisable()
        {
            SkillMoveController.SkillMoveExecuted -= HandleSkillMove;
        }

        private void Start()
        {
            ApplyDifficulty();
            RefreshDisplay();
        }

        private void HandleSkillMove(SkillMoveController skillController, SkillMoveType move)
        {
            if (skillController == null)
                return;

            PlayerController player = skillController.GetComponent<PlayerController>();
            if (player == null || player.TeamId != humanTeamId)
                return;

            PlayerController[] players = FindObjectsByType<PlayerController>();
            float nearestOpponentDistance = float.PositiveInfinity;
            foreach (PlayerController candidate in players)
            {
                if (candidate == null || candidate.TeamId == humanTeamId)
                    continue;

                float distance = Vector3.Distance(player.transform.position, candidate.transform.position);
                nearestOpponentDistance = Mathf.Min(nearestOpponentDistance, distance);
            }

            if (nearestOpponentDistance > goodMoveDefenderDistance)
                return;

            GoodMoveCount++;
            OnGoodMoveCountChanged.Invoke(GoodMoveCount);

            int difficultySteps = GoodMoveCount / Mathf.Max(1, goodMovesPerDifficultyStep);
            float nextDifficulty = Mathf.Max(minimumDifficulty, 1f - difficultySteps * decreasePerStep);
            if (!Mathf.Approximately(CurrentDifficulty, nextDifficulty))
            {
                CurrentDifficulty = nextDifficulty;
                ApplyDifficulty();
                OnDifficultyChanged.Invoke(CurrentDifficulty);
            }

            RefreshDisplay();
        }

        private void ApplyDifficulty()
        {
            AIPlayerStateMachine[] aiPlayers = FindObjectsByType<AIPlayerStateMachine>();
            foreach (AIPlayerStateMachine aiPlayer in aiPlayers)
            {
                if (aiPlayer != null && aiPlayer.TeamId != humanTeamId)
                    aiPlayer.SetDifficulty(CurrentDifficulty);
            }
        }

        private void RefreshDisplay()
        {
            if (statusLabel != null)
            {
                statusLabel.text = string.Format(
                    "GOOD MOVES  {0:00}     OPPONENT AI  {1:0}%",
                    GoodMoveCount,
                    CurrentDifficulty * 100f);
            }
        }
    }
}
