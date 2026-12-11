using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Animação do atleta em duas camadas:
    /// 1. Clipes de verdade no Animator (parado, andar, trote, sprint, pulo em 3 tempos, 3 comemorações, 2 reações de ponto perdido), quando há um controlador
    ///    (Assets/Art/Animacoes/Atleta.controller, clipes CC0 da Universal Animation Library do Quaternius).
    /// 2. Por cima, os gestos do futevôlei que não existem em biblioteca nenhuma (pé, coxa, peito, cabeça, shark, saque):
    ///    cada membro "aponta" para uma direção no espaço do atleta, misturado ao clipe pelo peso do gesto.
    /// Sem controlador, tudo continua procedural como antes.
    /// </summary>
    [RequireComponent(typeof(AtletaVisual))]
    public class AtletaAnimacao : MonoBehaviour
    {
        [Tooltip("Velocidade de corrida que corresponde ao balanço máximo (m/s)")] public float velocidadeCheia = 6.5f;
        [Tooltip("Passos por metro andado")] public float passosPorMetro = 0.75f;
        [Tooltip("Duração da pose de toque (s)")] public float duracaoToque = 0.45f;
        [Tooltip("Rapidez com que os membros mudam de pose")] public float suavidade = 14f;
        [Tooltip("Animator Controller com os clipes (opcional). Sem ele, a animação é toda procedural.")]
        public RuntimeAnimatorController controlador;
        [Tooltip("Tempo da comemoração depois de um ponto do time (s)")] public float duracaoComemoracao = 2.2f;

        static readonly int ParamVelocidade = Animator.StringToHash("Velocidade");
        static readonly int ParamNoAr = Animator.StringToHash("NoAr");
        static readonly int ParamComemorar = Animator.StringToHash("Comemorar");
        static readonly int ParamLamentar = Animator.StringToHash("Lamentar");
        static readonly int ParamVariante = Animator.StringToHash("Variante");
        const int VariantesComemoracao = 3, VariantesLamento = 2;

        enum Toque { Nenhum, Pe, Coxa, Peito, Cabeca, Levantamento, Ataque, Saque }

        class Membro
        {
            public Transform osso, filho;
            public Quaternion repouso;
            public Vector3 dirAtual; // no espaço do atleta
        }

        AtletaVisual visual;
        AthleteController atleta;
        Animator anim;
        Membro bracoE, antebracoE, bracoD, antebracoD, coxaE, canelaE, coxaD, canelaD;
        Transform tronco, peito, pescoco;
        Quaternion troncoRepouso, peitoRepouso, pescocoRepouso;

        Vector3 ultimaPos;
        float fase, velocidade, noAr;
        string ultimoToque = "";
        Toque toque;
        float tempoToque;
        bool pernaDireita = true;
        bool comClipes;
        MatchMode partida;
        Vector3[] alvo = new Vector3[8];
        int mexidos; // bit i = membro i comandado pelo gesto (ordem de Membros())

        void Awake()
        {
            visual = GetComponent<AtletaVisual>();
            atleta = GetComponent<AthleteController>();
        }

        void Start()
        {
            partida = FindAnyObjectByType<MatchMode>();
            if (partida) partida.PontoMarcado += AoMarcarPonto;
        }

        void OnDestroy()
        {
            if (partida) partida.PontoMarcado -= AoMarcarPonto;
        }

        void AoMarcarPonto(int timeVencedor)
        {
            if (!comClipes || !atleta) return;
            // Quem ganhou o ponto comemora (uma das 3 comemorações, sorteada); quem perdeu reage (um dos 2 lamentos).
            bool ganhou = atleta.team == timeVencedor;
            anim.SetInteger(ParamVariante, Random.Range(0, ganhou ? VariantesComemoracao : VariantesLamento));
            anim.SetTrigger(ganhou ? ParamComemorar : ParamLamentar);
        }

        public void Reiniciar()
        {
            anim = visual ? visual.Animator : null;
            if (!anim || !anim.isHuman) { anim = null; return; }
            if (controlador)
            {
                anim.runtimeAnimatorController = controlador;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            comClipes = anim.runtimeAnimatorController != null;
            bracoE = Criar(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm);
            antebracoE = Criar(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            bracoD = Criar(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
            antebracoD = Criar(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            coxaE = Criar(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg);
            canelaE = Criar(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            coxaD = Criar(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg);
            canelaD = Criar(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            tronco = anim.GetBoneTransform(HumanBodyBones.Spine);
            peito = anim.GetBoneTransform(HumanBodyBones.Chest) ?? tronco;
            pescoco = anim.GetBoneTransform(HumanBodyBones.Neck);
            if (tronco) troncoRepouso = tronco.localRotation;
            if (peito) peitoRepouso = peito.localRotation;
            if (pescoco) pescocoRepouso = pescoco.localRotation;
            ultimaPos = transform.position;
        }

        Membro Criar(HumanBodyBones osso, HumanBodyBones filho)
        {
            Transform o = anim.GetBoneTransform(osso), f = anim.GetBoneTransform(filho);
            if (!o || !f) return null;
            return new Membro
            {
                osso = o, filho = f, repouso = o.localRotation,
                dirAtual = transform.InverseTransformDirection((f.position - o.position).normalized),
            };
        }

        void LateUpdate()
        {
            if (!anim) { if (visual && visual.Animator) Reiniciar(); if (!anim) return; }
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);

            Vector3 delta = transform.position - ultimaPos;
            ultimaPos = transform.position;
            float vertical = delta.y / dt;
            delta.y = 0f;
            velocidade = Mathf.Lerp(velocidade, delta.magnitude / dt, 1f - Mathf.Exp(-10f * dt));
            fase += delta.magnitude * passosPorMetro * Mathf.PI;
            bool noChao = atleta ? atleta.IsGrounded : Mathf.Abs(vertical) < 0.5f;
            noAr = Mathf.MoveTowards(noAr, noChao ? 0f : 1f, dt * 8f);
            DetectarToque();
            tempoToque -= dt;
            if (tempoToque <= 0f) toque = Toque.Nenhum;

            if (comClipes)
            {
                // O Animator já posou o corpo neste frame; só passa os parâmetros e põe o gesto por cima.
                anim.SetFloat(ParamVelocidade, velocidade, 0.08f, dt);
                anim.SetBool(ParamNoAr, noAr > 0.5f);
            }
            else
            {
                // Sem clipes: volta tudo ao repouso e a pose inteira é procedural.
                foreach (Membro m in Membros()) if (m != null) m.osso.localRotation = m.repouso;
                if (tronco) tronco.localRotation = troncoRepouso;
                if (peito) peito.localRotation = peitoRepouso;
                if (pescoco) pescoco.localRotation = pescocoRepouso;
            }

            mexidos = 0;
            Pose(out Vector3 bE, out Vector3 abE, out Vector3 bD, out Vector3 abD,
                 out Vector3 cE, out Vector3 caE, out Vector3 cD, out Vector3 caD, out float inclinacao, out float cabeca, out float peso);
            alvo[0] = bE; alvo[1] = abE; alvo[2] = bD; alvo[3] = abD; alvo[4] = cE; alvo[5] = caE; alvo[6] = cD; alvo[7] = caD;

            Inclinar(tronco, inclinacao * 0.5f);
            Inclinar(peito, inclinacao * 0.5f);
            Inclinar(pescoco, cabeca);

            float k = 1f - Mathf.Exp(-suavidade * dt);
            int i = 0;
            foreach (Membro m in Membros())
            {
                if (!comClipes) Apontar(m, alvo[i], k);
                else if ((mexidos & (1 << i)) != 0) Misturar(m, alvo[i], peso);
                else if (m != null) m.dirAtual = transform.InverseTransformDirection((m.filho.position - m.osso.position).normalized);
                i++;
            }
        }

        /// <summary>Mistura a direção do clipe com a do gesto (peso 0 = só clipe, 1 = só gesto).</summary>
        void Misturar(Membro m, Vector3 alvoLocal, float peso)
        {
            if (m == null) return;
            Vector3 atual = (m.filho.position - m.osso.position).normalized;
            Vector3 gesto = transform.TransformDirection(alvoLocal.normalized);
            Vector3 final = Vector3.Slerp(atual, gesto, Mathf.Clamp01(peso));
            m.osso.rotation = Quaternion.FromToRotation(atual, final) * m.osso.rotation;
            m.dirAtual = transform.InverseTransformDirection(final);
        }

        System.Collections.Generic.IEnumerable<Membro> Membros()
        {
            yield return bracoE; yield return antebracoE; yield return bracoD; yield return antebracoD;
            yield return coxaE; yield return canelaE; yield return coxaD; yield return canelaD;
        }

        void DetectarToque()
        {
            if (!atleta) return;
            string rotulo = atleta.LastTouchLabel ?? "";
            if (rotulo == ultimoToque) return;
            ultimoToque = rotulo;
            if (rotulo.Length == 0) return;

            string r = rotulo.ToLowerInvariant();
            if (r.StartsWith("saque")) toque = Toque.Saque;
            else if (r.StartsWith("ataque")) toque = Toque.Ataque;
            else if (r.StartsWith("levant")) toque = Toque.Levantamento;
            else if (r.StartsWith("cabe")) toque = Toque.Cabeca;
            else if (r.Contains("peito")) toque = Toque.Peito;
            else if (r.Contains("coxa")) toque = Toque.Coxa;
            else toque = Toque.Pe;
            tempoToque = duracaoToque;
            pernaDireita = !pernaDireita || toque == Toque.Saque;
        }

        /// <summary>Direções dos membros no espaço do atleta (x direita, y cima, z frente).</summary>
        void Pose(out Vector3 bE, out Vector3 abE, out Vector3 bD, out Vector3 abD,
                  out Vector3 cE, out Vector3 caE, out Vector3 cD, out Vector3 caD, out float inclinacao, out float cabeca, out float peso)
        {
            peso = 0f;
            float corrida = Mathf.Clamp01(velocidade / velocidadeCheia);
            float s = Mathf.Sin(fase);
            float balanco = 0.15f + 0.65f * corrida;

            // Base: em pé, joelhos levemente dobrados (posição de espera do futevôlei).
            float esperaJoelho = 0.18f * (1f - corrida);
            cE = new Vector3(-0.06f, -1f, esperaJoelho + s * balanco * Mathf.Min(1f, corrida * 3f));
            cD = new Vector3(0.06f, -1f, esperaJoelho - s * balanco * Mathf.Min(1f, corrida * 3f));
            caE = new Vector3(0f, -1f, -esperaJoelho - Mathf.Max(0f, -s) * 1.1f * corrida);
            caD = new Vector3(0f, -1f, -esperaJoelho - Mathf.Max(0f, s) * 1.1f * corrida);
            bE = new Vector3(-0.28f, -1f, -s * balanco * 0.8f);
            bD = new Vector3(0.28f, -1f, s * balanco * 0.8f);
            abE = new Vector3(-0.1f, -1f + 0.5f * corrida, 0.25f + 0.6f * corrida);
            abD = new Vector3(0.1f, -1f + 0.5f * corrida, 0.25f + 0.6f * corrida);
            inclinacao = comClipes ? 0f : 8f * corrida; // os clipes de corrida já inclinam o tronco
            cabeca = 0f;

            // No ar: pernas recolhidas e braços para cima (equilíbrio). Com clipes, quem faz isso é o clipe de pulo.
            if (noAr > 0f && !comClipes)
            {
                cE = Vector3.Lerp(cE, new Vector3(-0.15f, -0.6f, 0.6f), noAr);
                cD = Vector3.Lerp(cD, new Vector3(0.15f, -0.8f, 0.3f), noAr);
                caE = Vector3.Lerp(caE, new Vector3(0f, -1f, -0.4f), noAr);
                caD = Vector3.Lerp(caD, new Vector3(0f, -1f, -0.6f), noAr);
                bE = Vector3.Lerp(bE, new Vector3(-0.8f, 0.3f, 0.2f), noAr);
                bD = Vector3.Lerp(bD, new Vector3(0.8f, 0.3f, 0.2f), noAr);
            }

            if (atleta && atleta.IsServing && toque == Toque.Nenhum)
            {
                // Segura a bola na frente com a mão esquerda, esperando o chute.
                bE = new Vector3(-0.15f, -0.35f, 1f);
                abE = new Vector3(0.1f, 0f, 1f);
                cD = new Vector3(0.1f, -1f, -0.35f * atleta.ServeCharge01);
                mexidos |= Bit(0) | Bit(1) | Bit(6);
                peso = 1f;
            }

            if (toque == Toque.Nenhum) return;
            float t = Mathf.Sin(Mathf.Clamp01(tempoToque / duracaoToque) * Mathf.PI);
            peso = Mathf.Clamp01(t * 1.6f); // chega rápido na pose do toque e segura o contato
            float lado = pernaDireita ? 1f : -1f;
            Vector3 coxa = Vector3.zero, canela = Vector3.zero;

            switch (toque)
            {
                case Toque.Pe:
                    coxa = new Vector3(0.1f * lado, -0.75f, 0.65f); canela = new Vector3(0f, -0.55f, 0.85f);
                    break;
                case Toque.Coxa:
                    coxa = new Vector3(0.05f * lado, 0f, 1f); canela = new Vector3(0f, -1f, 0.1f);
                    break;
                case Toque.Levantamento:
                    coxa = new Vector3(0.1f * lado, -0.35f, 1f); canela = new Vector3(0f, -0.4f, 0.9f);
                    bE = new Vector3(-0.9f, -0.3f, 0.2f); bD = new Vector3(0.9f, -0.3f, 0.2f);
                    mexidos |= Bit(0) | Bit(2);
                    break;
                case Toque.Peito:
                    inclinacao = -22f * t;
                    bE = new Vector3(-1f, -0.2f, -0.2f); bD = new Vector3(1f, -0.2f, -0.2f);
                    mexidos |= Bit(0) | Bit(2);
                    break;
                case Toque.Cabeca:
                    cabeca = 25f * t; inclinacao = 10f * t;
                    bE = new Vector3(-0.9f, -0.4f, 0f); bD = new Vector3(0.9f, -0.4f, 0f);
                    mexidos |= Bit(0) | Bit(2);
                    break;
                case Toque.Ataque:
                    // Shark attack: perna estendida alta, a outra recolhida, braços abertos.
                    coxa = new Vector3(0.35f * lado, 0.35f, 1f); canela = new Vector3(0.35f * lado, 0.45f, 1f);
                    bE = new Vector3(-1f, 0.2f, -0.3f); bD = new Vector3(1f, 0.2f, -0.3f);
                    inclinacao = -15f * t;
                    mexidos |= Bit(0) | Bit(2);
                    break;
                case Toque.Saque:
                    coxa = new Vector3(0.05f, -0.2f, 1f); canela = new Vector3(0f, -0.1f, 1f);
                    break;
            }

            if (coxa != Vector3.zero)
            {
                mexidos |= lado > 0f ? Bit(6) | Bit(7) : Bit(4) | Bit(5);
                if (lado > 0f) { cD = Vector3.Lerp(cD, coxa, t); caD = Vector3.Lerp(caD, canela, t); }
                else { cE = Vector3.Lerp(cE, coxa, t); caE = Vector3.Lerp(caE, canela, t); }
            }
        }

        static int Bit(int i) => 1 << i;

        void Apontar(Membro m, Vector3 alvoLocal, float k)
        {
            if (m == null) return;
            m.dirAtual = Vector3.Slerp(m.dirAtual, alvoLocal.normalized, k);
            Vector3 alvo = transform.TransformDirection(m.dirAtual);
            Vector3 atual = (m.filho.position - m.osso.position).normalized;
            m.osso.rotation = Quaternion.FromToRotation(atual, alvo) * m.osso.rotation;
        }

        void Inclinar(Transform osso, float graus)
        {
            if (!osso || Mathf.Abs(graus) < 0.01f) return;
            osso.rotation = Quaternion.AngleAxis(graus, transform.right) * osso.rotation;
        }
    }
}
