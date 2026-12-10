using UnityEngine;

namespace PeNaAreia.Gameplay
{
    /// <summary>Câmera lateral "de TV": acompanha a bola e o atleta ao longo da quadra.</summary>
    public class BroadcastCamera : MonoBehaviour
    {
        public Transform ball;
        public Transform athlete;

        public float height = 6.5f;
        public float distance = 15.5f;
        [Range(0f, 1f)] public float follow = 0.45f;
        public float smoothing = 3f;
        public float lookHeight = 1.4f;

        float currentX;

        void LateUpdate()
        {
            float targetX = 0f;
            int count = 0;
            if (ball) { targetX += ball.position.x; count++; }
            if (athlete) { targetX += athlete.position.x; count++; }
            if (count > 0) targetX = targetX / count * follow;

            currentX = Mathf.Lerp(currentX, targetX, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
            transform.position = new Vector3(currentX, height, -distance);
            transform.LookAt(new Vector3(currentX, lookHeight, 0f));
        }
    }
}
