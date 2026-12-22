using System.Collections;
using System.IO;
using NUnit.Framework;
using PeNaAreia.Gameplay;
using PeNaAreia.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PeNaAreia.Tests
{
    /// <summary>
    /// Fotos das animações rodando de verdade (Play, com o Animator do jogo). Só roda com a variável de ambiente
    /// PENAAREIA_CAPTURAS=1, para não sujar a pasta Docs nos testes normais.
    /// </summary>
    public class CapturaAnimacoesTests
    {
        static readonly string Pasta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "capturas", "visual"));

        [UnityTest]
        public IEnumerator FotosDasAnimacoes()
        {
            if (System.Environment.GetEnvironmentVariable("PENAAREIA_CAPTURAS") != "1") Assert.Ignore("defina PENAAREIA_CAPTURAS=1 para gerar as fotos");
            Directory.CreateDirectory(Pasta);
            Debug.Log("CAP inicio");
            SceneManager.LoadScene("Partida2x2");
            yield return new WaitForSeconds(1.0f);
            Debug.Log("CAP cena carregada");

            var atletas = Object.FindObjectsByType<AthleteController>();
            System.Array.Sort(atletas, (a, b) => a.playerId.CompareTo(b.playerId));
            Assert.AreEqual(4, atletas.Length);
            foreach (BroadcastCamera b in Object.FindObjectsByType<BroadcastCamera>()) b.enabled = false;
            Camera cam = Camera.main ? Camera.main : Object.FindAnyObjectByType<Camera>();
            var bola = Object.FindAnyObjectByType<BallBody>();
            if (bola) bola.transform.position = new Vector3(0f, 30f, 30f);

            // Congela a lógica do jogo nos atletas e dirige o Animator direto pelos mesmos parâmetros que o jogo usa.
            foreach (AthleteController a in atletas)
            {
                a.enabled = false;
                var cc = a.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                var an = a.GetComponent<AtletaAnimacao>();
                if (an) an.enabled = false;
                foreach (var m in a.GetComponents<MonoBehaviour>()) if (m != null && m.GetType().Name.Contains("Bot")) m.enabled = false;
            }
            for (int i = 0; i < 4; i++)
            {
                Transform t = atletas[i].transform;
                t.position = new Vector3(-7.4f + i * 2f, 0f, -1f);
                t.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, -1f)); // de frente para a câmera
                atletas[i].GetComponent<AtletaVisual>().Animator.applyRootMotion = false;
            }

            Debug.Log("CAP atletas posicionados");
            // Foto 1: locomoção e pulo. Trote, sprint, pulo (no ar) e parado.
            float[] vel = { 3.6f, 6.5f, 0f, 0f };
            for (int i = 0; i < 4; i++)
            {
                Animator an = atletas[i].GetComponent<AtletaVisual>().Animator;
                an.SetFloat("Velocidade", vel[i]);
                an.SetBool("NoAr", i == 2);
            }
            yield return new WaitForSeconds(0.9f);
            yield return Foto(cam, "play_1_trote_sprint_pulo.png");

            // Foto 2: as comemorações (2 primeiras) e os lamentos (2 últimas), cada uma uma variante diferente.
            for (int i = 0; i < 4; i++)
            {
                Animator an = atletas[i].GetComponent<AtletaVisual>().Animator;
                an.SetBool("NoAr", false);
                an.SetFloat("Velocidade", 0f);
                an.SetInteger("Variante", i < 2 ? i : i - 2);
                an.SetTrigger(i < 2 ? "Comemorar" : "Lamentar");
            }
            yield return new WaitForSeconds(0.9f);
            yield return Foto(cam, "play_2_comemoracoes_e_lamentos.png");

            // Foto 3: mais duas comemorações (Yes está na foto 2; aqui Idle_Rail_Call e Dance de novo mais adiante no tempo).
            for (int i = 0; i < 4; i++)
            {
                Animator an = atletas[i].GetComponent<AtletaVisual>().Animator;
                an.SetInteger("Variante", i % 3);
                an.SetTrigger("Comemorar");
            }
            yield return new WaitForSeconds(1.2f);
            yield return Foto(cam, "play_3_comemoracoes.png");
        }

        static IEnumerator Foto(Camera cam, string arquivo)
        {
            cam.transform.position = new Vector3(-4.4f, 1.7f, -8.5f);
            cam.transform.LookAt(new Vector3(-4.4f, 1.1f, -1f));
            cam.fieldOfView = 34f;
            Debug.Log("CAP foto " + arquivo);
            yield return null;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var anterior = cam.targetTexture;
            for (int k = 0; k < 2; k++) // 2ª vez: o pós-processamento já tem o histórico do quadro anterior
            {
                var pedido = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
                if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, pedido)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, pedido);
                else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = anterior; }
            }
            Debug.Log("CAP renderizou");
            var anteriorAtivo = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = anteriorAtivo;
            File.WriteAllBytes(Path.Combine(Pasta, arquivo), tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
        }
    }
}
