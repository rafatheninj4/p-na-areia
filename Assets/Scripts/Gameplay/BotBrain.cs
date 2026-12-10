using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Bot simples para a partida 2x2. Usa a mesma assistência de toque do jogador:
    /// ele só decide QUAL toque pedir e para onde mirar; o AthleteController vai até a bola.
    ///   1º toque do time: domínio para o parceiro
    ///   2º toque: levantamento na frente da rede
    ///   3º toque: ataque (ou cabeçada se a bola estiver baixa)
    /// Quem não está na bola se posiciona: perto da rede para atacar ou atrás para defender.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(AthleteController))]
    public class BotBrain : MonoBehaviour
    {
        public MatchMode match;
        [Tooltip("Tempo que o bot espera antes de sacar (s)")] public Vector2 serveDelay = new Vector2(1.0f, 1.8f);
        [Tooltip("Força do saque (0 a 1). Acima de 0,75 o saque erra mais.")] public Vector2 servePower = new Vector2(0.45f, 0.72f);

        AthleteController me;
        System.Random rng;
        float serveTimer = -1f;
        Vector2 aim;
        int lastTouchCount = -1;

        void Awake()
        {
            me = GetComponent<AthleteController>();
            rng = new System.Random(4321 + me.playerId * 17);
        }

        void Update()
        {
            if (!match || me.humanControlled)
            {
                serveTimer = -1f;
                return;
            }

            if (me.IsServing)
            {
                me.SetBotCommand(Vector2.zero, Vector2.zero, false);
                if (serveTimer < 0f) serveTimer = Range(serveDelay.x, serveDelay.y);
                serveTimer -= Time.deltaTime;
                if (serveTimer <= 0f)
                {
                    serveTimer = -1f;
                    me.ServeNow(Range(servePower.x, servePower.y), RandomAim());
                }
                return;
            }

            serveTimer = -1f;
            if (!match.RallyActive)
            {
                me.SetBotCommand(Vector2.zero, Vector2.zero, false);
                return;
            }

            int count = match.TouchCount(me.team);
            if (count != lastTouchCount)
            {
                lastTouchCount = count;
                aim = RandomAim(); // mira nova a cada toque, para variar o ataque
            }

            if (match.Designated(me.team) == me && match.BotMayPlay(me))
            {
                GoForBall(count);
                return;
            }

            Vector3 spot = SupportSpot(count);
            me.SetBotCommand(MoveTowards(spot), aim, false);
        }

        void GoForBall(int count)
        {
            BallBody ball = match.ball;
            Vector3 chase = ball.HasPrediction ? ball.PredictedLanding : ball.State.position;
            me.SetBotCommand(MoveTowards(TouchAssist.ClampToOwnSide(chase, me.Side)), aim, true);

            switch (count)
            {
                case 0:
                    me.RequestTouch(BallIsHigh(TouchProfiles.Get(TouchKind.Dominio).idealHeight) ? TouchKind.Dominio : TouchKind.Levantamento);
                    break;
                case 1:
                    me.RequestTouch(TouchKind.Levantamento);
                    break;
                default:
                    float attackY = TouchAssist.AttackContactHeight(me.jumpSpeed, me.gravity);
                    me.RequestTouch(BallIsHigh(attackY) ? TouchKind.Ataque : TouchKind.Cabecada);
                    break;
            }
        }

        bool BallIsHigh(float heightAboveFeet)
        {
            BallBody ball = match.ball;
            return TouchAssist.PredictIntercept(ball.State, ball.Parameters, me.transform.position.y + heightAboveFeet, out _, out _);
        }

        /// <summary>Onde ficar quando a bola não é sua.</summary>
        Vector3 SupportSpot(int count)
        {
            int side = me.Side;
            AthleteController mate = me.partner;
            float laneZ = me.playerId % 2 == 0 ? -2.2f : 2.2f;

            if (match.TeamHasBall(me.team) && mate)
            {
                float mateZ = mate.transform.position.z;
                switch (count)
                {
                    case 0: // parceiro vai dominar: fico no meio para levantar
                        return new Vector3(side * 3.2f, 0f, Mathf.Clamp(mateZ + (mateZ > 0f ? -2.2f : 2.2f), -3.5f, 3.5f));
                    case 1: // parceiro vai levantar: vou para a rede atacar
                        return new Vector3(side * 2.0f, 0f, Mathf.Clamp(me.transform.position.z, -3.2f, 3.2f));
                    default: // parceiro ataca: cubro atrás
                        return new Vector3(side * 4.5f, 0f, Mathf.Clamp(mateZ + (mateZ > 0f ? -2f : 2f), -3.5f, 3.5f));
                }
            }

            // Defesa: cada um cobre metade da quadra, no fundo.
            return new Vector3(side * 5.5f, 0f, laneZ);
        }

        Vector2 MoveTowards(Vector3 spot)
        {
            Vector3 delta = spot - me.transform.position;
            delta.y = 0f;
            float d = delta.magnitude;
            if (d < 0.25f) return Vector2.zero;
            Vector3 dir = delta / d * Mathf.Clamp01(d / 1.2f);
            return new Vector2(dir.x, dir.z);
        }

        /// <summary>Mira: x empurra para o fundo do adversário, y escolhe o lado.</summary>
        Vector2 RandomAim()
        {
            float toNet = -me.Side;
            return new Vector2(toNet * Range(-0.6f, 1f), Range(-1f, 1f));
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
