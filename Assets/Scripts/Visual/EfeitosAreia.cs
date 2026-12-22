using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Areia levantando: nuvem grande quando a bola cai, pequena nos toques e quando um atleta aterrissa de um pulo.
    /// Um único sistema de partículas para tudo (barato). O material vem da cena (criado pelo editor).
    /// </summary>
    public class EfeitosAreia : MonoBehaviour
    {
        public BallBody bola;
        public AthleteController[] atletas;
        [Tooltip("Material de partícula (URP Particles/Unlit) com textura redonda e suave")] public Material material;
        public Color cor = new Color(0.86f, 0.74f, 0.55f, 0.85f);

        ParticleSystem sistema;
        bool[] estavaNoChao;

        void Awake()
        {
            if (!bola) bola = FindAnyObjectByType<BallBody>();
            if (atletas == null || atletas.Length == 0) atletas = FindObjectsByType<AthleteController>();
            estavaNoChao = new bool[atletas.Length];
            for (int i = 0; i < atletas.Length; i++) estavaNoChao[i] = true;
            sistema = CriarSistema();
        }

        void OnEnable()
        {
            if (!bola) return;
            bola.BallEventRaised += AoEventoDaBola;
            bola.Touched += AoTocar;
        }

        void OnDisable()
        {
            if (!bola) return;
            bola.BallEventRaised -= AoEventoDaBola;
            bola.Touched -= AoTocar;
        }

        void Update()
        {
            for (int i = 0; i < atletas.Length; i++)
            {
                AthleteController a = atletas[i];
                if (!a) continue;
                bool noChao = a.IsGrounded;
                if (noChao && !estavaNoChao[i]) Soltar(a.transform.position, 14, 1.6f, 0.35f);
                estavaNoChao[i] = noChao;
            }
        }

        void AoEventoDaBola(BallEvent ev, Vector3 posicao)
        {
            if ((ev & BallEvent.HitGround) != 0) Soltar(new Vector3(posicao.x, 0.02f, posicao.z), 40, 3.2f, 0.6f);
        }

        void AoTocar(int jogador, TouchKind tipo, float qualidade)
        {
            foreach (AthleteController a in atletas)
                if (a && a.playerId == jogador) { Soltar(a.transform.position, 10, 1.2f, 0.3f); return; }
        }

        /// <summary>Passada de quem está correndo: um jato curto de grãos para trás do pé.</summary>
        public void Pisada(Vector3 posicao, AthleteController quem)
        {
            if (!quem || !quem.TryGetComponent(out CharacterController cc)) return;
            Vector3 v = cc.velocity;
            v.y = 0f;
            if (v.magnitude < 2.2f) return;
            Graos(posicao, Mathf.RoundToInt(v.magnitude * 2.5f), v.magnitude * 0.28f, -v.normalized * 0.7f);
        }

        /// <summary>Grãos soltos: pequenos, rápidos e que caem de volta. São eles que dão peso à areia.</summary>
        void Graos(Vector3 posicao, int quantidade, float velocidade, Vector3 rumo)
        {
            if (!sistema) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < quantidade; i++)
            {
                Vector2 c = Random.insideUnitCircle;
                p.position = new Vector3(posicao.x + c.x * 0.08f, 0.02f, posicao.z + c.y * 0.08f);
                p.velocity = (new Vector3(c.x, Random.Range(0.7f, 1.7f), c.y) + rumo) * (velocidade * Random.Range(0.6f, 1.2f));
                p.startSize = Random.Range(0.012f, 0.035f);
                p.startLifetime = Random.Range(0.35f, 0.7f);
                Color k = cor * Random.Range(0.75f, 1f);
                k.a = 1f;
                p.startColor = k;
                sistema.Emit(p, 1);
            }
        }

        /// <summary>Solta uma nuvem de areia no chão.</summary>
        public void Soltar(Vector3 posicao, int quantidade, float velocidade, float tamanho)
        {
            if (!sistema) return;
            Graos(posicao, quantidade * 2, velocidade * 1.1f, Vector3.zero);
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < quantidade; i++)
            {
                Vector2 c = Random.insideUnitCircle;
                p.position = new Vector3(posicao.x + c.x * 0.25f, 0.03f, posicao.z + c.y * 0.25f);
                p.velocity = new Vector3(c.x * velocidade, Random.Range(0.6f, 1.4f) * velocidade, c.y * velocidade);
                p.startSize = tamanho * Random.Range(0.6f, 1.3f);
                p.startLifetime = Random.Range(0.5f, 1.1f);
                p.startColor = cor * Random.Range(0.85f, 1.05f);
                p.rotation = Random.Range(0f, 360f);
                sistema.Emit(p, 1);
            }
        }

        ParticleSystem CriarSistema()
        {
            var go = new GameObject("ParticulasAreia");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 1200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.9f;
            var emissao = ps.emission;
            emissao.enabled = false;
            var forma = ps.shape;
            forma.enabled = false;

            var arrasto = ps.limitVelocityOverLifetime;
            arrasto.enabled = true;
            arrasto.drag = 2.5f;
            arrasto.multiplyDragByParticleSize = false;

            var tamanho = ps.sizeOverLifetime;
            tamanho.enabled = true;
            tamanho.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.6f));

            var alfa = ps.colorOverLifetime;
            alfa.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0f, 1f) });
            alfa.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }
    }
}
