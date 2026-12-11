using System.Collections.Generic;
using System.IO;
using PeNaAreia.Gameplay;
using PeNaAreia.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Tira capturas da partida sem apertar Play (para comparar o visual antes/depois).
    /// Menu: Pé na Areia → Capturar prévias do visual. Linha de comando:
    /// Unity.exe -batchmode -force-d3d11 -projectPath . -executeMethod PeNaAreia.EditorTools.CapturaVisual.Capturar -quit
    /// As imagens vão para Docs/capturas/visual.
    /// </summary>
    public static class CapturaVisual
    {
        const string Pasta = "Docs/capturas/visual";
        const int Largura = 1920, Altura = 1080;

        /// <summary>Recria tudo (gráficos, animações, cenas) e captura. Usado pela linha de comando.</summary>
        public static void GerarECapturar()
        {
            TrainingSceneBuilder.BuildAll();
            Capturar();
        }

        [MenuItem("Pé na Areia/Capturar prévias do visual")]
        public static void Capturar()
        {
            Directory.CreateDirectory(Pasta);
            ShaderUtil.allowAsyncCompilation = false; // sem isso, a 1ª captura sai com shaders ainda compilando
            EditorSceneManager.OpenScene("Assets/Scenes/Partida2x2.unity");
            var cam = Object.FindAnyObjectByType<BroadcastCamera>().GetComponent<Camera>();
            AthleteController[] atletas = Object.FindObjectsByType<AthleteController>();
            System.Array.Sort(atletas, (a, b) => a.playerId.CompareTo(b.playerId));
            BallBody bola = Object.FindAnyObjectByType<BallBody>();

            // Poses: o azul 1 troteando para a bola, os outros esperando em posições de jogo.
            Vector3[] posicoes = { new Vector3(-4.2f, 0f, -1.2f), new Vector3(-6.5f, 0f, 2.2f), new Vector3(3.2f, 0f, -1.8f), new Vector3(6.2f, 0f, 1.6f) };
            float[] velocidades = { 3.6f, 0f, 1.4f, 0f };
            float[] tempos = { 0.35f, 0.8f, 0.5f, 1.3f };
            for (int i = 0; i < atletas.Length && i < 4; i++)
            {
                Transform t = atletas[i].transform;
                t.position = posicoes[i];
                Vector3 olhar = i == 0 ? new Vector3(1f, 0f, 0.5f) : new Vector3(-Mathf.Sign(posicoes[i].x), 0f, -posicoes[i].z * 0.08f);
                t.rotation = Quaternion.LookRotation(olhar);
                Posar(atletas[i], velocidades[i], tempos[i]);
            }
            if (bola) bola.transform.position = new Vector3(-2.6f, 2.9f, -0.6f);
            Transform marca = bola && bola.landingMarker ? bola.landingMarker : null;
            if (marca) marca.gameObject.SetActive(false);
            var seta = GameObject.Find("VoceControla");
            if (seta) seta.SetActive(false);

            // Aquecimento: carrega shaders e texturas antes da primeira foto.
            for (int i = 0; i < 3; i++) Renderizar(cam).Release();

            // 1. Câmera de TV
            cam.transform.position = new Vector3(-1.8f, 6.2f, -16f);
            cam.transform.LookAt(new Vector3(-1.8f, 1.3f, 0f));
            cam.fieldOfView = 36f;
            Salvar(cam, "01_partida_tv.png");

            // 2. Close lateral nos atletas azuis, mais baixo, como replay
            cam.transform.position = new Vector3(-1.2f, 1.6f, -5.2f);
            cam.transform.LookAt(new Vector3(-4.6f, 1.15f, 0.2f));
            cam.fieldOfView = 32f;
            Salvar(cam, "02_close_atletas.png");

            // 3. Do fundo da quadra olhando a rede, o mar e o pôr do sol
            cam.transform.position = new Vector3(-12.5f, 2.4f, -6.5f);
            cam.transform.LookAt(new Vector3(2f, 2.2f, 6f));
            cam.fieldOfView = 50f;
            Salvar(cam, "03_rede_e_mar.png");

            // 4. Panorama da orla
            cam.transform.position = new Vector3(8f, 9f, -24f);
            cam.transform.LookAt(new Vector3(-6f, 3f, 25f));
            cam.fieldOfView = 55f;
            Salvar(cam, "04_orla.png");

            // 5. Retrato de frente do atleta azul 2, parado (confere a pose dos clipes e a pele)
            Transform a2 = atletas.Length > 1 ? atletas[1].transform : null;
            if (a2)
            {
                cam.transform.position = a2.position + a2.forward * 3.2f + Vector3.up * 1.25f;
                cam.transform.LookAt(a2.position + Vector3.up * 1.0f);
                cam.fieldOfView = 35f;
                Salvar(cam, "05_atleta_frente.png");
            }

            LiberarGrafos();
            Debug.Log("Pé na Areia: capturas salvas em " + Path.GetFullPath(Pasta));
        }

        static readonly List<PlayableGraph> Grafos = new List<PlayableGraph>();

        /// <summary>
        /// Fora do Play, o Animator não roda sozinho: monta um PlayableGraph com o mesmo controlador
        /// e avança o tempo à mão (é assim que a Timeline mostra prévias).
        /// </summary>
        static void Posar(AthleteController atleta, float velocidade, float tempo)
        {
            var visual = atleta.GetComponent<AtletaVisual>();
            var animacao = atleta.GetComponent<AtletaAnimacao>();
            if (!visual) return;
            visual.Montar();
            Animator anim = visual.Animator;
            if (!anim || !animacao || !animacao.controlador) return;
            anim.applyRootMotion = false;

            PlayableGraph grafo = PlayableGraph.Create("Captura " + atleta.name);
            grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var saida = AnimationPlayableOutput.Create(grafo, "Pose", anim);
            var ctrl = AnimatorControllerPlayable.Create(grafo, animacao.controlador);
            saida.SetSourcePlayable(ctrl);
            ctrl.SetFloat("Velocidade", velocidade);
            grafo.Evaluate(0f);
            const float passo = 1f / 30f;
            for (float t = 0f; t < tempo; t += passo) grafo.Evaluate(passo);
            Grafos.Add(grafo);
        }

        static void LiberarGrafos()
        {
            foreach (PlayableGraph g in Grafos) if (g.IsValid()) g.Destroy();
            Grafos.Clear();
        }

        static RenderTexture Renderizar(Camera cam)
        {
            var rt = new RenderTexture(Largura, Altura, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            rt.Create();
            var pedido = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, pedido)) RenderPipeline.SubmitRenderRequest(cam, pedido);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            return rt;
        }

        static void Salvar(Camera cam, string arquivo)
        {
            Renderizar(cam).Release();
            RenderTexture rt = Renderizar(cam); // 2ª vez: o pós-processamento já tem o histórico do quadro anterior

            var anterior = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Largura, Altura, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Largura, Altura), 0, 0);
            tex.Apply();
            RenderTexture.active = anterior;
            File.WriteAllBytes(Path.Combine(Pasta, arquivo), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
