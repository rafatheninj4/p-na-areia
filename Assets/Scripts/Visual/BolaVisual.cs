using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Dá vida à bola sem mexer na física: amassa e volta no toque, no quique e na rede, rola quando está no chão
    /// e desliza entre os passos da simulação (a física roda a 50 Hz, a tela pode ser mais rápida).
    /// Hierarquia: Bola (BallBody) > Amassado (este transform) > Malha (gira com o efeito).
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class BolaVisual : MonoBehaviour
    {
        public BallBody bola;
        [Tooltip("Filho que recebe a escala do amassado")] public Transform amassado;
        [Tooltip("Amassado máximo (0,3 = fica com 70% da altura)")] public float maximo = 0.28f;
        public float frequencia = 46f, amortecimento = 13f;

        Vector3 eixo = Vector3.up;
        float forca, tempo = 10f;

        /// <summary>Escala atual no eixo da batida (1 = redonda).</summary>
        public float Achatamento => amassado ? amassado.localScale.y : 1f;

        void OnEnable()
        {
            if (!bola) bola = GetComponentInParent<BallBody>();
            if (!bola) return;
            bola.BallEventRaised += AoEvento;
            bola.Touched += AoTocar;
        }

        void OnDisable()
        {
            if (!bola) return;
            bola.BallEventRaised -= AoEvento;
            bola.Touched -= AoTocar;
        }

        void AoEvento(BallEvent ev, Vector3 posicao)
        {
            if ((ev & BallEvent.HitNet) != 0) Amassar(Vector3.right, 6f);
            if ((ev & BallEvent.HitGround) != 0) Amassar(Vector3.up, 7f);
        }

        void AoTocar(int jogador, TouchKind tipo, float qualidade)
        {
            Vector3 v = bola.State.velocity;
            Amassar(v.sqrMagnitude > 0.01f ? v.normalized : Vector3.up, tipo == TouchKind.Dominio ? 5f : v.magnitude);
        }

        /// <summary>Bate na bola na direção dada; velocidade em m/s.</summary>
        public void Amassar(Vector3 direcao, float velocidade)
        {
            eixo = direcao.normalized;
            forca = Mathf.Clamp01(velocidade / 18f) * maximo;
            tempo = 0f;
        }

        void LateUpdate()
        {
            if (!bola || !amassado) return;
            float dt = Time.deltaTime;
            tempo += dt;

            float a = forca * Mathf.Exp(-amortecimento * tempo) * Mathf.Cos(frequencia * tempo);
            // Guarda o giro da malha no mundo: só a escala muda de eixo.
            Quaternion giro = bola.visual ? bola.visual.rotation : Quaternion.identity;
            amassado.rotation = Quaternion.FromToRotation(Vector3.up, eixo);
            float y = 1f - a, xz = 1f / Mathf.Sqrt(Mathf.Max(0.3f, y)); // o volume não muda
            amassado.localScale = Mathf.Abs(a) < 0.002f ? Vector3.one : new Vector3(xz, y, xz);

            BallState s = bola.State;
            float r = bola.Parameters.radius;
            bool rolando = !bola.IsHeld && s.position.y < r + 0.02f && Mathf.Abs(s.velocity.y) < 0.6f;
            if (rolando)
            {
                var plano = new Vector3(s.velocity.x, 0f, s.velocity.z);
                giro = Quaternion.AngleAxis(plano.magnitude / r * Mathf.Rad2Deg * dt, Vector3.Cross(Vector3.up, plano.normalized)) * giro;
            }
            if (bola.visual) bola.visual.rotation = giro;

            float adiante = bola.IsHeld ? 0f : Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
            Vector3 pos = s.position + s.velocity * adiante;
            pos.y = Mathf.Max(pos.y, r);
            amassado.position = bola.IsHeld || (bola.transform.position - s.position).sqrMagnitude > 1e-4f ? bola.transform.position : pos;
        }
    }
}
