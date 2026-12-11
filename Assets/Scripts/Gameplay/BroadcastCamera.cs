using UnityEngine;
using UnityEngine.Rendering;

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

        [Header("Câmera de cinema (comemoração)")]
        [Tooltip("Volume com desfoque de fundo, ligado só no close da comemoração")] public Volume cinema;
        [Tooltip("Duração do close depois de um ponto (s)")] public float duracaoPonto = 2f;
        float duracaoCinema = 2f;
        public float fovCinema = 26f;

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

        MatchMode partida;
        Transform[] alvosCinema;
        float tempoCinema, pesoCinema, giroCinema;

        void Start()
        {
            partida = FindAnyObjectByType<MatchMode>();
            if (partida) partida.PontoMarcado += AoMarcarPonto;
            if (cinema) cinema.weight = 0f;
            // Entrada em quadra: abre a partida com um giro lento em volta dos quatro atletas.
            if (partida && duracaoEntrada > 0f)
            {
                var lista = new System.Collections.Generic.List<Transform>();
                foreach (AthleteController a in partida.athletes) if (a) lista.Add(a.transform);
                if (lista.Count > 0) { alvosCinema = lista.ToArray(); tempoCinema = duracaoCinema = duracaoEntrada; entrada = true; }
            }
        }

        [Tooltip("Giro de câmera na entrada em quadra (s). 0 desliga")] public float duracaoEntrada = 3f;
        bool entrada;

        void OnDestroy()
        {
            if (partida) partida.PontoMarcado -= AoMarcarPonto;
        }

        void AoMarcarPonto(int time)
        {
            var lista = new System.Collections.Generic.List<Transform>();
            foreach (AthleteController a in partida.athletes) if (a && a.team == time) lista.Add(a.transform);
            if (lista.Count == 0) return;
            alvosCinema = lista.ToArray();
            entrada = false;
            tempoCinema = duracaoCinema = duracaoPonto;
            giroCinema = Random.value < 0.5f ? -1f : 1f;
        }

        /// <summary>Close baixo e girando devagar em volta da dupla que marcou, com fundo desfocado.</summary>
        bool Cinema(float dt)
        {
            tempoCinema -= dt;
            bool ativo = tempoCinema > 0f && alvosCinema != null;
            pesoCinema = Mathf.MoveTowards(pesoCinema, ativo && !entrada ? 1f : 0f, dt * 4f);
            if (cinema) cinema.weight = pesoCinema;
            if (!ativo) return false;

            Vector3 centro = Vector3.zero;
            foreach (Transform t in alvosCinema) centro += t.position;
            centro /= alvosCinema.Length;
            float progresso = 1f - tempoCinema / duracaoCinema;
            float lado = -Mathf.Sign(centro.x == 0f ? 1f : centro.x); // a câmera fica do lado da rede, olhando para o fundo
            float angulo = entrada
                ? Mathf.Lerp(-150f, -95f, Mathf.SmoothStep(0f, 1f, progresso))  // entrada: do fundo da quadra até a posição de TV
                : (lado > 0f ? 0f : 180f) + giroCinema * Mathf.Lerp(-25f, 25f, progresso);
            Vector3 dir = Quaternion.Euler(0f, angulo, 0f) * Vector3.right;
            float dist = entrada ? Mathf.Lerp(9f, 14f, progresso) : 4.8f + alvosCinema.Length * 0.6f;
            transform.position = centro + dir * dist + Vector3.up * (entrada ? Mathf.Lerp(1.4f, 4f, progresso) : 1.2f);
            transform.LookAt(centro + Vector3.up * 1.15f);
            if (cam) cam.fieldOfView = entrada ? Mathf.Lerp(32f, baseFov, progresso) : fovCinema;
            return true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (Cinema(dt)) { focusVelocity = Vector3.zero; return; }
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
