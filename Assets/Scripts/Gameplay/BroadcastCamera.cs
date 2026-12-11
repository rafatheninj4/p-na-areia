using UnityEngine;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Câmera lateral "de TV": acompanha a bola e o atleta ao longo da quadra, sobe o olhar quando a bola sobe,
    /// fecha um pouco o zoom quando o lance está num lado só e balança de leve, como câmera de transmissão.
    /// </summary>
    public class BroadcastCamera : MonoBehaviour
    {
        public Transform ball;
        public Transform athlete;

        public float height = 6.2f;
        public float distance = 16f;
        [Range(0f, 1f)] public float follow = 0.55f;
        [Tooltip("Tempo de resposta da câmera (s). Menor = mais rápida")] public float smoothing = 0.45f;
        public float lookHeight = 1.3f;
        [Tooltip("Quanto o olhar acompanha a altura da bola (0 a 1)")] [Range(0f, 1f)] public float followHeight = 0.25f;
        [Tooltip("Zoom (graus de FOV) a menos quando o lance está perto do fundo da quadra")] public float zoomIn = 4f;
        [Tooltip("Balanço de câmera na mão (graus)")] public float sway = 0.25f;

        Camera cam;
        float baseFov;
        Vector3 focus, focusVelocity;
        float fovVelocity;

        void Awake()
        {
            cam = GetComponent<Camera>();
            baseFov = cam ? cam.fieldOfView : 36f;
            focus = new Vector3(0f, lookHeight, 0f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 target = Vector3.zero;
            float weight = 0f;
            if (ball) { target += ball.position * 0.6f; weight += 0.6f; }
            if (athlete) { target += athlete.position * 0.4f; weight += 0.4f; }
            if (weight > 0f) target /= weight;

            var desired = new Vector3(target.x * follow, lookHeight, Mathf.Clamp(target.z, -3f, 3f) * 0.25f);
            if (ball) desired.y += Mathf.Max(0f, ball.position.y - 2.5f) * followHeight;
            focus = Vector3.SmoothDamp(focus, desired, ref focusVelocity, smoothing, Mathf.Infinity, dt);

            transform.position = new Vector3(focus.x, height, -distance + focus.z * 0.5f);
            transform.LookAt(focus);

            if (sway > 0f)
            {
                float t = Time.time * 0.35f;
                transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * sway, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * sway, 0f);
            }

            if (cam)
            {
                float lateral = Mathf.Clamp01(Mathf.Abs(target.x) / 9f);
                float fov = baseFov - zoomIn * lateral;
                cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, fov, ref fovVelocity, 0.8f, Mathf.Infinity, dt);
            }
        }
    }
}
