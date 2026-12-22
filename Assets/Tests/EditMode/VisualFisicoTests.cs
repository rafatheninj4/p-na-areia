using NUnit.Framework;
using PeNaAreia.Visual;
using UnityEngine;

namespace PeNaAreia.Tests
{
    /// <summary>Golpes e rede: contas que não precisam de Play.</summary>
    public class VisualFisicoTests
    {
        [Test]
        public void GolpeSoMandaNoCorpoPertoDoContato()
        {
            Assert.AreEqual(0f, GestosFutevolei.Peso(-1f));
            Assert.AreEqual(1f, GestosFutevolei.Peso(0f), 1e-3f);
            Assert.AreEqual(0f, GestosFutevolei.Peso(1f));
            Assert.AreEqual(1f, GestosFutevolei.PesoDaBola(0f), 1e-3f);
            Assert.Less(GestosFutevolei.PesoDaBola(0.2f), 0.05f);
        }

        [Test]
        public void GolpesNaoTemSaltosEntreQuadros()
        {
            foreach (Gesto g in System.Enum.GetValues(typeof(Gesto)))
            {
                PoseGesto antes = GestosFutevolei.Pose(g, -0.5f);
                for (float t = -0.5f; t < 0.7f; t += 0.005f)
                {
                    PoseGesto p = GestosFutevolei.Pose(g, t);
                    Assert.Less(Vector3.Angle(antes.coxa, p.coxa), 14f, g + " coxa em " + t);
                    Assert.Less(Mathf.Abs(antes.inclina - p.inclina), 6f, g + " tronco em " + t);
                    antes = p;
                }
            }
        }

        [Test]
        public void NoAtaqueAPernaPassaAcimaDoQuadril()
        {
            Assert.Greater(GestosFutevolei.Pose(Gesto.Ataque, 0f).coxa.y, 0.3f);
            Assert.Less(GestosFutevolei.Pose(Gesto.Ataque, -0.36f).coxa.z, 0f, "antes ela arma atrás");
        }

        [Test]
        public void RedeEstufaComABolaEVolta()
        {
            var go = new GameObject("Rede");
            go.SetActive(false);
            var rede = go.AddComponent<RedeFisica>();
            rede.vento = 0f;
            rede.Construir();
            Assert.AreEqual(0f, rede.Deslocamento, 1e-4f, "começa reta");

            rede.Bater(new Vector3(0f, 1.7f, 0.5f), 14f);
            float maior = 0f;
            for (int i = 0; i < 40; i++) { rede.Simular(); maior = Mathf.Max(maior, rede.Deslocamento); }
            Assert.Greater(maior, 0.08f, "a rede deveria estufar");
            Assert.Less(maior, 0.8f, "sem explodir");

            for (int i = 0; i < 400; i++) rede.Simular();
            Assert.Less(rede.Deslocamento, 0.03f, "depois ela volta para o lugar");
            Object.DestroyImmediate(go);
        }
    }
}
