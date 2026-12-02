using UnityEngine;

namespace KasiStreetFootball
{
    public class KickoffController : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private PlayerController kickoffPlayer;

        private void Start()
        {
            if (ball == null || kickoffPlayer == null)
            {
                Debug.LogError("KickoffController needs a ball and kickoff player.", this);
                return;
            }

            ball.transform.position = new Vector3(0f, 0.14f, 0f);
            kickoffPlayer.TryPossess(ball);
        }
    }
}
