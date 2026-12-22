using System.IO;
using PeNaAreia.Gameplay;
using PeNaAreia.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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

            // 9 e 10. Rostos de perto: um homem e uma mulher
            for (int i = 0; i < 2 && i < atletas.Length; i++)
            {
                Transform cabeca = atletas[i].GetComponent<AtletaVisual>()?.Animator?.GetBoneTransform(HumanBodyBones.Head);
                if (!cabeca) continue;
                Vector3 rosto = cabeca.position + Vector3.up * 0.07f, frente = atletas[i].transform.forward;
                cam.transform.position = rosto + (frente + atletas[i].transform.right * 0.45f).normalized * 1.15f + Vector3.up * 0.04f;
                cam.transform.LookAt(rosto);
                cam.fieldOfView = 30f;
                Salvar(cam, i == 0 ? "09_rosto_azul_1.png" : "10_rosto_azul_2.png");
            }

            // 13 a 16. Dupla vermelha de corpo inteiro e de perto (confere a cor da dupla e o tom de pele)
            for (int i = 2; i < 4 && i < atletas.Length; i++)
            {
                Transform v = atletas[i].transform;
                Vector3 lado = (v.forward + v.right * 0.45f).normalized;
                string nome = $"vermelho_{i - 1}";
                cam.transform.position = v.position + lado * 3.4f + Vector3.up * 1.25f;
                cam.transform.LookAt(v.position + Vector3.up * 0.95f);
                cam.fieldOfView = 36f;
                Salvar(cam, $"{9 + i * 2}_{nome}.png");
                cam.transform.position = v.position + lado * 1.7f + Vector3.up * 1.6f;
                cam.transform.LookAt(v.position + Vector3.up * 1.45f);
                cam.fieldOfView = 34f;
                Salvar(cam, $"{10 + i * 2}_{nome}_perto.png");
            }

            // 11. Plateia e guarda-sóis; 12. avenida, atrás da câmera de TV
            cam.transform.position = new Vector3(-2f, 1.9f, 5.5f);
            cam.transform.LookAt(new Vector3(-7f, 1.2f, 14f));
            cam.fieldOfView = 45f;
            Salvar(cam, "11_plateia.png");
            cam.transform.position = new Vector3(6f, 3.2f, 2f);
            cam.transform.LookAt(new Vector3(-14f, 5f, -30f));
            cam.fieldOfView = 55f;
            Salvar(cam, "12_avenida.png");

            // 17 e 18. Costas da dupla azul (confere alças e decote de trás)
            for (int i = 0; i < 2 && i < atletas.Length; i++)
            {
                Transform a = atletas[i].transform;
                Vector3 lado = (-a.forward + a.right * 0.35f).normalized;
                cam.transform.position = a.position + lado * 2.1f + Vector3.up * 1.75f;
                cam.transform.LookAt(a.position + Vector3.up * 1.3f);
                cam.fieldOfView = 34f;
                Salvar(cam, $"{17 + i}_costas_azul_{i + 1}.png");
            }

            // 19 e 20. Quem parou para ver o jogo, de perto; 21 a 23. quem senta e quem deita, a pessoa mais próxima da quadra
            for (int i = 0; i < 2; i++)
            {
                cam.transform.position = new Vector3(i == 0 ? -6.8f : 6.6f, 1.7f, 4.6f);
                cam.transform.LookAt(new Vector3(i == 0 ? -6.8f : 6.6f, 0.95f, 10.8f));
                cam.fieldOfView = 44f;
                Salvar(cam, $"{19 + i}_plateia_perto_{i + 1}.png");
            }
            string[] poses = { "BanhistaSentaF", "BanhistaSentaM", "BanhistaDeitaF" };
            for (int i = 0; i < poses.Length; i++)
            {
                Transform perto = null;
                foreach (Transform t in Object.FindObjectsByType<Transform>())
                    if (t.name.StartsWith(poses[i]) && (!perto || t.position.sqrMagnitude < perto.position.sqrMagnitude)) perto = t;
                if (!perto) { Debug.LogWarning("Pé na Areia: ninguém na pose " + poses[i]); continue; }
                Vector3 alvo = perto.position + Vector3.up * (i == 2 ? 0.2f : 0.55f);
                cam.transform.position = alvo + new Vector3(1.9f, 0.75f, 1.9f);
                cam.transform.LookAt(alvo);
                cam.fieldOfView = 42f;
                Salvar(cam, $"{21 + i}_{poses[i].Substring(8).ToLowerInvariant()}.png");
            }

            // 6. Close de comemoração (câmera de cinema): baixo, com o fundo desfocado
            var cinema = GameObject.Find("PosCinema")?.GetComponent<UnityEngine.Rendering.Volume>();
            if (cinema && atletas.Length > 1)
            {
                cinema.weight = 1f;
                Vector3 centro = (atletas[0].transform.position + atletas[1].transform.position) / 2f;
                cam.transform.position = centro + new Vector3(4.2f, 1.2f, -2.6f);
                cam.transform.LookAt(centro + Vector3.up * 1.15f);
                cam.fieldOfView = 30f;
                Salvar(cam, "06_close_cinema.png");
                cinema.weight = 0f;
            }

            // 7 e 8. Catálogo dos clipes novos: 4 atletas em fila, cada um num clipe (da esquerda para a direita).
            if (atletas.Length >= 4)
            {
                if (cinema) cinema.weight = 0f;
                CatalogoClipes(cam, atletas, "07_comemoracoes_e_lamentos.png",
                    ("Dance_Loop", 0.9f), ("Yes", 0.9f), ("Idle_No_Loop", 0.8f), ("Idle_FoldArms_Loop", 0.6f));
                CatalogoClipes(cam, atletas, "08_pulo_em_tres_tempos.png",
                    ("Jump_Start", 0.5f), ("Jump_Loop", 0.4f), ("Jump_Land", 0.4f), ("Idle_Rail_Call", 1.1f));
            }

            Debug.Log("Pé na Areia: capturas salvas em " + Path.GetFullPath(Pasta));
        }

        /// <summary>
        /// Fora do Play, o Animator não roda sozinho: aplica direto o clipe de locomoção mais próximo da velocidade
        /// (SampleAnimation funciona em Humanoid no editor).
        /// </summary>
        static void Posar(AthleteController atleta, float velocidade, float tempo)
        {
            var visual = atleta.GetComponent<AtletaVisual>();
            var animacao = atleta.GetComponent<AtletaAnimacao>();
            if (!visual) return;
            visual.Montar();
            Animator anim = visual.Animator;
            if (!anim || !animacao || !animacao.controlador) return;
            string nome = velocidade < 0.5f ? "Idle_Loop" : velocidade < 2.5f ? "Walk_Loop" : velocidade < 5f ? "Jog_Fwd_Loop" : "Sprint_Loop";
            foreach (AnimationClip c in animacao.controlador.animationClips)
                if (c.name == nome)
                {
                    anim.runtimeAnimatorController = animacao.controlador;
                    c.SampleAnimation(anim.gameObject, tempo % c.length);
                    visual.AlinharFrente(); // fora do Play, o clipe deixa o corpo virado ao contrário
                    return;
                }
        }

        /// <summary>Põe os 4 atletas lado a lado, de frente para a câmera, cada um parado num instante de um clipe.</summary>
        static void CatalogoClipes(Camera cam, AthleteController[] atletas, string arquivo, params (string clipe, float tempo)[] poses)
        {
            for (int i = 0; i < 4; i++)
            {
                Transform t = atletas[i].transform;
                t.position = new Vector3(-7.4f + i * 2f, 0f, -1f); // tudo num lado da quadra, para o poste não tapar
                t.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, -1f));
                var visual = atletas[i].GetComponent<AtletaVisual>();
                var animacao = atletas[i].GetComponent<AtletaAnimacao>();
                if (!visual || !animacao || !animacao.controlador) continue;
                visual.Montar();
                visual.Animator.runtimeAnimatorController = animacao.controlador;
                foreach (AnimationClip c in animacao.controlador.animationClips)
                    if (c.name == poses[i].clipe) { c.SampleAnimation(visual.Animator.gameObject, Mathf.Min(poses[i].tempo, c.length)); visual.AlinharFrente(); break; }
            }
            cam.transform.position = new Vector3(-4.4f, 1.7f, -8.5f);
            cam.transform.LookAt(new Vector3(-4.4f, 1.1f, -1f));
            cam.fieldOfView = 34f;
            Salvar(cam, arquivo);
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
