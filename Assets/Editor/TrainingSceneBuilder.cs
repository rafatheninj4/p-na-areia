using System.IO;
using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using PeNaAreia.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Monta a cena de treino só com formas simples (cubos, esferas, cápsulas),
    /// para ninguém precisar montar nada à mão. Menu: Pé na Areia → Criar cena de treino / de partida 2x2 / do menu.
    /// </summary>
    public static class TrainingSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Treino.unity";
        const string MaterialFolder = "Assets/Materials";

        const string MatchScenePath = "Assets/Scenes/Partida2x2.unity";
        const string MenuScenePath = "Assets/Scenes/Menu.unity";

        [MenuItem("Pé na Areia/Criar cena de treino")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildTraining();
        }

        [MenuItem("Pé na Areia/Criar cena de partida 2x2")]
        public static void BuildMatchMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildMatch();
        }

        [MenuItem("Pé na Areia/Criar cena do menu")]
        public static void BuildMenuMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildMenu();
        }

        /// <summary>Cria todas as cenas sem perguntar nada. Usado pela linha de comando (-executeMethod).</summary>
        public static void BuildAll()
        {
            GraficosURP.Configurar();
            AnimacoesAtleta.Controlador(true);
            BuildTraining();
            BuildMatch();
            BuildMenu();
            EditorSceneManager.OpenScene(MenuScenePath);
        }

        /// <summary>Menu principal: a quadra vazia com uma câmera girando devagar. A interface nasce por código (GameFlow).</summary>
        static void BuildMenu()
        {
            var scene = NewEnvironment(out BallBody ball);
            Object.DestroyImmediate(ball.landingMarker.gameObject);
            Object.DestroyImmediate(ball.gameObject);

            var camGo = new GameObject("CameraMenu");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            ConfigurarCameraURP(cam);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<MenuCameraOrbit>();
            Object.FindAnyObjectByType<PeNaAreia.Visual.IluminacaoPraia>()?.Aplicar();

            Save(scene, MenuScenePath);
            Debug.Log("Pé na Areia: cena do menu criada em " + MenuScenePath + ". Aperte Play!");
        }

        static void BuildTraining()
        {
            var scene = NewEnvironment(out BallBody ball);

            AthleteController athlete = CreateAthlete("Atleta", new Vector3(-4f, 0.05f, 0f), GetMaterial("Atleta", new Color(0.95f, 0.45f, 0.2f)), ball,
                new AparenciaAtleta(CorpoBase.Masculino, 1, 0), new Color(0.95f, 0.45f, 0.15f));
            CreateCamera(ball.transform, athlete.transform);

            var trainingGo = new GameObject("ModoTreino");
            var training = trainingGo.AddComponent<TrainingMode>();
            var efeitosTreino = new GameObject("EfeitosAreia").AddComponent<PeNaAreia.Visual.EfeitosAreia>();
            efeitosTreino.bola = ball;
            efeitosTreino.atletas = new[] { athlete };
            efeitosTreino.material = MaterialPoeira();
            training.athlete = athlete;
            training.ball = ball;

            Save(scene, ScenePath);
            Debug.Log("Pé na Areia: cena de treino criada em " + ScenePath + ". Aperte Play!");
        }

        static void BuildMatch()
        {
            var scene = NewEnvironment(out BallBody ball);

            Material blue = GetMaterial("TimeAzul", new Color(0.2f, 0.45f, 0.95f));
            Material red = GetMaterial("TimeVermelho", new Color(0.9f, 0.25f, 0.2f));
            string[] names = { "Azul1", "Azul2", "Vermelho1", "Vermelho2" };
            Vector3[] spots =
            {
                new Vector3(-5.5f, 0.05f, -2.2f), new Vector3(-5.5f, 0.05f, 2.2f),
                new Vector3(5.5f, 0.05f, -2.2f), new Vector3(5.5f, 0.05f, 2.2f),
            };

            // Visual de cada atleta: corpo, cabelo (ID do catálogo) e tom de pele. A cor do uniforme é a da dupla.
            AparenciaAtleta[] looks =
            {
                new AparenciaAtleta(CorpoBase.Masculino, 1, 0), new AparenciaAtleta(CorpoBase.Feminino, 2, 2),
                new AparenciaAtleta(CorpoBase.Masculino, 7, 3), new AparenciaAtleta(CorpoBase.Feminino, 6, 6),
            };
            Color[] teamColors = { new Color(0.15f, 0.4f, 0.95f), new Color(0.92f, 0.22f, 0.18f) };

            var athletes = new AthleteController[4];
            for (int i = 0; i < 4; i++)
            {
                athletes[i] = CreateAthlete(names[i], spots[i], i < 2 ? blue : red, ball, looks[i], teamColors[i / 2]);
                athletes[i].playerId = i;
                athletes[i].team = i / 2;
                athletes[i].randomSeed = 1234 + i * 31;
                athletes[i].gameObject.AddComponent<BotBrain>();
            }

            BroadcastCamera cam = CreateCamera(ball.transform, athletes[0].transform);

            // Seta amarela em cima de quem você controla
            var indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicator.name = "VoceControla";
            Object.DestroyImmediate(indicator.GetComponent<Collider>());
            indicator.transform.localScale = new Vector3(0.35f, 0.06f, 0.35f);
            indicator.GetComponent<Renderer>().sharedMaterial = GetMaterial("Indicador", new Color(1f, 0.9f, 0.1f));

            var matchGo = new GameObject("ModoPartida");
            var match = matchGo.AddComponent<MatchMode>();
            match.athletes = athletes;
            match.ball = ball;
            match.broadcastCamera = cam;
            match.controlIndicator = indicator.transform;
            foreach (AthleteController a in athletes) a.GetComponent<BotBrain>().match = match;

            var efeitos = new GameObject("EfeitosAreia").AddComponent<PeNaAreia.Visual.EfeitosAreia>();
            efeitos.bola = ball;
            efeitos.atletas = athletes;
            efeitos.material = MaterialPoeira();
            cam.cinema = GameObject.Find("PosCinema")?.GetComponent<Volume>();

            Save(scene, MatchScenePath);
            Debug.Log("Pé na Areia: cena da partida 2x2 criada em " + MatchScenePath + ". Aperte Play!");
        }

        /// <summary>Cena nova com luz, areia, linhas, rede e bola.</summary>
        static UnityEngine.SceneManagement.Scene NewEnvironment(out BallBody ball)
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(MaterialFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material sand = CenarioPraiaBuilder.MaterialAreia("Areia", 40f, 30f);
            Material line = GetMaterial("Linha", new Color(0.08f, 0.28f, 0.85f), 0.45f);
            Material net = GetMaterial("Rede", new Color(0.06f, 0.06f, 0.07f), 0.2f);
            MateriaisURP.Recorte(net);
            net.SetTexture("_BaseMap", MateriaisURP.TexturaRede());
            Material post = GetMaterial("Poste", new Color(0.82f, 0.84f, 0.86f), 0.7f, 0.9f);
            Material ballMat = GetMaterial("Bola", new Color(1f, 0.86f, 0.05f), 0.55f);
            Material marker = GetMaterial("Marca", new Color(0.1f, 0.1f, 0.1f), 0.1f);
            Material faixa = GetMaterial("FaixaRede", new Color(0.92f, 0.92f, 0.9f), 0.35f);
            Material protecao = GetMaterial("ProtecaoPoste", new Color(0.05f, 0.22f, 0.62f), 0.3f);

            // Luz de fim de tarde
            var lightGo = new GameObject("Sol");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.9f, 0.75f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            var luzUrp = lightGo.AddComponent<UniversalAdditionalLightData>();
            luzUrp.softShadowQuality = SoftShadowQuality.Medium;
            CenarioPraiaBuilder.Montar(light); // praia do Rio ao pôr do sol (troque o horário no componente do Sol)

            // Pós-processamento global (perfil em Assets/Settings/Graficos/PosPraia.asset)
            var posGo = new GameObject("PosProcessamento");
            var volume = posGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GraficosURP.PerfilPos);

            // Volume de cinema (desfoque de fundo), desligado; a câmera de TV liga nos closes.
            var cinemaGo = new GameObject("PosCinema");
            var cinema = cinemaGo.AddComponent<Volume>();
            cinema.isGlobal = true;
            cinema.priority = 1f;
            cinema.weight = 0f;
            cinema.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GraficosURP.PerfilCinema);

            // Sonda de reflexo da quadra: a bola, a pele e a areia molhada refletem o céu e o cenário de verdade.
            var sondaGo = new GameObject("SondaReflexo");
            sondaGo.transform.position = new Vector3(0f, 1.5f, 0f);
            var sonda = sondaGo.AddComponent<ReflectionProbe>();
            sonda.mode = ReflectionProbeMode.Baked;
            sonda.size = new Vector3(120f, 30f, 110f);
            sonda.resolution = 256;
            sonda.boxProjection = false;
            sonda.importance = 1;

            // Areia (o CharacterController pisa neste collider)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Areia";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 30f);
            ground.GetComponent<Renderer>().sharedMaterial = sand;

            BuildCourtLines(line);
            BuildNet(net, post, faixa, protecao);

            // Bola: física própria, sem collider da Unity
            var ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballGo.name = "Bola";
            Object.DestroyImmediate(ballGo.GetComponent<Collider>());
            float diameter = BallParams.Default.radius * 2f;
            ballGo.transform.localScale = Vector3.one * diameter;
            ballGo.transform.position = new Vector3(4f, 1.5f, 0f);
            ballGo.GetComponent<Renderer>().sharedMaterial = ballMat;
            ball = ballGo.AddComponent<BallBody>();
            ball.visual = ballGo.transform;

            var markerGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            markerGo.name = "MarcaDeQueda";
            Object.DestroyImmediate(markerGo.GetComponent<Collider>());
            markerGo.transform.localScale = new Vector3(0.5f, 0.005f, 0.5f);
            markerGo.GetComponent<Renderer>().sharedMaterial = marker;
            ball.landingMarker = markerGo.transform;

            return scene;
        }

        static AthleteController CreateAthlete(string name, Vector3 position, Material skin, BallBody ball,
            AparenciaAtleta look, Color uniformColor)
        {
            var athleteGo = new GameObject(name);
            athleteGo.transform.position = position;
            athleteGo.transform.rotation = Quaternion.LookRotation(new Vector3(position.x < 0f ? 1f : -1f, 0f, 0f));
            var cc = athleteGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Corpo";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(athleteGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.8f, 0.55f);
            body.GetComponent<Renderer>().sharedMaterial = skin;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Cabeca";
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(athleteGo.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            head.transform.localScale = Vector3.one * 0.3f;
            head.GetComponent<Renderer>().sharedMaterial = skin;

            var athlete = athleteGo.AddComponent<AthleteController>();
            athlete.ball = ball;

            // Atleta 3D: a cápsula fica como reserva e some quando o modelo carrega.
            var visual = athleteGo.AddComponent<PeNaAreia.Visual.AtletaVisual>();
            visual.catalogo = CatalogoAtletasBuilder.Atualizar();
            visual.aparencia = look;
            visual.corUniforme = uniformColor;
            visual.esconderAoMontar = new[] { body, head };
            var animacao = athleteGo.AddComponent<PeNaAreia.Visual.AtletaAnimacao>();
            animacao.controlador = AnimacoesAtleta.Controlador();
            return athlete;
        }

        static BroadcastCamera CreateCamera(Transform ball, Transform athlete)
        {
            var camGo = new GameObject("CameraTV");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            ConfigurarCameraURP(cam);
            camGo.AddComponent<AudioListener>();
            var broadcast = camGo.AddComponent<BroadcastCamera>();
            broadcast.ball = ball;
            broadcast.athlete = athlete;
            camGo.transform.position = new Vector3(0f, 6.5f, -15.5f);
            camGo.transform.LookAt(new Vector3(0f, 1.4f, 0f));
            Object.FindAnyObjectByType<PeNaAreia.Visual.IluminacaoPraia>()?.Aplicar(); // céu de pôr do sol na câmera
            return broadcast;
        }

        /// <summary>Câmera com pós-processamento e anti-serrilhado SMAA (barato e bom para vídeo integrado).</summary>
        static void ConfigurarCameraURP(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1500f;
            cam.allowHDR = true;
            UniversalAdditionalCameraData dados = cam.GetUniversalAdditionalCameraData();
            dados.renderPostProcessing = true;
            dados.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            dados.antialiasingQuality = AntialiasingQuality.High;
            dados.renderShadows = true;
            dados.requiresDepthOption = CameraOverrideOption.UsePipelineSettings;
        }

        /// <summary>
        /// Gera a luz ambiente e o reflexo do céu da cena (sem lightmaps: só o ambiente).
        /// Sem isso, materiais brilhantes (pele, bola, mar) refletem cinza.
        /// </summary>
        static void BakeAmbiente()
        {
            var config = new LightingSettings { name = "AmbientePraia", bakedGI = false, realtimeGI = false };
            Lightmapping.lightingSettings = config;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.defaultReflectionResolution = 128;
            try { Lightmapping.Bake(); }
            catch (System.Exception e) { Debug.LogWarning("Pé na Areia: bake do ambiente falhou: " + e.Message); }
        }

        static void Save(UnityEngine.SceneManagement.Scene scene, string path)
        {
            EditorSceneManager.SaveScene(scene, path);
            BakeAmbiente();
            EditorSceneManager.SaveScene(scene, path);
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (string p in new[] { MenuScenePath, MatchScenePath, ScenePath })
                if (File.Exists(p)) scenes.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void BuildCourtLines(Material material)
        {
            var parent = new GameObject("Linhas").transform;
            const float w = 0.06f, h = 0.01f;
            float L = Court.Length, W = Court.Width;

            Line("FundoEsquerdo", new Vector3(-Court.HalfLength, 0f, 0f), new Vector3(w, h, W + w));
            Line("FundoDireito", new Vector3(Court.HalfLength, 0f, 0f), new Vector3(w, h, W + w));
            Line("LateralFrente", new Vector3(0f, 0f, -Court.HalfWidth), new Vector3(L + w, h, w));
            Line("LateralFundo", new Vector3(0f, 0f, Court.HalfWidth), new Vector3(L + w, h, w));

            void Line(string name, Vector3 position, Vector3 scale)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.position = position + Vector3.up * (h / 2f);
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        /// <summary>Rede de verdade: malha vazada de 10 cm, faixa branca em cima e embaixo, postes com proteção azul.</summary>
        static void BuildNet(Material netMaterial, Material postMaterial, Material tapeMaterial, Material padMaterial)
        {
            var parent = new GameObject("Rede").transform;
            float span = Court.Width + 2f * Court.NetOverhang;
            const float altura = 1f, celula = 0.1f;

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mesh.name = "Malha";
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(parent, false);
            mesh.transform.position = new Vector3(0f, Court.NetHeight - altura / 2f, 0f);
            mesh.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            mesh.transform.localScale = new Vector3(span, altura, 1f);
            var malha = mesh.GetComponent<Renderer>();
            malha.sharedMaterial = netMaterial;
            malha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            netMaterial.SetTextureScale("_BaseMap", new Vector2(span / celula, altura / celula));

            Peca(PrimitiveType.Cube, "FaixaSuperior", new Vector3(0f, Court.NetHeight - 0.035f, 0f), new Vector3(0.012f, 0.07f, span), tapeMaterial);
            Peca(PrimitiveType.Cube, "FaixaInferior", new Vector3(0f, Court.NetHeight - altura + 0.025f, 0f), new Vector3(0.01f, 0.05f, span), tapeMaterial);
            Peca(PrimitiveType.Cube, "Cabo", new Vector3(0f, Court.NetHeight - 0.01f, 0f), new Vector3(0.008f, 0.008f, span + 0.25f), postMaterial);

            foreach (float z in new[] { -span / 2f - 0.12f, span / 2f + 0.12f })
            {
                float alturaPoste = Court.NetHeight + 0.25f;
                Peca(PrimitiveType.Cylinder, "Poste", new Vector3(0f, alturaPoste / 2f, z), new Vector3(0.09f, alturaPoste / 2f, 0.09f), postMaterial);
                Peca(PrimitiveType.Cylinder, "Protecao", new Vector3(0f, 0.9f, z), new Vector3(0.22f, 0.9f, 0.22f), padMaterial);
                Peca(PrimitiveType.Sphere, "Topo", new Vector3(0f, alturaPoste, z), Vector3.one * 0.11f, postMaterial);
            }

            // Antenas brancas e vermelhas nas laterais da quadra
            foreach (float z in new[] { -Court.HalfWidth, Court.HalfWidth })
                for (int k = 0; k < 12; k++)
                    Peca(PrimitiveType.Cylinder, "Antena", new Vector3(0f, Court.NetHeight - 1f + 0.075f + k * 0.15f, z),
                        new Vector3(0.012f, 0.075f, 0.012f), k % 2 == 0 ? tapeMaterial : GetMaterial("AntenaVermelha", new Color(0.85f, 0.1f, 0.1f), 0.4f));

            // Parede invisível: o atleta não atravessa para o lado do adversário
            var wall = new GameObject("BarreiraDaRede");
            wall.transform.SetParent(parent, false);
            var box = wall.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 2f, 0f);
            box.size = new Vector3(0.2f, 4f, 30f);

            void Peca(PrimitiveType tipo, string nome, Vector3 pos, Vector3 escala, Material mat)
            {
                var go = GameObject.CreatePrimitive(tipo);
                go.name = nome;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
                go.transform.localScale = escala;
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        /// <summary>Material das partículas de areia: textura redonda suave gerada por código, URP Particles/Unlit.</summary>
        static Material MaterialPoeira()
        {
            string caminhoTex = MateriaisURP.PastaTexturas + "/Poeira.png";
            if (!File.Exists(caminhoTex))
            {
                Directory.CreateDirectory(MateriaisURP.PastaTexturas);
                const int N = 64;
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
                var rng = new System.Random(3);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float d = new Vector2(x - N / 2f + 0.5f, y - N / 2f + 0.5f).magnitude / (N / 2f);
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (0.75f + 0.25f * (float)rng.NextDouble());
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                File.WriteAllBytes(caminhoTex, t.EncodeToPNG());
                AssetDatabase.ImportAsset(caminhoTex);
                var imp = (TextureImporter)AssetImporter.GetAtPath(caminhoTex);
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            string caminho = MaterialFolder + "/Poeira.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, caminho); }
            m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoTex));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); // transparente
            m.SetFloat("_Blend", 0f);   // alfa
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material GetMaterial(string name, Color color, float smoothness = 0.3f, float metallic = 0f) =>
            MateriaisURP.Material($"{MaterialFolder}/{name}.mat", color, smoothness, metallic);
    }
}
