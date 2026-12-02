using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KasiStreetFootball
{
    public class MobileActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Action
        {
            A,
            B,
            C
        }

        [SerializeField] private MobileInputHandler inputHandler;
        [SerializeField] private Action action;
        [SerializeField] private Text label;

        private bool pressed;

        private void OnEnable()
        {
            if (inputHandler != null)
                inputHandler.OnContextChanged.AddListener(RefreshLabel);
            RefreshLabel();
        }

        private void OnDisable()
        {
            if (inputHandler != null)
                inputHandler.OnContextChanged.RemoveListener(RefreshLabel);
            if (pressed && inputHandler != null)
                inputHandler.OnActionReleased(action);
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pressed || inputHandler == null)
                return;

            pressed = true;
            inputHandler.OnActionPressed(action);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        public void RefreshLabel()
        {
            if (label != null && inputHandler != null)
                label.text = inputHandler.GetActionLabel(action);
        }

        private void Release()
        {
            if (!pressed)
                return;

            pressed = false;
            if (inputHandler != null)
                inputHandler.OnActionReleased(action);
        }
    }
}
