using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Animação do atleta em camadas, sem mexer na jogabilidade:
    /// 1. Clipes no Animator (parado, andar, trote, sprint, pulo, comemorações, lamentos; CC0 do Quaternius).
    /// 2. Postura de futevôlei: base baixa esperando a bola, corpo virado e cabeça acompanhando a bola, tronco que sente a aceleração
    ///    e joelhos que absorvem a queda do pulo.
    /// 3. Golpes (GestosFutevolei): prevê quando a bola chega, arma o corpo antes, encosta o pé, a coxa ou a cabeça na bola
    ///    na hora do contato e continua o movimento depois.
    /// 4. Pés plantados: a perna de apoio não escorrega quando o quadril desce.
    /// </summary>
    [RequireComponent(typeof(AtletaVisual))]
    public class AtletaAnimacao : MonoBehaviour
    {
        [Tooltip("Animator Controller com os clipes")] public RuntimeAnimatorController controlador;
        [Tooltip("Quanto o quadril desce esperando a bola (m)")] public float baseBaixa = 0.075f;
        [Tooltip("Rapidez com que o corpo troca de pose nos golpes")] public float suavidade = 30f;

        static readonly int ParamVelocidade = Animator.StringToHash("Velocidade");
        static readonly int ParamNoAr = Animator.StringToHash("NoAr");
        static readonly int ParamComemorar = Animator.StringToHash("Comemorar");
        static readonly int ParamLamentar = Animator.StringToHash("Lamentar");
        static readonly int ParamVariante = Animator.StringToHash("Variante");
        const int VariantesComemoracao = 3, VariantesLamento = 2;

        class Lado
        {
            public Transform coxa, canela, pe, dedos, braco, antebraco, mao;
        }

        AtletaVisual visual;
        AthleteController atleta;
        MatchMode partida;
        BallBody bola;
        Animator anim;
        Lado esq, dir;
        Transform quadril, coluna, peito, pescoco, cabeca;
        Quaternion giroModelo;

        // Movimento do corpo
        Vector3 ultimaPos, ultimaVel, aceleracao;
        float velocidade, noAr, giroBola, quedaPulo, velQueda, velVertical, espera, pesoOlhar, comemorando;
        bool estavaNoAr;

        // Golpe em andamento
        Gesto gesto;
        float tempoGesto;      // s em relação ao contato
        bool contatoFeito, ladoDireito = true;
        float pesoAtual;
        PoseGesto poseAtual;
        Vector3 pontoContato;

        /// <summary>Golpe que o corpo está fazendo (ou preparando) agora.</summary>
        public Gesto GestoAtual => gesto;
        /// <summary>Tempo em relação ao contato com a bola (s): negativo no preparo.</summary>
        public float TempoDoGesto => tempoGesto;
        /// <summary>Ponto do corpo que bate na bola (pé, joelho, peito ou cabeça), depois da pose deste quadro.</summary>
        public Vector3 PontoDeContato { get; private set; }

        void Awake()
        {
            visual = GetComponent<AtletaVisual>();
            atleta = GetComponent<AthleteController>();
        }

        void Start()
        {
            partida = FindAnyObjectByType<MatchMode>();
            if (partida) partida.PontoMarcado += AoMarcarPonto;
            bola = atleta && atleta.ball ? atleta.ball : FindAnyObjectByType<BallBody>();
            if (bola) bola.Touched += AoTocar;
        }

        void OnDestroy()
        {
            if (partida) partida.PontoMarcado -= AoMarcarPonto;
            if (bola) bola.Touched -= AoTocar;
        }

        void AoMarcarPonto(int timeVencedor)
        {
            if (!anim || !atleta) return;
            // Quem ganhou o ponto comemora (uma das 3 comemorações, sorteada); quem perdeu reage (um dos 2 lamentos).
            bool ganhou = atleta.team == timeVencedor;
            anim.SetInteger(ParamVariante, Random.Range(0, ganhou ? VariantesComemoracao : VariantesLamento));
            anim.SetTrigger(ganhou ? ParamComemorar : ParamLamentar);
            comemorando = 2.5f;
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
            esq = new Lado
            {
                coxa = O(HumanBodyBones.LeftUpperLeg), canela = O(HumanBodyBones.LeftLowerLeg), pe = O(HumanBodyBones.LeftFoot), dedos = O(HumanBodyBones.LeftToes),
                braco = O(HumanBodyBones.LeftUpperArm), antebraco = O(HumanBodyBones.LeftLowerArm), mao = O(HumanBodyBones.LeftHand),
            };
            dir = new Lado
            {
                coxa = O(HumanBodyBones.RightUpperLeg), canela = O(HumanBodyBones.RightLowerLeg), pe = O(HumanBodyBones.RightFoot), dedos = O(HumanBodyBones.RightToes),
                braco = O(HumanBodyBones.RightUpperArm), antebraco = O(HumanBodyBones.RightLowerArm), mao = O(HumanBodyBones.RightHand),
            };
            quadril = O(HumanBodyBones.Hips);
            coluna = O(HumanBodyBones.Spine);
            peito = O(HumanBodyBones.UpperChest) ?? O(HumanBodyBones.Chest) ?? coluna;
            pescoco = O(HumanBodyBones.Neck);
            cabeca = O(HumanBodyBones.Head);
            giroModelo = visual.Modelo.localRotation;
            giroBola = 0f;
            ultimaPos = transform.position;
            ultimaVel = Vector3.zero;
            gesto = Gesto.Nenhum;
        }

        Transform O(HumanBodyBones b)
        {
            Transform t = anim.GetBoneTransform(b);
            return t ? t : null;
        }

        // ---------------------------------------------------------------- quadro a quadro

        void LateUpdate()
        {
            if (!anim) { if (visual && visual.Animator) Reiniciar(); if (!anim) return; }
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);

            MedirMovimento(dt);
            anim.SetFloat(ParamVelocidade, velocidade, 0.08f, dt);
            anim.SetBool(ParamNoAr, noAr > 0.5f);
            comemorando -= dt;

            AtualizarGesto(dt);
            Vector3 peE = esq.pe ? esq.pe.position : default, peD = dir.pe ? dir.pe.position : default;
            Quaternion giroPeE = esq.pe ? esq.pe.rotation : default, giroPeD = dir.pe ? dir.pe.rotation : default;

            Postura(dt, out float desce, out float inclina, out float lateral);
            PoseGesto g = poseAtual;
            float w = pesoAtual, s = ladoDireito ? 1f : -1f;
            float subida = 0f;
            if (w > 0f)
            {
                desce = Mathf.Lerp(desce, g.quadril, w);
                inclina = Mathf.Lerp(inclina, g.inclina, w);
                lateral = Mathf.Lerp(lateral, g.lateral * s, w);
                subida = AlcancarComOCorpo(ref desce, w);
            }

            // Quadril e tronco
            if (quadril)
            {
                quadril.position += Vector3.up * desce;
                if (w > 0f) quadril.rotation = Quaternion.AngleAxis(g.giro * s * w * 0.6f, Vector3.up) * quadril.rotation;
            }
            Vector3 eixoLado = Frente(giroBola) * Vector3.right, eixoFrente = Frente(giroBola) * Vector3.forward;
            Girar(quadril, eixoLado, inclina * (gesto == Gesto.Ataque ? 0.45f * w : 0.2f));
            Girar(coluna, eixoLado, inclina * 0.4f);
            Girar(peito, eixoLado, inclina * 0.4f);
            Girar(coluna, eixoFrente, -lateral * 0.5f);
            Girar(peito, eixoFrente, -lateral * 0.5f);
            if (w > 0f) Girar(peito, Vector3.up, -g.giro * s * w * 0.9f); // ombros giram ao contrário do quadril

            OlharParaABola(dt, w * g.cabeca);

            // Braços do golpe
            if (w > 0f)
            {
                Lado f = ladoDireito ? dir : esq, o = ladoDireito ? esq : dir;
                Apontar(f.braco, f.antebraco, Local(g.braco, s), w); Apontar(f.antebraco, f.mao, Local(g.antebraco, s), w);
                Apontar(o.braco, o.antebraco, Local(g.bracoO, s), w); Apontar(o.antebraco, o.mao, Local(g.antebracoO, s), w);
            }
            if (atleta && atleta.IsServing) SegurarBola();

            Pernas(g, w, s, subida, peE, peD, giroPeE, giroPeD);
            MarcarPontoDeContato();
        }

        Quaternion Frente(float graus) => transform.rotation * Quaternion.Euler(0f, graus, 0f);

        /// <summary>Direção da pose (lado da perna que bate = +x) para o mundo, já com o corpo virado para a bola.</summary>
        Vector3 Local(Vector3 d, float s) => Frente(giroBola) * new Vector3(d.x * s, d.y, d.z);

        void MedirMovimento(float dt)
        {
            Vector3 delta = transform.position - ultimaPos;
            ultimaPos = transform.position;
            if (delta.sqrMagnitude > 1f) delta = Vector3.zero; // teleporte (saque, troca de lado)
            velVertical = delta.y / dt;
            delta.y = 0f;
            Vector3 vel = delta / dt;
            velocidade = Mathf.Lerp(velocidade, vel.magnitude, 1f - Mathf.Exp(-10f * dt));
            aceleracao = Vector3.Lerp(aceleracao, Vector3.ClampMagnitude((vel - ultimaVel) / dt, 18f), 1f - Mathf.Exp(-7f * dt));
            ultimaVel = vel;

            bool chao = !atleta || atleta.IsGrounded;
            noAr = Mathf.MoveTowards(noAr, chao ? 0f : 1f, dt * 8f);
            // Mola dos joelhos: a queda empurra o quadril para baixo e ele volta.
            if (chao && estavaNoAr) velQueda = -1.9f;
            estavaNoAr = !chao;
            velQueda += (-quedaPulo * 210f - velQueda * 19f) * dt;
            quedaPulo = Mathf.Clamp(quedaPulo + velQueda * dt, -0.2f, 0.03f);
        }

        void Postura(float dt, out float desce, out float inclina, out float lateral)
        {
            bool emJogo = bola && bola.IsLive && comemorando <= 0f;
            float parado = 1f - Mathf.Clamp01(velocidade / 3f);
            espera = Mathf.MoveTowards(espera, emJogo ? parado : 0f, dt * 3.5f);

            // Parado, o corpo vira para a bola (só o modelo: a direção do jogo continua igual).
            float alvo = 0f;
            if (bola && comemorando <= 0f && noAr < 0.5f && (velocidade < 0.6f || gesto != Gesto.Nenhum))
            {
                Vector3 d = transform.InverseTransformPoint(gesto != Gesto.Nenhum ? pontoContato : bola.transform.position);
                if (new Vector2(d.x, d.z).sqrMagnitude > 0.05f) alvo = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -70f, 70f);
                if (atleta && atleta.IsServing) alvo = 0f;
            }
            giroBola = Mathf.Lerp(giroBola, alvo, 1f - Mathf.Exp(-(gesto != Gesto.Nenhum ? 12f : 5f) * dt));
            visual.Modelo.localRotation = Quaternion.Euler(0f, giroBola, 0f) * giroModelo;

            Vector3 a = Quaternion.Inverse(Frente(giroBola)) * aceleracao;
            desce = -baseBaixa * espera + quedaPulo;
            inclina = 13f * espera + Mathf.Clamp(a.z * 0.9f, -12f, 12f) - quedaPulo * 90f;
            lateral = Mathf.Clamp(-a.x * 0.9f, -12f, 12f);
        }

        // ---------------------------------------------------------------- golpes

        static Gesto DoToque(TouchKind tipo, float altura)
        {
            switch (tipo)
            {
                case TouchKind.Levantamento: return Gesto.Levantamento;
                case TouchKind.Cabecada: return Gesto.Cabeca;
                case TouchKind.Ataque: return Gesto.Ataque;
                case TouchKind.Saque: return Gesto.Saque;
                default: return altura < 0.6f ? Gesto.Pe : altura < 1.1f ? Gesto.Coxa : Gesto.Peito; // igual a TouchProfiles.BodyPartName
            }
        }

        void AoTocar(int jogador, TouchKind tipo, float qualidade)
        {
            if (!atleta || jogador != atleta.playerId || !isActiveAndEnabled) return;
            Gesto novo = DoToque(tipo, bola.State.position.y - transform.position.y);
            if (gesto == Gesto.Nenhum) EscolherLado(bola.State.position);
            gesto = novo;
            tempoGesto = 0f;
            contatoFeito = true;
            pontoContato = bola.State.position;
        }

        void EscolherLado(Vector3 ponto)
        {
            float x = Vector3.Dot(ponto - transform.position, Frente(giroBola) * Vector3.right);
            // Bate com a perna do lado da bola; bola no meio, usa a direita.
            ladoDireito = x > -0.12f;
        }

        void AtualizarGesto(float dt)
        {
            if (contatoFeito)
            {
                tempoGesto += dt;
                if (tempoGesto >= GestosFutevolei.Continuacao) { gesto = Gesto.Nenhum; contatoFeito = false; }
            }
            else if (!Prever(out Gesto previsto, out float falta, out Vector3 ponto)) gesto = Gesto.Nenhum;
            else
            {
                if (gesto == Gesto.Nenhum) EscolherLado(ponto);
                gesto = previsto;
                tempoGesto = -falta;
                pontoContato = ponto;
            }

            float alvoPeso = gesto == Gesto.Nenhum ? 0f : GestosFutevolei.Peso(tempoGesto);
            float k = 1f - Mathf.Exp(-suavidade * dt);
            if (atleta && atleta.IsServing && gesto == Gesto.Nenhum)
            {
                // Segurando a força do saque: a perna vai armando atrás.
                gesto = Gesto.Saque;
                ladoDireito = true;
                alvoPeso = Mathf.SmoothStep(0f, 1f, atleta.ServeCharge01 * 1.4f);
                tempoGesto = -GestosFutevolei.Preparo;
                poseAtual = PoseGesto.Lerp(poseAtual, GestosFutevolei.Pose(Gesto.Saque, tempoGesto), pesoAtual < 0.01f ? 1f : k);
                pesoAtual = alvoPeso;
                gesto = Gesto.Nenhum;
                return;
            }
            if (gesto != Gesto.Nenhum)
                poseAtual = PoseGesto.Lerp(poseAtual, GestosFutevolei.Pose(gesto, tempoGesto), pesoAtual < 0.01f ? 1f : k);
            pesoAtual = Mathf.Lerp(pesoAtual, alvoPeso, k);
            if (pesoAtual < 0.004f) pesoAtual = 0f;
        }

        /// <summary>Com um toque pedido, calcula em quanto tempo e onde a bola chega na altura dele.</summary>
        bool Prever(out Gesto g, out float falta, out Vector3 ponto)
        {
            g = Gesto.Nenhum; falta = 0f; ponto = default;
            if (!atleta || !bola || bola.IsHeld || !bola.IsLive || !(atleta.PendingTouch is TouchKind tipo)) return false;
            TouchProfile perfil = TouchProfiles.Get(tipo);
            float chao = transform.position.y, altura;
            if (tipo == TouchKind.Ataque)
            {
                if (!atleta.IsGrounded) chao = Mathf.Min(chao, 0.05f);
                altura = chao + TouchAssist.AttackContactHeight(atleta.jumpSpeed, atleta.gravity);
            }
            else altura = chao + perfil.idealHeight + 0.22f; // a assistência toca quando a bola passa um pouco acima da ideal
            if (!TouchAssist.PredictIntercept(bola.State, bola.Parameters, altura, out ponto, out falta, 1f)) return false;
            if (falta > GestosFutevolei.Preparo) return false;
            Vector3 plano = ponto - transform.position; plano.y = 0f;
            if (plano.magnitude > atleta.reach + 1.2f) return false; // longe demais: ainda está correndo
            g = DoToque(tipo, altura - transform.position.y);
            return true;
        }

        /// <summary>Peito e cabeça vão até a altura da bola subindo ou descendo o quadril. Devolve quanto os pés saem do chão.</summary>
        float AlcancarComOCorpo(ref float desce, float w)
        {
            if ((gesto != Gesto.Cabeca && gesto != Gesto.Peito) || !cabeca || !peito) return 0f;
            float alvo = pontoContato.y - BallParams.Default.radius;
            float agora = gesto == Gesto.Cabeca ? cabeca.position.y + 0.17f + desce : peito.position.y + 0.10f + BallParams.Default.radius + desce;
            float falta = Mathf.Clamp(alvo - agora, -0.22f, gesto == Gesto.Cabeca ? 0.38f : 0.10f) * w * GestosFutevolei.PesoDaBola(tempoGesto * 0.45f);
            desce += falta;
            return Mathf.Max(0f, desce - 0.02f);
        }

        void SegurarBola()
        {
            if (!bola || !bola.IsHeld || !esq.mao) return;
            Vector3 b = bola.transform.position, lado = transform.right * BallParams.Default.radius;
            DoisOssos(esq.braco, esq.antebraco, esq.mao, b - lado * 1.05f - transform.forward * 0.05f - Vector3.up * 0.02f, -transform.right - Vector3.up, 1f);
            if (pesoAtual < 0.3f) DoisOssos(dir.braco, dir.antebraco, dir.mao, b + lado * 1.05f - transform.forward * 0.05f - Vector3.up * 0.02f, transform.right - Vector3.up, 1f - pesoAtual / 0.3f);
        }

        // ---------------------------------------------------------------- pernas

        void Pernas(PoseGesto g, float w, float s, float subida, Vector3 peE, Vector3 peD, Quaternion giroPeE, Quaternion giroPeD)
        {
            Lado bate = ladoDireito ? dir : esq, apoio = ladoDireito ? esq : dir;
            Vector3 joelho = Frente(giroBola) * Vector3.forward;
            bool noChao = noAr < 0.5f;
            bool usaPerna = w > 0f && GestosFutevolei.UsaPerna(gesto != Gesto.Nenhum || !(atleta && atleta.IsServing) ? gesto : Gesto.Saque);

            if (noChao)
            {
                // Pés voltam para onde o clipe os pôs, um pouco mais abertos na posição de espera.
                Vector3 abre = Frente(giroBola) * Vector3.right * (0.075f * espera * (1f - w));
                Vector3 sobe = Vector3.up * subida;
                if (!(usaPerna && bate == esq)) Plantar(esq, peE - abre + sobe, giroPeE, joelho - Frente(giroBola) * Vector3.right * 0.25f, subida);
                if (!(usaPerna && bate == dir)) Plantar(dir, peD + abre + sobe, giroPeD, joelho + Frente(giroBola) * Vector3.right * 0.25f, subida);
            }
            else if (w > 0f && gesto == Gesto.Ataque)
            {
                Apontar(apoio.coxa, apoio.canela, Local(g.coxaApoio, s), w);
                Apontar(apoio.canela, apoio.pe, Local(g.canelaApoio, s), w);
            }

            if (!usaPerna) return;
            Apontar(bate.coxa, bate.canela, Local(g.coxa, s), w);
            Apontar(bate.canela, bate.pe, Local(g.canela, s), w);

            // Perto do contato, a perna procura a bola de verdade.
            float busca = w * GestosFutevolei.PesoDaBola(tempoGesto);
            if (busca > 0.01f && gesto != Gesto.Nenhum && bate.coxa && bate.pe)
            {
                Vector3 q = bate.coxa.position, d = pontoContato - q;
                float frente = Vector3.Dot(d, joelho);
                if (frente > 0.05f)
                {
                    if (gesto == Gesto.Coxa)
                        Apontar(bate.coxa, bate.canela, (d - Vector3.up * (BallParams.Default.radius + 0.07f)).normalized, busca * 0.8f);
                    else
                        // O tornozelo para antes da bola: entre os dois cabem o raio dela e o peito do pé.
                        DoisOssos(bate.coxa, bate.canela, bate.pe, pontoContato - d.normalized * (BallParams.Default.radius + 0.09f), joelho + Vector3.up * 0.4f, busca);
                }
            }
            if (bate.pe && bate.dedos)
            {
                // Ponta do pé esticada (+) ou puxada para cima (-).
                Vector3 eixo = Frente(giroBola) * Vector3.right;
                bate.pe.rotation = Quaternion.AngleAxis(g.ponta * w, eixo) * bate.pe.rotation;
            }
        }

        static void Plantar(Lado l, Vector3 alvo, Quaternion giro, Vector3 joelho, float subida)
        {
            if (!l.coxa || !l.pe) return;
            DoisOssos(l.coxa, l.canela, l.pe, alvo, joelho, 1f);
            l.pe.rotation = subida > 0.01f && l.dedos
                ? Quaternion.AngleAxis(Mathf.Min(35f, subida * 160f), Vector3.Cross(Vector3.up, joelho).normalized) * giro // pés soltos apontam para baixo
                : giro;
        }

        void MarcarPontoDeContato()
        {
            Lado bate = ladoDireito ? dir : esq;
            Transform t = gesto == Gesto.Cabeca ? cabeca : gesto == Gesto.Peito ? peito : gesto == Gesto.Coxa ? bate.canela : bate.dedos ? bate.dedos : bate.pe;
            if (t) PontoDeContato = t.position;
        }

        // ---------------------------------------------------------------- cabeça

        void OlharParaABola(float dt, float extra)
        {
            bool olhar = bola && comemorando <= 0f;
            pesoOlhar = Mathf.MoveTowards(pesoOlhar, olhar ? 1f : 0f, dt * 3f);
            if (cabeca && pesoOlhar > 0f && bola)
            {
                Vector3 d = Quaternion.Inverse(Frente(giroBola)) * (bola.transform.position - cabeca.position);
                if (d.sqrMagnitude > 0.04f)
                {
                    float y = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -65f, 65f);
                    float x = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -42f, 35f);
                    Quaternion r = Quaternion.AngleAxis(y * 0.5f * pesoOlhar, Vector3.up) * Quaternion.AngleAxis(x * 0.45f * pesoOlhar, Frente(giroBola) * Vector3.right);
                    float livre = 1f - Mathf.Clamp01(Mathf.Abs(extra) / 20f) * 0.6f; // no golpe, o pescoço obedece ao golpe
                    r = Quaternion.Slerp(Quaternion.identity, r, livre);
                    if (pescoco) pescoco.rotation = r * pescoco.rotation;
                    cabeca.rotation = r * cabeca.rotation;
                }
            }
            Girar(pescoco, Frente(giroBola) * Vector3.right, extra * 0.6f);
            Girar(cabeca, Frente(giroBola) * Vector3.right, extra * 0.4f);
        }

        // ---------------------------------------------------------------- ossos

        static void Girar(Transform osso, Vector3 eixo, float graus)
        {
            if (!osso || Mathf.Abs(graus) < 0.01f) return;
            osso.rotation = Quaternion.AngleAxis(graus, eixo) * osso.rotation;
        }

        /// <summary>Vira o osso para o filho apontar na direção do mundo, misturando com a pose do clipe.</summary>
        static void Apontar(Transform osso, Transform filho, Vector3 direcao, float peso)
        {
            if (!osso || !filho || direcao.sqrMagnitude < 1e-6f) return;
            Vector3 atual = filho.position - osso.position;
            Quaternion giro = Quaternion.FromToRotation(atual, direcao);
            osso.rotation = Quaternion.Slerp(Quaternion.identity, giro, Mathf.Clamp01(peso)) * osso.rotation;
        }

        /// <summary>IK de dois ossos: leva c até o alvo dobrando em b, com a dobra virada para "dobra".</summary>
        static void DoisOssos(Transform a, Transform b, Transform c, Vector3 alvo, Vector3 dobra, float peso)
        {
            if (!a || !b || !c || peso <= 0f) return;
            Vector3 pa = a.position;
            alvo = Vector3.Lerp(c.position, alvo, Mathf.Clamp01(peso));
            float ab = Vector3.Distance(pa, b.position), bc = Vector3.Distance(b.position, c.position);
            Vector3 d = alvo - pa;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(ab - bc) + 0.01f, (ab + bc) * 0.998f);
            if (dist < 1e-4f) return;
            d.Normalize();
            Vector3 n = Vector3.ProjectOnPlane(dobra, d);
            if (n.sqrMagnitude < 1e-6f) return;
            n.Normalize();
            float cos = Mathf.Clamp((ab * ab + dist * dist - bc * bc) / (2f * ab * dist), -1f, 1f);
            Vector3 meio = pa + d * (ab * cos) + n * (ab * Mathf.Sqrt(1f - cos * cos));
            a.rotation = Quaternion.FromToRotation(b.position - pa, meio - pa) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, pa + d * dist - b.position) * b.rotation;
        }
    }
}
