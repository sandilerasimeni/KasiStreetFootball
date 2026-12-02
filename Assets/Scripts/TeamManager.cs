using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace KasiStreetFootball
{
    public enum PlayerRole
    {
        Goalkeeper,
        Defender,
        MidfielderLeft,
        MidfielderRight,
        Striker
    }

    [Serializable]
    public class PlayerSelectionEvent : UnityEvent<PlayerController> { }

    public class TeamManager : MonoBehaviour
    {
        [SerializeField] private int teamId;
        [SerializeField] private bool attacksPositiveZ = true;
        [SerializeField] private bool playerControlledTeam;
        [SerializeField] private BallController ball;
        [SerializeField] private List<PlayerController> players = new List<PlayerController>(5);
        [SerializeField] private Transform[] formationAnchors = new Transform[5];
        [SerializeField] private PlayerController activePlayer;
        [SerializeField] private float halfPitchLength = 12f;
        [SerializeField] private float halfPitchWidth = 8f;
        [SerializeField, Range(0f, 1f)] private float formationShift = 0.55f;

        public PlayerSelectionEvent OnActivePlayerChanged = new PlayerSelectionEvent();
        public int TeamId => teamId;
        public PlayerController ActivePlayer => activePlayer;
        public bool IsPlayerControlledTeam => playerControlledTeam;
        public bool AttacksPositiveZ => attacksPositiveZ;
        public Vector3 OpponentGoalPosition => transform.TransformPoint(new Vector3(0f, 0f, attacksPositiveZ ? 10.8f : -10.8f));

        private static readonly Vector3[] HomeOffsets =
        {
            new Vector3(0f, 0f, -8f),
            new Vector3(0f, 0f, -4f),
            new Vector3(-3f, 0f, -1f),
            new Vector3(3f, 0f, -1f),
            new Vector3(0f, 0f, 4f)
        };

        private void Awake()
        {
            EnsureAnchors();
            if (players.Count == 0)
            {
                PlayerController[] scenePlayers = FindObjectsByType<PlayerController>();
                foreach (PlayerController scenePlayer in scenePlayers)
                {
                    if (scenePlayer.TeamId == teamId)
                        players.Add(scenePlayer);
                }
            }
            players.RemoveAll(player => player == null || player.TeamId != teamId);
            if (ball == null)
                ball = FindAnyObjectByType<BallController>();
            if (activePlayer == null && players.Count > 0)
                SetActivePlayer(players[0]);
        }

        private void OnEnable()
        {
            BallController.PossessionChanged += HandlePossessionChanged;
        }

        private void OnDisable()
        {
            BallController.PossessionChanged -= HandlePossessionChanged;
        }

        private void Update()
        {
            UpdateFormation();
        }

        public Transform GetAnchor(PlayerRole role)
        {
            int index = (int)role;
            return index >= 0 && index < formationAnchors.Length ? formationAnchors[index] : null;
        }

        public PlayerController GetPlayer(PlayerRole role)
        {
            int index = (int)role;
            return index >= 0 && index < players.Count ? players[index] : null;
        }

        public Vector3 GetTeamForward()
        {
            return transform.forward * (attacksPositiveZ ? 1f : -1f);
        }

        public void SelectClosestTeammate(PlayerController reference)
        {
            if (players.Count == 0)
                return;

            Vector3 targetPosition = ball != null ? ball.transform.position
                : reference != null ? reference.transform.position
                : transform.position;
            PlayerController closest = null;
            float closestDistance = float.PositiveInfinity;

            foreach (PlayerController candidate in players)
            {
                if (candidate == null)
                    continue;
                float distance = (candidate.transform.position - targetPosition).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = candidate;
                }
            }

            SetActivePlayer(closest);
        }

        public void SetActivePlayer(PlayerController player)
        {
            if (player != null && (player.TeamId != teamId || !players.Contains(player)))
                return;
            if (activePlayer == player)
                return;

            activePlayer = player;
            OnActivePlayerChanged.Invoke(activePlayer);
        }

        private void HandlePossessionChanged(
            BallController changedBall,
            PlayerController previousOwner,
            PlayerController newOwner)
        {
            if (changedBall != ball)
                return;
            if (newOwner != null && newOwner.TeamId == teamId)
                SelectClosestTeammate(newOwner);
        }

        private void UpdateFormation()
        {
            if (ball == null)
                return;

            Vector3 ballLocal = transform.InverseTransformPoint(ball.transform.position);
            float normalizedX = Mathf.Clamp(ballLocal.x / Mathf.Max(halfPitchWidth, 0.1f), -1f, 1f);
            float normalizedZ = Mathf.Clamp(ballLocal.z / Mathf.Max(halfPitchLength, 0.1f), -1f, 1f);
            float attackSign = attacksPositiveZ ? 1f : -1f;

            for (int i = 0; i < formationAnchors.Length; i++)
            {
                Transform anchor = formationAnchors[i];
                if (anchor == null)
                    continue;

                Vector3 home = HomeOffsets[i];
                home.z *= attackSign;
                Vector3 shifted = home + new Vector3(
                    normalizedX * formationShift * (i == 0 ? 0.35f : 1f),
                    0f,
                    normalizedZ * formationShift * (i == 0 ? 0.35f : 1f));
                anchor.position = transform.TransformPoint(shifted);
            }
        }

        private void EnsureAnchors()
        {
            if (formationAnchors == null || formationAnchors.Length != HomeOffsets.Length)
                Array.Resize(ref formationAnchors, HomeOffsets.Length);

            for (int i = 0; i < formationAnchors.Length; i++)
            {
                if (formationAnchors[i] != null)
                    continue;

                GameObject anchorObject = new GameObject(((PlayerRole)i) + " Anchor");
                anchorObject.transform.SetParent(transform, false);
                formationAnchors[i] = anchorObject.transform;
            }
        }
    }
}
