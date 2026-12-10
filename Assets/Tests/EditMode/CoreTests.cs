using NUnit.Framework;
using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.Tests
{
    public class BallSimTests
    {
        static readonly BallParams P = BallParams.Default;

        [Test]
        public void BolaParadaNoAr_CaiEToca_NaAreia()
        {
            var s = new BallState(new Vector3(-3f, 3f, 0f), Vector3.zero, Vector3.zero);
            Assert.IsTrue(BallSim.PredictLanding(s, P, out Vector3 landing));
            Assert.AreEqual(-3f, landing.x, 0.01f);
            Assert.AreEqual(P.radius, landing.y, 0.001f);
        }

        [Test]
        public void Quique_NaAreia_PerdeAltura()
        {
            var s = new BallState(new Vector3(-3f, 0.2f, 0f), new Vector3(0f, -8f, 0f), Vector3.zero);
            BallEvent ev = BallEvent.None;
            for (int i = 0; i < 10 && (ev & BallEvent.HitGround) == 0; i++)
                ev = BallSim.Step(ref s, BallSim.FixedStep, P);
            Assert.IsTrue((ev & BallEvent.HitGround) != 0);
            Assert.Less(s.velocity.y, 8f * 0.5f);
        }

        [Test]
        public void BolaBaixa_BateNaRede()
        {
            var s = new BallState(new Vector3(-1f, 1.5f, 0f), new Vector3(10f, 0f, 0f), Vector3.zero);
            BallEvent all = BallEvent.None;
            for (int i = 0; i < 30; i++) all |= BallSim.Step(ref s, BallSim.FixedStep, P);
            Assert.IsTrue((all & BallEvent.HitNet) != 0);
            Assert.Less(s.position.x, 0f);
        }

        [Test]
        public void BolaAlta_PassaPorCimaDaRede()
        {
            var s = new BallState(new Vector3(-1f, 3.5f, 0f), new Vector3(10f, 0f, 0f), Vector3.zero);
            BallEvent all = BallEvent.None;
            for (int i = 0; i < 30; i++) all |= BallSim.Step(ref s, BallSim.FixedStep, P);
            Assert.IsTrue((all & BallEvent.CrossedNet) != 0);
            Assert.Greater(s.position.x, 0f);
        }

        [Test]
        public void Topspin_FazBolaCairAntes()
        {
            var from = new Vector3(-8f, 1f, 0f);
            var v = new Vector3(12f, 6f, 0f);
            var noSpin = new BallState(from, v, Vector3.zero);
            var topspin = new BallState(from, v, Vector3.Cross(Vector3.up, Vector3.right) * 25f);
            BallSim.PredictLanding(noSpin, P, out Vector3 a);
            BallSim.PredictLanding(topspin, P, out Vector3 b);
            Assert.Less(b.x, a.x);
        }
    }

    public class TouchSolverTests
    {
        static readonly BallParams P = BallParams.Default;

        [TestCase(-4f, 1.1f, 0f, -1.2f, 1.0f, 1f, 3.8f)]   // levantamento
        [TestCase(-2f, 1.9f, 0f, 4.5f, 0.11f, -2f, 3.0f)]  // cabeçada
        [TestCase(-9.4f, 0.45f, 0f, 7.5f, 0.11f, 0f, 3.6f)] // saque forte
        [TestCase(6f, 1.6f, 0f, -4f, 1.0f, 2f, 5.5f)]      // lançador do treino
        public void Solve_ChegaPertoDoAlvo(float fx, float fy, float fz, float tx, float ty, float tz, float apex)
        {
            var from = new Vector3(fx, fy, fz);
            var to = new Vector3(tx, ty, tz);
            Vector3 v = TouchSolver.Solve(from, to, apex, Vector3.zero, P);
            Assert.IsTrue(TouchSolver.SimulateArrival(from, v, Vector3.zero, to.y, P, out Vector3 arrival));
            Assert.Less(Vector2.Distance(new Vector2(arrival.x, arrival.z), new Vector2(to.x, to.z)), 0.15f);
        }

        [TestCase(-0.8f, 2.7f, 6f, 1f)]
        [TestCase(-1f, 2.3f, 6f, 1f)]
        [TestCase(-3f, 2.6f, 2.5f, 2f)]
        public void Ataque_PassaDaRede_ECaiNoAlvo(float fx, float fy, float tx, float tz)
        {
            var from = new Vector3(fx, fy, 0f);
            var to = new Vector3(tx, P.radius, tz);
            Vector3 spin = TouchPlanner.Spin(TouchType.Ataque, from, to);
            Vector3 v = TouchSolver.SolveAttack(from, to, 18f, spin, P);

            var s = new BallState(from, v, spin);
            Assert.IsTrue(BallSim.PredictLanding(s, P, out Vector3 landing));
            Assert.Greater(landing.x, 0f, "a bola deveria passar para o outro lado");
            Assert.Less(Vector2.Distance(new Vector2(landing.x, landing.z), new Vector2(to.x, to.z)), 0.3f);
        }

        [Test]
        public void AtaqueDeContatoAlto_EMaisRapido()
        {
            var to = new Vector3(6f, P.radius, 1f);
            Vector3 alto = TouchSolver.SolveAttack(new Vector3(-0.8f, 2.7f, 0f), to, 18f, Vector3.zero, P);
            Vector3 baixo = TouchSolver.SolveAttack(new Vector3(-1f, 2.3f, 0f), to, 18f, Vector3.zero, P);
            Assert.Greater(alto.magnitude, baixo.magnitude);
        }
    }

    public class RallyRulesTests
    {
        [Test]
        public void TresToques_Pode_QuartoNao()
        {
            var rules = new RallyRules();
            Assert.AreEqual(RallyFault.None, rules.RegisterTouch(-1, 0));
            Assert.AreEqual(RallyFault.None, rules.RegisterTouch(-1, 1));
            Assert.AreEqual(RallyFault.None, rules.RegisterTouch(-1, 0));
            Assert.AreEqual(RallyFault.MaisDeTresToques, rules.RegisterTouch(-1, 1));
        }

        [Test]
        public void MesmoAtleta_DuasVezesSeguidas_EFalta()
        {
            var rules = new RallyRules();
            rules.RegisterTouch(-1, 0);
            Assert.AreEqual(RallyFault.DoisToquesSeguidos, rules.RegisterTouch(-1, 0));
        }

        [Test]
        public void NoTreino_MesmoAtletaPodeRepetir()
        {
            var rules = new RallyRules(allowConsecutiveTouches: true);
            rules.RegisterTouch(-1, 0);
            Assert.AreEqual(RallyFault.None, rules.RegisterTouch(-1, 0));
        }

        [Test]
        public void BolaPassouARede_ContagemRecomeca()
        {
            var rules = new RallyRules();
            rules.RegisterTouch(-1, 0);
            rules.RegisterTouch(-1, 1);
            rules.BallCrossedNet();
            Assert.AreEqual(RallyFault.None, rules.RegisterTouch(1, 2));
            Assert.AreEqual(1, rules.Count);
        }

        [Test]
        public void DepoisDoSaque_LadoDoSacadorNaoPodeTocar()
        {
            var rules = new RallyRules();
            rules.Serve(-1, 0);
            Assert.AreEqual(RallyFault.MaisDeTresToques, rules.RegisterTouch(-1, 1));
        }
    }
}
