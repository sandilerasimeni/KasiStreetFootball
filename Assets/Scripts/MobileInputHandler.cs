using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KasiStreetFootball
{
    public enum MobileActionContext
    {
        Attacking,
        Defending
    }

    public class MobileInputHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private SkillMoveController skillMoves;
        [SerializeField] private BallController ball;
        [SerializeField] private RectTransform joystickArea;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform joystickHandle;
        [SerializeField] private TeamManager teamManager;
        [SerializeField] private Button sprintButton;

        [Header("Joystick and Gestures")]
        [SerializeField] private float joystickRadius = 90f;
        [SerializeField] private float swipeThresholdPixels = 70f;
        [SerializeField] private float doubleTapWindow = 0.28f;
        [SerializeField] private float doubleTapDistancePixels = 100f;

        [Header("Actions")]
        [SerializeField] private float chargeDuration = 1.2f;
        [SerializeField] private float tackleRange = 1.8f;
        [SerializeField] private float tackleForce = 4f;
        [SerializeField] private MobileActionContext context = MobileActionContext.Attacking;
        [SerializeField] private bool updateContextFromPossession = true;

        public UnityEvent<float> OnPowerChanged = new UnityEvent<float>();
        public UnityEvent OnContextChanged = new UnityEvent();
        public UnityEvent OnSecondDefenderRequested = new UnityEvent();
        public UnityEvent OnPlayerSwitchRequested = new UnityEvent();

        private int activePointerId = int.MinValue;
        private Vector2 pointerStart;
        private Vector2 joystickInput;
        private float lastTapTime = -1f;
        private Vector2 lastTapPosition;
        private bool doubleTapCandidate;
        private bool charging;
        private bool chargingLofted;
        private float chargeStartedAt;
        private float currentPower;

        public MobileActionContext Context => context;
        public float CurrentPower => currentPower;

        private void Awake()
        {
            if (joystickArea == null)
                joystickArea = transform as RectTransform;
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();
            if (ball == null)
                ball = FindAnyObjectByType<BallController>();
            SetJoystickVisible(false);
            RefreshControlledPlayer();
            UpdateContextFromPossession(ball, null, ball != null ? ball.Owner : null);
        }

        private void OnEnable()
        {
            BallController.PossessionChanged += HandlePossessionChanged;
            if (sprintButton != null)
                sprintButton.onClick.AddListener(ToggleSprint);
        }

        private void OnDisable()
        {
            BallController.PossessionChanged -= HandlePossessionChanged;
            if (sprintButton != null)
                sprintButton.onClick.RemoveListener(ToggleSprint);
        }

        private void HandlePossessionChanged(
            BallController changedBall,
            PlayerController previousOwner,
            PlayerController newOwner)
        {
            if (changedBall == ball)
                UpdateContextFromPossession(changedBall, previousOwner, newOwner);
        }

        private void UpdateContextFromPossession(
            BallController changedBall,
            PlayerController previousOwner,
            PlayerController newOwner)
        {
            if (!updateContextFromPossession || player == null || newOwner == null)
                return;

            SetContext(newOwner.TeamId == player.TeamId
                ? MobileActionContext.Attacking
                : MobileActionContext.Defending);
        }

        private void Update()
        {
            RefreshControlledPlayer();
            if (!charging)
                return;

            currentPower = Mathf.Clamp01((Time.unscaledTime - chargeStartedAt) / Mathf.Max(0.01f, chargeDuration));
            OnPowerChanged.Invoke(currentPower);
        }

        private void RefreshControlledPlayer()
        {
            if (teamManager == null || teamManager.ActivePlayer == null || teamManager.ActivePlayer == player)
                return;

            player = teamManager.ActivePlayer;
            skillMoves = player.GetComponent<SkillMoveController>();
            if (ball != null && ball.Owner != null)
            {
                SetContext(ball.Owner.TeamId == player.TeamId
                    ? MobileActionContext.Attacking
                    : MobileActionContext.Defending);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.position.x >= Screen.width * 0.5f
                || activePointerId != int.MinValue
                || joystickArea == null
                || joystickBase == null)
                return;

            activePointerId = eventData.pointerId;
            pointerStart = eventData.position;
            doubleTapCandidate = Time.unscaledTime - lastTapTime <= doubleTapWindow
                && Vector2.Distance(pointerStart, lastTapPosition) <= doubleTapDistancePixels;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickArea,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 areaPosition))
            {
                joystickBase.anchoredPosition = areaPosition;
            }

            SetJoystickVisible(true);
            UpdateJoystick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId)
                UpdateJoystick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId)
                return;

            Vector2 swipe = eventData.position - pointerStart;
            if (doubleTapCandidate && skillMoves != null)
            {
                skillMoves.TryExecuteGesture(Vector3.zero, true);
                lastTapTime = -1f;
            }
            else if (swipe.magnitude >= swipeThresholdPixels && skillMoves != null)
            {
                Vector3 worldDirection = player != null
                    ? player.ResolveInputDirection(swipe.normalized)
                    : new Vector3(swipe.x, 0f, swipe.y).normalized;
                skillMoves.TryExecuteGesture(worldDirection, false);
                lastTapTime = -1f;
            }
            else
            {
                lastTapTime = Time.unscaledTime;
                lastTapPosition = eventData.position;
            }

            activePointerId = int.MinValue;
            joystickInput = Vector2.zero;
            if (player != null)
                player.SetMoveInput(Vector2.zero);
            if (joystickHandle != null)
                joystickHandle.anchoredPosition = Vector2.zero;
            SetJoystickVisible(false);
        }

        public string GetActionLabel(MobileActionButton.Action action)
        {
            if (context == MobileActionContext.Defending)
            {
                switch (action)
                {
                    case MobileActionButton.Action.A: return "Slide Tackle";
                    case MobileActionButton.Action.B: return "Switch";
                    case MobileActionButton.Action.C: return "2nd Defender";
                }
            }

            switch (action)
            {
                case MobileActionButton.Action.A: return "Shoot";
                case MobileActionButton.Action.B: return "Low Pass";
                case MobileActionButton.Action.C: return "Lofted Cross";
                default: return string.Empty;
            }
        }

        public void SetContext(MobileActionContext value)
        {
            if (context == value)
                return;

            context = value;
            OnContextChanged.Invoke();
        }

        public void ToggleSprint()
        {
            if (player != null)
                player.ToggleSprint();
        }

        public void OnActionPressed(MobileActionButton.Action action)
        {
            if (context == MobileActionContext.Defending)
            {
                switch (action)
                {
                    case MobileActionButton.Action.A:
                        TryTackle();
                        break;
                    case MobileActionButton.Action.B:
                        if (teamManager != null && player != null)
                            teamManager.SelectClosestTeammate(player);
                        OnPlayerSwitchRequested.Invoke();
                        break;
                    case MobileActionButton.Action.C:
                        OnSecondDefenderRequested.Invoke();
                        break;
                }
                return;
            }

            if (action == MobileActionButton.Action.B)
            {
                if (player != null)
                    player.PassBall(joystickInput.sqrMagnitude > 0.01f ? joystickInput : Vector2.up, 0.55f, false);
                return;
            }

            charging = true;
            chargingLofted = action == MobileActionButton.Action.C;
            chargeStartedAt = Time.unscaledTime;
            currentPower = 0f;
            OnPowerChanged.Invoke(currentPower);
        }

        public void OnActionReleased(MobileActionButton.Action action)
        {
            if (!charging || (action != MobileActionButton.Action.A && action != MobileActionButton.Action.C))
                return;

            charging = false;
            if (player != null)
            {
                if (chargingLofted)
                    player.PassBall(joystickInput.sqrMagnitude > 0.01f ? joystickInput : Vector2.up, currentPower, true);
                else
                    player.Shoot(joystickInput.sqrMagnitude > 0.01f ? joystickInput : Vector2.up, currentPower, 0f);
            }

            currentPower = 0f;
            OnPowerChanged.Invoke(currentPower);
        }

        private void TryTackle()
        {
            if (ball == null || player == null || ball.Owner == null || ball.Owner.TeamId == player.TeamId)
                return;
            if (Vector3.Distance(player.transform.position, ball.transform.position) > tackleRange)
                return;

            Vector3 direction = player.transform.forward + Vector3.up * 0.12f;
            ball.Tackle(player, direction, tackleForce);
        }

        private void UpdateJoystick(PointerEventData eventData)
        {
            if (joystickBase == null || joystickHandle == null)
                return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    joystickBase,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPosition))
                return;

            Vector2 displacement = Vector2.ClampMagnitude(localPosition, joystickRadius);
            joystickInput = joystickRadius > 0f ? displacement / joystickRadius : Vector2.zero;
            joystickHandle.anchoredPosition = displacement;
            if (player != null)
                player.SetMoveInput(joystickInput);
        }

        private void SetJoystickVisible(bool visible)
        {
            if (joystickBase != null)
                joystickBase.gameObject.SetActive(visible);
        }
    }
}
