using UnityEngine;
using UnityEngine.UI;

namespace KasiStreetFootball
{
    [RequireComponent(typeof(Slider))]
    public class MobilePowerGauge : MonoBehaviour
    {
        [SerializeField] private MobileInputHandler inputHandler;
        private Slider slider;

        private void Awake()
        {
            slider = GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.wholeNumbers = false;
        }

        private void OnEnable()
        {
            if (inputHandler != null)
                inputHandler.OnPowerChanged.AddListener(SetPower);
        }

        private void OnDisable()
        {
            if (inputHandler != null)
                inputHandler.OnPowerChanged.RemoveListener(SetPower);
        }

        public void SetPower(float value)
        {
            if (slider != null)
                slider.value = Mathf.Clamp01(value);
        }
    }
}
