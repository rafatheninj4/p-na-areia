using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Animação procedural provisória: anda, corre, pula, saca e faz os toques (pé, coxa, peito, cabeça, shark)
    /// sem nenhum clipe de animação. Cada membro "aponta" para uma direção calculada no espaço do atleta.
    /// Quando houver clipes de verdade (Mixamo ou captura por vídeo), este componente sai e entra um Animator Controller.
    /// </summary>
    [RequireComponent(typeof(AtletaVisual))]
    public class AtletaAnimacao : MonoBehaviour
    {
        [Tooltip("Velocidade de corrida que corresponde ao balanço máximo (m/s)")] public float velocidadeCheia = 6.5f;
        [Tooltip("Passos por metro andado")] public float passosPorMetro = 0.75f;
        [Tooltip("Duração da pose de toque (s)")] public float duracaoToque = 0.45f;
        [Tooltip("Rapidez com que os membros mudam de pose")] public float suavidade = 14f;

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

        void Awake()
        {
            visual = GetComponent<AtletaVisual>();
            atleta = GetComponent<AthleteController>();
        }

        public void Reiniciar()
        {
            anim = visual ? visual.Animator : null;
            if (!anim || !anim.isHuman) { anim = null; return; }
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

            // Volta tudo ao repouso e aplica a pose do frame.
            foreach (Membro m in Membros()) if (m != null) m.osso.localRotation = m.repouso;
            if (tronco) tronco.localRotation = troncoRepouso;
            if (peito) peito.localRotation = peitoRepouso;
            if (pescoco) pescoco.localRotation = pescocoRepouso;

            Pose(out Vector3 bE, out Vector3 abE, out Vector3 bD, out Vector3 abD,
                 out Vector3 cE, out Vector3 caE, out Vector3 cD, out Vector3 caD, out float inclinacao, out float cabeca);

            Inclinar(tronco, inclinacao * 0.5f);
            Inclinar(peito, inclinacao * 0.5f);
            Inclinar(pescoco, cabeca);

            float k = 1f - Mathf.Exp(-suavidade * dt);
            Apontar(bracoE, bE, k); Apontar(antebracoE, abE, k);
            Apontar(bracoD, bD, k); Apontar(antebracoD, abD, k);
            Apontar(coxaE, cE, k); Apontar(canelaE, caE, k);
            Apontar(coxaD, cD, k); Apontar(canelaD, caD, k);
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
                  out Vector3 cE, out Vector3 caE, out Vector3 cD, out Vector3 caD, out float inclinacao, out float cabeca)
        {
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
            inclinacao = 8f * corrida;
            cabeca = 0f;

            // No ar: pernas recolhidas e braços para cima (equilíbrio).
            if (noAr > 0f)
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
            }

            if (toque == Toque.Nenhum) return;
            float t = Mathf.Sin(Mathf.Clamp01(tempoToque / duracaoToque) * Mathf.PI);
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
                    break;
                case Toque.Peito:
                    inclinacao = -22f * t;
                    bE = new Vector3(-1f, -0.2f, -0.2f); bD = new Vector3(1f, -0.2f, -0.2f);
                    break;
                case Toque.Cabeca:
                    cabeca = 25f * t; inclinacao = 10f * t;
                    bE = new Vector3(-0.9f, -0.4f, 0f); bD = new Vector3(0.9f, -0.4f, 0f);
                    break;
                case Toque.Ataque:
                    // Shark attack: perna estendida alta, a outra recolhida, braços abertos.
                    coxa = new Vector3(0.35f * lado, 0.35f, 1f); canela = new Vector3(0.35f * lado, 0.45f, 1f);
                    bE = new Vector3(-1f, 0.2f, -0.3f); bD = new Vector3(1f, 0.2f, -0.3f);
                    inclinacao = -15f * t;
                    break;
                case Toque.Saque:
                    coxa = new Vector3(0.05f, -0.2f, 1f); canela = new Vector3(0f, -0.1f, 1f);
                    break;
            }

            if (coxa != Vector3.zero)
            {
                if (lado > 0f) { cD = Vector3.Lerp(cD, coxa, t); caD = Vector3.Lerp(caD, canela, t); }
                else { cE = Vector3.Lerp(cE, coxa, t); caE = Vector3.Lerp(caE, canela, t); }
            }
        }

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
