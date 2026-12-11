using System.Collections;
using NUnit.Framework;
using PeNaAreia.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PeNaAreia.Tests
{
    /// <summary>Abre a partida de verdade e confere se os atletas têm o Animator com os clipes e se o corpo se mexe.</summary>
    public class AnimacaoAtletaTests
    {
        [UnityTest]
        public IEnumerator AtletasUsamAnimatorEOCorpoSeMexe()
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
            Quaternion antes = braco.localRotation;
            yield return new WaitForSeconds(0.4f);

            Assert.Greater(Quaternion.Angle(antes, braco.localRotation), 0.05f, "o braço deveria se mexer (respiração do clipe parado)");
        }

        [UnityTest]
        public IEnumerator ControladorTemTodosOsEstadosDeJogo()
        {
            SceneManager.LoadScene("Partida2x2");
            yield return new WaitForSeconds(0.5f);

            AtletaVisual v = Object.FindAnyObjectByType<AtletaVisual>();
            RuntimeAnimatorController c = v.Animator.runtimeAnimatorController;
            var nomes = new System.Collections.Generic.HashSet<string>();
            foreach (AnimationClip clipe in c.animationClips) nomes.Add(clipe.name);
            foreach (string esperado in new[] { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Jump_Start", "Jump_Loop", "Jump_Land",
                                                 "Dance_Loop", "Yes", "Idle_Rail_Call", "Idle_No_Loop", "Idle_FoldArms_Loop" })
                Assert.IsTrue(nomes.Contains(esperado), "o controlador deveria usar o clipe " + esperado);

            foreach (string parametro in new[] { "Velocidade", "NoAr", "Comemorar", "Lamentar", "Variante" })
            {
                bool achou = false;
                foreach (AnimatorControllerParameter ap in v.Animator.parameters) achou |= ap.name == parametro;
                Assert.IsTrue(achou, "faltou o parametro " + parametro);
            }
        }

        [UnityTest]
        public IEnumerator AtletasOlhamParaAFrente()
        {
            SceneManager.LoadScene("Partida2x2");
            yield return new WaitForSeconds(0.8f);
            foreach (AtletaVisual v in Object.FindObjectsByType<AtletaVisual>())
            {
                Animator a = v.Animator;
                Transform pe = a.GetBoneTransform(HumanBodyBones.LeftFoot), dedos = a.GetBoneTransform(HumanBodyBones.LeftToes);
                if (!pe || !dedos) continue;
                float frente = Vector3.Dot((dedos.position - pe.position), v.transform.forward);
                Debug.Log("FRENTE " + v.name + " " + frente.ToString("F3"));
                Assert.Greater(frente, 0f, v.name + ": os pes deveriam apontar para a frente do atleta");
            }
        }
    }
}
