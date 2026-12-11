using System.Collections;
using NUnit.Framework;
using PeNaAreia.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PeNaAreia.Tests
{
    /// <summary>Abre a partida de verdade e confere se os atletas estão animados pelos clipes (e não parados na pose do modelo).</summary>
    public class AnimacaoAtletaTests
    {
        [UnityTest]
        public IEnumerator AtletasUsamClipesEBracosFicamParaBaixo()
        {
            SceneManager.LoadScene("Partida2x2");
            yield return new WaitForSeconds(1.5f);

            AtletaVisual[] visuais = Object.FindObjectsByType<AtletaVisual>();
            Assert.AreEqual(4, visuais.Length, "a partida tem 4 atletas");
            foreach (AtletaVisual v in visuais)
            {
                Assert.IsNotNull(v.Animator, v.name + " sem Animator");
                Assert.IsNotNull(v.Animator.runtimeAnimatorController, v.name + " sem controlador de animação");
            }

            // Quem está sacando segura a bola com o braço para a frente (gesto procedural): testa outro atleta.
            AtletaVisual parado = System.Array.Find(visuais, v => !v.GetComponent<PeNaAreia.Gameplay.AthleteController>().IsServing);
            Assert.IsNotNull(parado, "algum atleta não está sacando");
            Animator anim = parado.Animator;
            Transform braco = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Transform cotovelo = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Vector3 dir = (cotovelo.position - braco.position).normalized; // antes do saque, todos parados
            Quaternion antes = braco.localRotation;
            yield return new WaitForSeconds(0.4f);

            Assert.Greater(Quaternion.Angle(antes, braco.localRotation), 0.05f, "o braço deveria se mexer (respiração do clipe parado)");
            Assert.Less(dir.y, -0.8f, $"no clipe parado o braço fica para baixo (pose do modelo tem os braços abertos). dir={dir}");
        }
    }
}
