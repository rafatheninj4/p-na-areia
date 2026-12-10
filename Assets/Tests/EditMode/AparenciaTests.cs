using System.Collections.Generic;
using NUnit.Framework;
using PeNaAreia.Core;

namespace PeNaAreia.Tests
{
    public class AparenciaTests
    {
        [Test]
        public void IdaEVoltaEmBytes()
        {
            var a = new AparenciaAtleta(CorpoBase.Feminino, 1203, 5, 0x3A2B1C);
            byte[] b = a.ParaBytes();
            Assert.AreEqual(AparenciaAtleta.TamanhoEmBytes, b.Length);
            Assert.IsTrue(AparenciaAtleta.TentarLer(b, out var lida));
            Assert.AreEqual(a, lida);
        }

        [Test]
        public void RejeitaPacoteInvalido()
        {
            var b = new AparenciaAtleta(CorpoBase.Masculino, 1, 0).ParaBytes();
            Assert.IsFalse(AparenciaAtleta.TentarLer(null, out _));
            Assert.IsFalse(AparenciaAtleta.TentarLer(new byte[3], out _));

            var versaoErrada = (byte[])b.Clone(); versaoErrada[0] = 99;
            Assert.IsFalse(AparenciaAtleta.TentarLer(versaoErrada, out _));

            var corpoErrado = (byte[])b.Clone(); corpoErrado[1] = 7;
            Assert.IsFalse(AparenciaAtleta.TentarLer(corpoErrado, out _));

            var peleErrada = (byte[])b.Clone(); peleErrada[4] = (byte)TonsDePele.Quantidade;
            Assert.IsFalse(AparenciaAtleta.TentarLer(peleErrada, out _));
        }

        [Test]
        public void CorDoCabeloIgnoraBitsAcimaDeRgb()
        {
            var a = new AparenciaAtleta(CorpoBase.Masculino, 1, 0, 0xFF123456);
            Assert.AreEqual(0x123456u, a.corCabelo);
        }
    }

    public class DesbloqueioTests
    {
        [Test]
        public void CurvaDeNivel()
        {
            Assert.AreEqual(0, Desbloqueios.XpParaNivel(1));
            Assert.AreEqual(100, Desbloqueios.XpParaNivel(2));
            Assert.AreEqual(250, Desbloqueios.XpParaNivel(3));
            Assert.AreEqual(450, Desbloqueios.XpParaNivel(4));
            Assert.AreEqual(1, Desbloqueios.NivelPorXp(99));
            Assert.AreEqual(2, Desbloqueios.NivelPorXp(100));
            Assert.AreEqual(3, Desbloqueios.NivelPorXp(449));
        }

        [Test]
        public void XpDaPartida()
        {
            Assert.AreEqual(30 + 2 * 10, Desbloqueios.XpDaPartida(false, 10, false));
            Assert.AreEqual(30 + 2 * 18 + 40, Desbloqueios.XpDaPartida(true, 18, false));
            Assert.AreEqual((30 + 2 * 18 + 40) * 3 / 2, Desbloqueios.XpDaPartida(true, 18, true));
            Assert.AreEqual(30, Desbloqueios.XpDaPartida(false, -5, false));
        }

        [Test]
        public void RegrasDeDesbloqueio()
        {
            var inicial = new RegraCosmetico { id = 1, desbloqueio = TipoDesbloqueio.Inicial };
            var nivel3 = new RegraCosmetico { id = 2, desbloqueio = TipoDesbloqueio.Nivel, nivel = 3 };
            var shark = new RegraCosmetico { id = 3, desbloqueio = TipoDesbloqueio.Conquista, conquista = "50_sharks" };

            var novato = new ProgressoJogador();
            Assert.IsTrue(Desbloqueios.EstaLiberado(inicial, novato));
            Assert.IsFalse(Desbloqueios.EstaLiberado(nivel3, novato));
            Assert.IsFalse(Desbloqueios.EstaLiberado(shark, novato));

            var veterano = new ProgressoJogador { xp = 250, conquistas = new List<string> { "50_sharks" } };
            Assert.IsTrue(Desbloqueios.EstaLiberado(nivel3, veterano));
            Assert.IsTrue(Desbloqueios.EstaLiberado(shark, veterano));
        }

        [Test]
        public void NovosItensAoSubirDeNivel()
        {
            var catalogo = new[]
            {
                new RegraCosmetico { id = 1, desbloqueio = TipoDesbloqueio.Nivel, nivel = 2 },
                new RegraCosmetico { id = 2, desbloqueio = TipoDesbloqueio.Nivel, nivel = 4 },
                new RegraCosmetico { id = 3, desbloqueio = TipoDesbloqueio.Inicial },
            };
            var novos = Desbloqueios.NovosPorNivel(catalogo, 90, 260);
            Assert.AreEqual(1, novos.Count);
            Assert.AreEqual(1, novos[0].id);
        }
    }
}
