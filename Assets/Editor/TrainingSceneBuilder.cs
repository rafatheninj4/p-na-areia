using System.IO;
using PeNaAreia.Core;
using PeNaAreia.Gameplay;
using PeNaAreia.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.98f, 0.72f, 0.5f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<MenuCameraOrbit>();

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

            Save(scene, MatchScenePath);
            Debug.Log("Pé na Areia: cena da partida 2x2 criada em " + MatchScenePath + ". Aperte Play!");
        }

        /// <summary>Cena nova com luz, areia, linhas, rede e bola.</summary>
        static UnityEngine.SceneManagement.Scene NewEnvironment(out BallBody ball)
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(MaterialFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material sand = GetMaterial("Areia", new Color(0.93f, 0.82f, 0.6f));
            Material line = GetMaterial("Linha", new Color(0.15f, 0.35f, 0.9f));
            Material net = GetMaterial("Rede", new Color(0.1f, 0.1f, 0.1f));
            Material post = GetMaterial("Poste", new Color(0.85f, 0.85f, 0.85f));
            Material ballMat = GetMaterial("Bola", new Color(1f, 0.92f, 0.1f));
            Material marker = GetMaterial("Marca", new Color(0.2f, 0.2f, 0.2f));

            // Luz de fim de tarde
            var lightGo = new GameObject("Sol");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.9f, 0.75f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            CenarioPraiaBuilder.Montar(light); // praia do Rio ao pôr do sol (troque o horário no componente do Sol)

            // Areia (o CharacterController pisa neste collider)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Areia";
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 30f);
            ground.GetComponent<Renderer>().sharedMaterial = sand;

            BuildCourtLines(line);
            BuildNet(net, post);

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
            athleteGo.AddComponent<PeNaAreia.Visual.AtletaAnimacao>();
            return athlete;
        }

        static BroadcastCamera CreateCamera(Transform ball, Transform athlete)
        {
            var camGo = new GameObject("CameraTV");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            camGo.AddComponent<AudioListener>();
            var broadcast = camGo.AddComponent<BroadcastCamera>();
            broadcast.ball = ball;
            broadcast.athlete = athlete;
            camGo.transform.position = new Vector3(0f, 6.5f, -15.5f);
            camGo.transform.LookAt(new Vector3(0f, 1.4f, 0f));
            Object.FindAnyObjectByType<PeNaAreia.Visual.IluminacaoPraia>()?.Aplicar(); // céu de pôr do sol na câmera
            return broadcast;
        }

        static void Save(UnityEngine.SceneManagement.Scene scene, string path)
        {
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

        static void BuildNet(Material netMaterial, Material postMaterial)
        {
            var parent = new GameObject("Rede").transform;
            float span = Court.Width + 2f * Court.NetOverhang;

            var mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "Malha";
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(parent, false);
            mesh.transform.position = new Vector3(0f, Court.NetHeight - 0.5f, 0f);
            mesh.transform.localScale = new Vector3(0.03f, 1f, span);
            mesh.GetComponent<Renderer>().sharedMaterial = netMaterial;

            foreach (float z in new[] { -span / 2f - 0.1f, span / 2f + 0.1f })
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                p.name = "Poste";
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.transform.SetParent(parent, false);
                p.transform.position = new Vector3(0f, (Court.NetHeight + 0.2f) / 2f, z);
                p.transform.localScale = new Vector3(0.1f, (Court.NetHeight + 0.2f) / 2f, 0.1f);
                p.GetComponent<Renderer>().sharedMaterial = postMaterial;
            }

            // Parede invisível: o atleta não atravessa para o lado do adversário
            var wall = new GameObject("BarreiraDaRede");
            wall.transform.SetParent(parent, false);
            var box = wall.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 2f, 0f);
            box.size = new Vector3(0.2f, 4f, 30f);
        }

        static Material GetMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
