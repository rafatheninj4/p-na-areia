using NUnit.Framework;
using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.Tests
{
    public class MatchScoreTests
    {
        static MatchScore NewScore(int setsToWin = 1, int switchEvery = 0, int maxPoints = 0) =>
            new MatchScore(new MatchConfig
            {
                pointsPerSet = 18,
                winBy = 2,
                maxPoints = maxPoints,
                setsToWin = setsToWin,
                decidingSetPoints = 15,
                switchSidesEvery = switchEvery,
            });

        static ScoreEvent Give(MatchScore s, int team, int times)
        {
            ScoreEvent last = ScoreEvent.None;
            for (int i = 0; i < times; i++) last = s.AwardPoint(team);
            return last;
        }

        [Test]
        public void Padrao_E1SetDe18Pontos()
        {
            MatchConfig c = MatchConfig.Default;
            Assert.AreEqual(18, c.pointsPerSet);
            Assert.AreEqual(1, c.setsToWin);
        }

        [Test]
        public void Chegou18ComFolga_GanhaAPartida()
        {
            var s = NewScore();
            Give(s, 1, 10);
            Give(s, 0, 17);
            Assert.IsFalse(s.IsOver);
            Assert.IsTrue(s.IsMatchPoint(0));
            ScoreEvent ev = s.AwardPoint(0);
            Assert.IsTrue((ev & ScoreEvent.MatchWon) != 0);
            Assert.AreEqual(0, s.Winner);
        }

        [Test]
        public void Empate17_PrecisaAbrir2()
        {
            var s = NewScore();
            for (int i = 0; i < 17; i++) { s.AwardPoint(0); s.AwardPoint(1); }
            s.AwardPoint(0); // 18 x 17
            Assert.IsFalse(s.IsOver);
            s.AwardPoint(1); // 18 x 18
            s.AwardPoint(1); // 18 x 19
            Assert.IsFalse(s.IsOver);
            s.AwardPoint(1); // 18 x 20
            Assert.AreEqual(1, s.Winner);
        }

        [Test]
        public void Teto_FechaOSetSemDiferenca()
        {
            var s = NewScore(maxPoints: 21);
            for (int i = 0; i < 20; i++) { s.AwardPoint(0); s.AwardPoint(1); }
            s.AwardPoint(0); // 21 x 20
            Assert.AreEqual(0, s.Winner);
        }

        [Test]
        public void QuemPontua_Saca_EADuplaRevezaOSacador()
        {
            var s = NewScore();
            Assert.AreEqual(0, s.Server);
            s.AwardPoint(0);
            Assert.AreEqual(0, s.Server, "fez o ponto, continua sacando");
            Assert.IsTrue((s.AwardPoint(1) & ScoreEvent.SideOut) != 0);
            Assert.AreEqual(2, s.Server, "primeiro saque do time vermelho");
            s.AwardPoint(0);
            Assert.AreEqual(1, s.Server, "time azul recuperou o saque: saca o outro atleta");
            s.AwardPoint(1);
            Assert.AreEqual(3, s.Server);
            s.AwardPoint(0);
            Assert.AreEqual(0, s.Server);
        }

        [Test]
        public void TrocaDeLado_ACada6Pontos()
        {
            var s = NewScore(switchEvery: 6);
            Assert.AreEqual(-1, s.SideOf(0));
            Give(s, 0, 5);
            Assert.AreEqual(-1, s.SideOf(0));
            Assert.IsTrue((s.AwardPoint(1) & ScoreEvent.SwitchSides) != 0);
            Assert.AreEqual(1, s.SideOf(0));
            Assert.AreEqual(-1, s.SideOf(1));
            Assert.AreEqual(0, s.TeamOnSide(1));
        }

        [Test]
        public void MelhorDe3_DesempateVaiA15()
        {
            var s = NewScore(setsToWin: 2);
            Give(s, 0, 18);
            Assert.AreEqual(1, s.Sets(0));
            Assert.AreEqual(0, s.Points(0));
            Assert.IsFalse(s.IsOver);
            Give(s, 1, 18);
            Assert.IsTrue(s.IsDecidingSet);
            Assert.AreEqual(15, s.TargetPoints);
            Give(s, 1, 15);
            Assert.AreEqual(1, s.Winner);
        }
    }

    public class RallyRefereeTests
    {
        static readonly float R = BallParams.Default.radius;

        static RallyReferee Start()
        {
            var r = new RallyReferee();
            r.StartRally(-1); // time 0 no lado x negativo
            return r;
        }

        [Test]
        public void Ace_PontoDeQuemSacou()
        {
            var r = Start();
            r.Touch(0, 0, TouchKind.Saque);
            r.BallCrossedNet();
            RallyOutcome o = r.BallLanded(new Vector3(5f, R, 1f), R);
            Assert.IsTrue(o.Ended);
            Assert.AreEqual(0, o.WinnerTeam);
            Assert.AreEqual("Ace!", o.Reason);
        }

        [Test]
        public void SaqueFora_PontoDoOutroTime()
        {
            var r = Start();
            r.Touch(0, 0, TouchKind.Saque);
            r.BallCrossedNet();
            RallyOutcome o = r.BallLanded(new Vector3(10f, R, 0f), R);
            Assert.AreEqual(1, o.WinnerTeam);
        }

        [Test]
        public void DefesaQueSaiDaQuadra_PerdeQuemTocou()
        {
            var r = Start();
            r.Touch(0, 0, TouchKind.Saque);
            r.BallCrossedNet();
            r.Touch(1, 2, TouchKind.Dominio);
            RallyOutcome o = r.BallLanded(new Vector3(3f, R, 6f), R);
            Assert.AreEqual(0, o.WinnerTeam);
        }

        [Test]
        public void JogadaCompleta_DominioLevantamentoAtaque()
        {
            var r = Start();
            r.Touch(1, 2, TouchKind.Saque);
            r.BallCrossedNet();
            Assert.IsFalse(r.Touch(0, 0, TouchKind.Dominio).Ended);
            Assert.AreEqual(1, r.TouchCount(0));
            Assert.IsFalse(r.Touch(0, 1, TouchKind.Levantamento).Ended);
            Assert.IsFalse(r.Touch(0, 0, TouchKind.Ataque).Ended);
            Assert.AreEqual(3, r.TouchCount(0));
            r.BallCrossedNet();
            Assert.AreEqual(0, r.TouchCount(0));
            RallyOutcome o = r.BallLanded(new Vector3(6f, R, 0f), R);
            Assert.AreEqual(0, o.WinnerTeam);
            Assert.AreEqual("Ponto!", o.Reason);
        }

        [Test]
        public void QuartoToque_EFalta()
        {
            var r = Start();
            r.Touch(1, 2, TouchKind.Saque);
            r.BallCrossedNet();
            r.Touch(0, 0, TouchKind.Dominio);
            r.Touch(0, 1, TouchKind.Levantamento);
            r.Touch(0, 0, TouchKind.Cabecada);
            RallyOutcome o = r.Touch(0, 1, TouchKind.Dominio);
            Assert.IsTrue(o.Ended);
            Assert.AreEqual(1, o.WinnerTeam);
        }

        [Test]
        public void MesmoAtletaDuasVezes_EFalta()
        {
            var r = Start();
            r.Touch(1, 2, TouchKind.Saque);
            r.BallCrossedNet();
            r.Touch(0, 0, TouchKind.Dominio);
            RallyOutcome o = r.Touch(0, 0, TouchKind.Levantamento);
            Assert.IsTrue(o.Ended);
            Assert.AreEqual(1, o.WinnerTeam);
            Assert.AreEqual("Dois toques seguidos!", o.Reason);
        }

        [Test]
        public void BolaNaRedeQueVolta_PontoDoAdversario()
        {
            var r = Start();
            r.Touch(1, 2, TouchKind.Saque);
            r.BallCrossedNet();
            r.Touch(0, 0, TouchKind.Dominio);
            r.Touch(0, 1, TouchKind.Levantamento);
            r.Touch(0, 0, TouchKind.Ataque);
            r.BallHitNet();
            RallyOutcome o = r.BallLanded(new Vector3(-0.5f, R, 0f), R);
            Assert.AreEqual(1, o.WinnerTeam);
            Assert.AreEqual("Bola na rede!", o.Reason);
        }

        [Test]
        public void DepoisDoPonto_IgnoraEventos()
        {
            var r = Start();
            r.Touch(0, 0, TouchKind.Saque);
            r.BallCrossedNet();
            r.BallLanded(new Vector3(5f, R, 0f), R);
            Assert.IsFalse(r.InPlay);
            Assert.IsFalse(r.BallLanded(new Vector3(-5f, R, 0f), R).Ended);
        }
    }

    public class TouchAssistTests
    {
        static readonly BallParams P = BallParams.Default;

        [Test]
        public void PrevePontoNaAlturaDoToque()
        {
            var from = new Vector3(4f, 1.5f, 0f);
            var to = new Vector3(-4f, 1.0f, 1f);
            Vector3 v = TouchSolver.Solve(from, to, 5f, Vector3.zero, P);
            var s = new BallState(from, v, Vector3.zero);

            Assert.IsTrue(TouchAssist.PredictIntercept(s, P, 1.0f, out Vector3 point, out float time));
            Assert.AreEqual(1.0f, point.y, 0.05f);
            Assert.Less(Vector2.Distance(new Vector2(point.x, point.z), new Vector2(to.x, to.z)), 0.2f);
            Assert.Greater(time, 0.5f);
        }

        [Test]
        public void BolaBaixa_NaoChegaNaAlturaDoAtaque()
        {
            var s = new BallState(new Vector3(-3f, 1.2f, 0f), new Vector3(0f, 1f, 0f), Vector3.zero);
            Assert.IsFalse(TouchAssist.PredictIntercept(s, P, 2.4f, out _, out _));
        }

        [Test]
        public void Levantamento_VaiParaAFrenteDoParceiro()
        {
            var setter = new Vector3(-4f, 0f, -2f);
            var mate = new Vector3(-2f, 0f, 2.5f);
            Vector3 t = TouchPlanner.Target(TouchKind.Levantamento, -1, setter, Vector2.zero, 0f, P.radius, mate);
            Assert.AreEqual(-TouchPlanner.SetDistanceFromNet, t.x, 0.01f);
            Assert.AreEqual(2.5f, t.z, 0.01f);
        }

        [Test]
        public void Dominio_VaiParaOParceiro()
        {
            var me = new Vector3(-6f, 0f, 2f);
            var mate = new Vector3(-3f, 0f, -2f);
            Vector3 t = TouchPlanner.Target(TouchKind.Dominio, -1, me, Vector2.zero, 0f, P.radius, mate);
            Assert.Less(Vector2.Distance(new Vector2(t.x, t.z), new Vector2(mate.x, mate.z)), 0.6f);
        }

        [Test]
        public void Levantamento_TemJanelaLargaEErroPequeno()
        {
            TouchProfile p = TouchProfiles.Get(TouchKind.Levantamento);
            Assert.LessOrEqual(p.minHeight, 0.1f);
            Assert.GreaterOrEqual(p.maxHeight, 1.8f);
            Assert.LessOrEqual(p.maxError, 0.6f);
        }

        [Test]
        public void LevantamentoAssistido_ChegaNaAlturaDoAtaque()
        {
            // Bola levantada perto da rede tem que passar pela altura do ataque com pulo.
            var contact = new Vector3(-4f, 0.8f, 0f);
            Vector3 target = TouchPlanner.Target(TouchKind.Levantamento, -1, new Vector3(-4f, 0f, 0f), Vector2.zero, 0f, P.radius, new Vector3(-2f, 0f, 0f));
            Vector3 v = TouchSolver.Solve(contact, target, TouchPlanner.ApexY(TouchKind.Levantamento, contact, target, 0f), Vector3.zero, P);
            float attackY = TouchAssist.AttackContactHeight(5.4f, 20f);
            Assert.IsTrue(TouchAssist.PredictIntercept(new BallState(contact, v, Vector3.zero), P, attackY, out Vector3 point, out _));
            Assert.Less(point.x, 0f, "o ataque acontece do próprio lado");
        }

        [Test]
        public void ClampToOwnSide_NaoPassaDaRede()
        {
            Vector3 p = TouchAssist.ClampToOwnSide(new Vector3(2f, 0f, 0f), -1);
            Assert.Less(p.x, 0f);
        }
    }
}
