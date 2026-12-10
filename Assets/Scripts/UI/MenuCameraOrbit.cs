using UnityEngine;

namespace PeNaAreia.UI
{
    /// <summary>Câmera do menu: gira devagar em volta da quadra.</summary>
    public class MenuCameraOrbit : MonoBehaviour
    {
        public Vector3 center = new Vector3(0f, 1.2f, 0f);
        public float radius = 15f;
        public float height = 4.5f;
        [Tooltip("Graus por segundo")] public float speed = 4f;
        public float startAngle = -90f;

        void LateUpdate()
        {
            float angle = (startAngle + Time.unscaledTime * speed) * Mathf.Deg2Rad;
            transform.position = center + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            transform.LookAt(center);
        }
    }
}
