using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KasiStreetFootball
{
    public class MatchFlowController : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private TeamManager homeTeam;
        [SerializeField] private TeamManager awayTeam;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private float halfPitchWidth = 8.6f;
        [SerializeField] private float halfPitchLength = 12.8f;
        [SerializeField] private float belowCourtThreshold = -1.5f;
        [SerializeField] private float restartDelay = 1.1f;
        [SerializeField] private float goalRestartDelay = 1.8f;

        public UnityEvent<int, int> OnScoreChanged = new UnityEvent<int, int>();
        public UnityEvent<int> OnRestart = new UnityEvent<int>();

        public int HomeScore { get; private set; }
        public int AwayScore { get; private set; }
        public bool IsRestarting { get; private set; }

        private void Awake()
        {
            if (ball == null)
                ball = FindAnyObjectByType<BallController>();

            TeamManager[] teams = FindObjectsByType<TeamManager>();
            foreach (TeamManager team in teams)
            {
                if (team == null)
                    continue;
                if (team.TeamId == 0)
                    homeTeam = team;
                else if (team.TeamId == 1)
                    awayTeam = team;
            }
        }

        private void OnEnable()
        {
            BallController.TriggerEntered += HandleBallTrigger;
        }

        private void OnDisable()
        {
            BallController.TriggerEntered -= HandleBallTrigger;
        }

        private void Start()
        {
            UpdateScoreDisplay();
            SetStatus("KICK OFF");
        }

        private void Update()
        {
            if (IsRestarting || ball == null)
                return;

            Vector3 position = ball.transform.position;
            if (Mathf.Abs(position.x) > halfPitchWidth
                || Mathf.Abs(position.z) > halfPitchLength
                || position.y < belowCourtThreshold)
            {
                int restartTeamId = GetOpposingTeamId(ball.LastTouchTeamId);
                BeginRestart(restartTeamId, restartDelay, "BALL OUT");
            }
        }

        private void HandleBallTrigger(BallController triggeredBall, Collider other)
        {
            if (triggeredBall != ball || other == null || !other.CompareTag("Goal") || IsRestarting)
                return;

            bool northGoal = other.transform.position.z >= 0f;
            TeamManager scoringTeam = homeTeam != null && homeTeam.AttacksPositiveZ == northGoal
                ? homeTeam
                : awayTeam;
            if (scoringTeam == null)
            {
                Debug.LogError("MatchFlowController could not identify the team that scored.", this);
                return;
            }

            if (scoringTeam == homeTeam)
                HomeScore++;
            else
                AwayScore++;

            OnScoreChanged.Invoke(HomeScore, AwayScore);
            UpdateScoreDisplay();

            TeamManager concedingTeam = scoringTeam == homeTeam ? awayTeam : homeTeam;
            if (concedingTeam == null)
            {
                Debug.LogError("MatchFlowController could not identify the team restarting after a goal.", this);
                return;
            }

            BeginRestart(concedingTeam.TeamId, goalRestartDelay, "GOAL!  " + GetTeamName(scoringTeam) + " SCORE");
        }

        private int GetOpposingTeamId(int lastTouchTeamId)
        {
            if (homeTeam == null || awayTeam == null)
            {
                Debug.LogError("MatchFlowController needs both teams to restart play.", this);
                return -1;
            }

            if (lastTouchTeamId == homeTeam.TeamId)
                return awayTeam.TeamId;
            if (lastTouchTeamId == awayTeam.TeamId)
                return homeTeam.TeamId;

            return ball.transform.position.z >= 0f ? awayTeam.TeamId : homeTeam.TeamId;
        }

        private void BeginRestart(int teamId, float delay, string message)
        {
            if (teamId < 0)
                return;

            TeamManager restartTeam = homeTeam != null && homeTeam.TeamId == teamId
                ? homeTeam
                : awayTeam != null && awayTeam.TeamId == teamId
                    ? awayTeam
                    : null;
            PlayerController goalkeeper = restartTeam != null
                ? restartTeam.GetPlayer(PlayerRole.Goalkeeper)
                : null;
            if (goalkeeper == null)
            {
                Debug.LogError("MatchFlowController could not find the restarting team's goalkeeper.", this);
                return;
            }

            IsRestarting = true;
            ball.FreezeForRestart();
            SetStatus(message);
            StartCoroutine(RestartAfterDelay(goalkeeper, delay));
        }

        private IEnumerator RestartAfterDelay(PlayerController goalkeeper, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ball == null || goalkeeper == null)
            {
                IsRestarting = false;
                yield break;
            }

            ball.AttachToPlayer(goalkeeper);
            OnRestart.Invoke(goalkeeper.TeamId);
            SetStatus(GetTeamName(goalkeeper.TeamId) + " KEEPER RESTART");
            IsRestarting = false;
        }

        private void UpdateScoreDisplay()
        {
            if (scoreLabel != null)
                scoreLabel.text = string.Format("HOME  {0}  -  {1}  AWAY", HomeScore, AwayScore);
        }

        private void SetStatus(string message)
        {
            if (statusLabel != null)
                statusLabel.text = message;
        }

        private static string GetTeamName(TeamManager team)
        {
            return team != null ? GetTeamName(team.TeamId) : "TEAM";
        }

        private static string GetTeamName(int teamId)
        {
            return teamId == 0 ? "HOME" : teamId == 1 ? "AWAY" : "TEAM";
        }
    }
}
