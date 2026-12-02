using UnityEngine;
using UnityEngine.Events;

namespace KasiStreetFootball
{
    public enum AIPlayerState
    {
        ReturnToAnchor,
        SupportAttack,
        PressBallCarrier,
        MarkOpponent
    }

    [System.Serializable]
    public class AIStateChangedEvent : UnityEvent<AIPlayerState> { }

    [RequireComponent(typeof(PlayerController))]
    public class AIPlayerStateMachine : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private TeamManager teamManager;
        [SerializeField] private BallController ball;
        [SerializeField] private PlayerRole role;
        [SerializeField] private float pressDistance = 7f;
        [SerializeField] private float stoppingDistance = 0.45f;
        [SerializeField] private float markOffset = 1.25f;
        [SerializeField] private float pickupDistance = 1.15f;
        [SerializeField] private float tackleDistance = 1.35f;
        [SerializeField] private float tackleForce = 3.2f;
        [SerializeField] private float tackleCooldown = 1.1f;
        [SerializeField] private float shootingDistance = 6.5f;
        [SerializeField] private float shotPower = 0.72f;

        public AIStateChangedEvent OnStateChanged = new AIStateChangedEvent();
        public AIPlayerState CurrentState { get; private set; } = AIPlayerState.ReturnToAnchor;
        public int TeamId => player != null ? player.TeamId : -1;
        public bool IsSelected => teamManager != null
            && teamManager.IsPlayerControlledTeam
            && teamManager.ActivePlayer == player;

        private PlayerController[] scenePlayers;
        private float nextTackleTime;
        private float difficulty = 1f;

        private void Awake()
        {
            if (player == null)
                player = GetComponent<PlayerController>();
            if (ball == null)
                ball = FindAnyObjectByType<BallController>();
            scenePlayers = FindObjectsByType<PlayerController>();
        }

        public void SetDifficulty(float value)
        {
            difficulty = Mathf.Clamp01(value);
            if (player != null)
                player.SetMovementSpeedMultiplier(Mathf.Lerp(0.76f, 1f, difficulty));
        }

        private void Update()
        {
            if (player == null || teamManager == null || ball == null)
                return;
            if (IsSelected)
                return;

            if (ball.Owner == null && Vector3.Distance(player.transform.position, ball.transform.position) <= pickupDistance)
            {
                if (player.TryPossess(ball))
                {
                    HandleBallCarrier();
                    return;
                }
            }

            if (ball.Owner == player)
            {
                HandleBallCarrier();
                return;
            }

            if (ball.Owner != null && ball.Owner.TeamId != player.TeamId)
                TryTackleBallCarrier();

            SelectState();
            MoveForState();
        }

        private void HandleBallCarrier()
        {
            SetState(AIPlayerState.SupportAttack);
            Vector3 goalPosition = teamManager.OpponentGoalPosition;
            Vector3 toGoal = goalPosition - player.transform.position;
            toGoal.y = 0f;
            float distanceToGoal = toGoal.magnitude;

            if (distanceToGoal <= shootingDistance)
            {
                player.SetWorldMoveDirection(toGoal.normalized);
                if (Time.time >= nextTackleTime)
                {
                    ball.ShootTowards(player, goalPosition, shotPower, 0f);
                    nextTackleTime = Time.time + Mathf.Lerp(1.7f, 0.85f, difficulty);
                }
                return;
            }

            Vector3 forward = teamManager.GetTeamForward();
            Vector3 dribbleTarget = player.transform.position + forward * Mathf.Min(4f, distanceToGoal);
            PlayerController defender = FindNearestOpponent();
            if (defender != null)
            {
                Vector3 toDefender = defender.transform.position - player.transform.position;
                toDefender.y = 0f;
                if (toDefender.sqrMagnitude < 12f)
                    dribbleTarget += player.transform.right * (Vector3.Dot(toDefender, player.transform.right) > 0f ? -1.5f : 1.5f);
            }
            player.SetWorldMoveDirection((dribbleTarget - player.transform.position).normalized);
        }

        private void TryTackleBallCarrier()
        {
            if (Time.time < nextTackleTime)
                return;

            PlayerController owner = ball.Owner;
            float distance = Vector3.Distance(player.transform.position, owner.transform.position);
            float effectiveTackleDistance = Mathf.Lerp(tackleDistance * 0.75f, tackleDistance, difficulty);
            if (distance > effectiveTackleDistance)
                return;

            Vector3 knockDirection = teamManager.GetTeamForward() + Vector3.up * 0.12f;
            if (ball.Tackle(player, knockDirection, tackleForce * Mathf.Lerp(0.8f, 1f, difficulty)))
                nextTackleTime = Time.time + Mathf.Lerp(2f, tackleCooldown, difficulty);
        }

        private void SelectState()
        {
            PlayerController owner = ball.Owner;
            if (owner == null)
            {
                float effectivePressDistance = Mathf.Lerp(pressDistance * 0.6f, pressDistance, difficulty);
                SetState(IsClosestToBall() && Vector3.Distance(player.transform.position, ball.transform.position) <= effectivePressDistance
                    ? AIPlayerState.PressBallCarrier
                    : AIPlayerState.ReturnToAnchor);
                return;
            }

            if (owner.TeamId == player.TeamId)
            {
                SetState(AIPlayerState.SupportAttack);
                return;
            }

            float distance = Vector3.Distance(player.transform.position, owner.transform.position);
            if (distance <= pressDistance && IsClosestTeammateTo(owner))
                SetState(AIPlayerState.PressBallCarrier);
            else if (role == PlayerRole.Defender || role == PlayerRole.MidfielderLeft || role == PlayerRole.MidfielderRight)
                SetState(AIPlayerState.MarkOpponent);
            else
                SetState(AIPlayerState.ReturnToAnchor);
        }

        private void MoveForState()
        {
            Vector3 destination;
            switch (CurrentState)
            {
                case AIPlayerState.PressBallCarrier:
                    destination = ball.Owner != null ? ball.Owner.transform.position : ball.transform.position;
                    break;
                case AIPlayerState.SupportAttack:
                    destination = teamManager.GetAnchor(role) != null
                        ? teamManager.GetAnchor(role).position
                        : player.transform.position;
                    if (ball.Owner != null && ball.Owner.TeamId == player.TeamId)
                        destination += teamManager.GetTeamForward() * 1.25f;
                    break;
                case AIPlayerState.MarkOpponent:
                    destination = GetMarkPosition();
                    break;
                default:
                    Transform anchor = teamManager.GetAnchor(role);
                    destination = anchor != null ? anchor.position : player.transform.position;
                    break;
            }

            Vector3 toDestination = destination - player.transform.position;
            toDestination.y = 0f;
            if (toDestination.magnitude <= stoppingDistance)
                player.SetWorldMoveDirection(Vector3.zero);
            else
                player.SetWorldMoveDirection(toDestination.normalized);
        }

        private Vector3 GetMarkPosition()
        {
            PlayerController opponent = FindNearestOpponent();
            if (opponent == null)
                return teamManager.GetAnchor(role) != null
                    ? teamManager.GetAnchor(role).position
                    : player.transform.position;

            return opponent.transform.position - teamManager.GetTeamForward() * markOffset;
        }

        private bool IsClosestTeammateTo(PlayerController opponent)
        {
            float myDistance = (player.transform.position - opponent.transform.position).sqrMagnitude;
            foreach (PlayerController teammate in scenePlayers)
            {
                if (teammate == null || teammate == player || teammate.TeamId != player.TeamId)
                    continue;
                float teammateDistance = (teammate.transform.position - opponent.transform.position).sqrMagnitude;
                if (teammateDistance < myDistance)
                    return false;
            }

            return true;
        }

        private bool IsClosestToBall()
        {
            float myDistance = (player.transform.position - ball.transform.position).sqrMagnitude;
            foreach (PlayerController teammate in scenePlayers)
            {
                if (teammate == null || teammate == player || teammate.TeamId != player.TeamId)
                    continue;
                float teammateDistance = (teammate.transform.position - ball.transform.position).sqrMagnitude;
                if (teammateDistance < myDistance)
                    return false;
            }

            return true;
        }

        private PlayerController FindNearestOpponent()
        {
            PlayerController nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (PlayerController candidate in scenePlayers)
            {
                if (candidate == null)
                    continue;
                if (candidate.TeamId == player.TeamId)
                    continue;
                float distance = (candidate.transform.position - player.transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        private void SetState(AIPlayerState state)
        {
            if (CurrentState == state)
                return;

            CurrentState = state;
            OnStateChanged.Invoke(state);
        }
    }
}
