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
                new AparenciaAtleta(CorpoBase.Masculino, CatalogoAtletasBuilder.IdDreads, PeNaAreia.Visual.AtletaVisual.TomDoAtletaPronto), new Color(0.95f, 0.45f, 0.15f));
            CreateCamera(ball.transform, athlete.transform);

            var trainingGo = new GameObject("ModoTreino");
            var training = trainingGo.AddComponent<TrainingMode>();
            var efeitosTreino = new GameObject("EfeitosAreia").AddComponent<PeNaAreia.Visual.EfeitosAreia>();
            efeitosTreino.bola = ball;
            efeitosTreino.atletas = new[] { athlete };
            efeitosTreino.material = MaterialPoeira();
            CriarMarcas(efeitosTreino);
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
                new AparenciaAtleta(CorpoBase.Masculino, CatalogoAtletasBuilder.IdDreads, PeNaAreia.Visual.AtletaVisual.TomDoAtletaPronto), new AparenciaAtleta(CorpoBase.Feminino, CatalogoAtletasBuilder.IdCoque, 2),
                new AparenciaAtleta(CorpoBase.Masculino, CatalogoAtletasBuilder.IdDreads, 6), new AparenciaAtleta(CorpoBase.Feminino, CatalogoAtletasBuilder.IdCoque, 5),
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
            GameObject indicator = MateriaisCenario.Modelo("Seta", null, Vector3.zero, estatico: false, sombra: false) ?? new GameObject();
            indicator.name = "VoceControla";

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
            CriarMarcas(efeitos);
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

            Material marker = GetMaterial("Marca", new Color(0.1f, 0.1f, 0.1f), 0.1f);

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

            // Chão da quadra: só o collider em que o CharacterController pisa. Quem aparece é a malha AreiaDaPraia.
            var ground = new GameObject("Areia");
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.AddComponent<BoxCollider>().size = new Vector3(40f, 1f, 30f);

            // Bola: física própria, sem collider da Unity. A malha fica dentro de "Amassado", que BolaVisual achata nas batidas.
            var ballGo = new GameObject("Bola");
            ballGo.transform.position = new Vector3(4f, 1.5f, 0f);
            ball = ballGo.AddComponent<BallBody>();
            var amassado = new GameObject("Amassado").transform;
            amassado.SetParent(ballGo.transform, false);
            GameObject malhaBola = MateriaisCenario.Modelo("Bola", amassado, Vector3.zero, estatico: false);
            ball.visual = malhaBola.transform;
            var bolaVisual = ballGo.AddComponent<PeNaAreia.Visual.BolaVisual>();
            bolaVisual.bola = ball;
            bolaVisual.amassado = amassado;

            BuildCourtLines();
            BuildNet(ball);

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
            cam.farClipPlane = 1500f; // morros no horizonte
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
            dados.dithering = true; // tira os degraus do degradê do céu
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

        /// <summary>
        /// Fitas azuis da quadra: tecido de 6 cm largado na areia, com ondulação leve, trechos meio enterrados e
        /// as ilhoses com corda nos cantos.
        /// </summary>
        static void BuildCourtLines()
        {
            var parent = new GameObject("Linhas").transform;
            Material fita = MateriaisCenario.Tingido("LonaListra", "Linha", new Color(0.05f, 0.22f, 0.78f));
            const float w = 0.06f;
            float hx = Court.HalfLength, hz = Court.HalfWidth;
            Vector3[] cantos = { new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz), new Vector3(hx, 0f, hz), new Vector3(hx, 0f, -hz) };
            string[] nomes = { "FundoEsquerdo", "LateralFundo", "FundoDireito", "LateralFrente" };
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = cantos[k], b = cantos[(k + 1) % 4], d = (b - a).normalized, l = Vector3.Cross(Vector3.up, d) * (w / 2f);
                a -= d * (w / 2f); b += d * (w / 2f);
                int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.12f);
                var v = new Vector3[(n + 1) * 4]; var uv = new Vector2[v.Length]; var tri = new System.Collections.Generic.List<int>();
                for (int i = 0; i <= n; i++)
                {
                    float t = (float)i / n, s = t * Vector3.Distance(a, b);
                    float solta = Mathf.Clamp01(Mathf.Min(s, Vector3.Distance(a, b) - s) / 0.6f); // presa nos cantos
                    float torta = (Mathf.PerlinNoise(s * 0.55f, k * 7.3f) - 0.5f) * 0.03f * solta;
                    float onda = 0.007f + (Mathf.PerlinNoise(s * 1.7f, k * 3.1f + 5f) - 0.35f) * 0.014f * solta;
                    float inclina = (Mathf.PerlinNoise(s * 1.1f, k * 5.7f + 11f) - 0.5f) * 0.008f * solta;
                    Vector3 c = Vector3.Lerp(a, b, t) + l.normalized * torta;
                    for (int q = 0; q < 4; q++)
                    {
                        float x = -1f + q * 2f / 3f;
                        float borda = q == 0 || q == 3 ? -0.005f : 0f; // as beiradas entram na areia
                        v[i * 4 + q] = c + l * x + Vector3.up * (onda + x * inclina + borda);
                        uv[i * 4 + q] = new Vector2(s / 0.25f, q / 3f * 0.24f);
                        if (i == n || q == 3) continue;
                        int o = i * 4 + q;
                        tri.AddRange(new[] { o, o + 4, o + 5, o, o + 5, o + 1 });
                    }
                }
                var mesh = new Mesh { name = nomes[k], vertices = v, uv = uv };
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                var go = new GameObject(nomes[k]);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = fita;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                MateriaisCenario.MarcarEstatico(go);

                // Corda de cada canto até a estaca enterrada, na diagonal para fora.
                Vector3 fora = new Vector3(Mathf.Sign(cantos[k].x), 0f, Mathf.Sign(cantos[k].z)).normalized;
                Corda(parent, cantos[k] + Vector3.up * 0.006f, cantos[k] + fora * 0.75f - Vector3.up * 0.03f, 0.004f);
            }
        }

        /// <summary>Corda reta entre dois pontos (cilindro fino).</summary>
        static void Corda(Transform pai, Vector3 a, Vector3 b, float raio)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Corda";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(pai, false);
            go.transform.position = (a + b) / 2f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
            go.transform.localScale = new Vector3(raio * 2f, Vector3.Distance(a, b) / 2f, raio * 2f);
            go.GetComponent<Renderer>().sharedMaterial = MateriaisCenario.Pegar("Corda");
            MateriaisCenario.MarcarEstatico(go);
        }

        /// <summary>Rede de verdade: pano que balança (RedeFisica), postes acolchoados afastados, cordas, estais e antenas.</summary>
        static void BuildNet(BallBody bola)
        {
            var parent = new GameObject("Rede").transform;
            float span = Court.Width + 2f * Court.NetOverhang;
            const float altura = 1f, folga = 0.45f;

            var rede = new GameObject("Pano").AddComponent<PeNaAreia.Visual.RedeFisica>();
            rede.enabled = false; // só monta depois de configurada
            rede.transform.SetParent(parent, false);
            rede.bola = bola;
            rede.topo = Court.NetHeight;
            rede.tamanho = new Vector2(span, altura);
            rede.malha = Pano("Malha", "MalhaRede");
            rede.faixas = Pano("Faixas", "FitaRede");
            rede.Construir();
            rede.enabled = true;

            foreach (float lado in new[] { -1f, 1f })
            {
                float zPoste = lado * (span / 2f + folga), zPano = lado * span / 2f;
                MateriaisCenario.Modelo("PosteRede", parent, new Vector3(0f, 0f, zPoste), lado > 0f ? 0f : 180f);
                foreach (float y in new[] { Court.NetHeight - 0.035f, Court.NetHeight - altura / 2f, Court.NetHeight - altura + 0.035f })
                    Corda(parent, new Vector3(0f, y, zPano), new Vector3(0f, y, zPoste - lado * 0.04f), 0.005f);
                // Estais: do alto do poste para a areia, abrindo em V.
                foreach (float x in new[] { -1.1f, 1.1f })
                    Corda(parent, new Vector3(0f, 2.36f, zPoste), new Vector3(x, -0.02f, zPoste + lado * 1.7f), 0.005f);
                MateriaisCenario.Modelo("Antena", parent, new Vector3(0f, Court.NetHeight - altura, lado * Court.HalfWidth));
            }

            // Parede invisível: o atleta não atravessa para o lado do adversário
            var wall = new GameObject("BarreiraDaRede");
            wall.transform.SetParent(parent, false);
            var box = wall.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 2f, 0f);
            box.size = new Vector3(0.2f, 4f, 30f);

            MeshFilter Pano(string nome, string material)
            {
                var go = new GameObject(nome);
                go.transform.SetParent(rede.transform, false);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = MateriaisCenario.Pegar(material);
                // Só as faixas fazem sombra: os fios são finos demais para o mapa de sombra e viravam um bloco escuro na areia.
                r.shadowCastingMode = nome == "Faixas" ? UnityEngine.Rendering.ShadowCastingMode.TwoSided : UnityEngine.Rendering.ShadowCastingMode.Off;
                return go.AddComponent<MeshFilter>();
            }
        }

        /// <summary>Pegadas dos atletas e covas da bola na areia.</summary>
        static void CriarMarcas(PeNaAreia.Visual.EfeitosAreia efeitos)
        {
            var marcas = efeitos.gameObject.AddComponent<PeNaAreia.Visual.MarcasAreia>();
            marcas.bola = efeitos.bola;
            marcas.atletas = efeitos.atletas;
            marcas.efeitos = efeitos;
            marcas.carimbo = Shader.Find("Hidden/PeNaAreia/Carimbo");
            marcas.marcaPe = MateriaisCenario.Textura("MarcaPe.png");
            marcas.marcaBola = MateriaisCenario.Textura("MarcaBola.png");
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
