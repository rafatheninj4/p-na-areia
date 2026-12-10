using System.IO;
using PeNaAreia.Visual;
using UnityEditor;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Entorno da praia urbana do Rio, feito com formas simples enquanto não há modelos:
    /// mar, calçadão, coqueiros, barracas, prédios ao longe e o céu de pôr do sol.
    /// A câmera de TV olha para o mar (+z); o calçadão fica atrás dela (-z).
    /// </summary>
    public static class CenarioPraiaBuilder
    {
        const string Pasta = "Assets/Materials/Praia";

        public static IluminacaoPraia Montar(Light sol)
        {
            Directory.CreateDirectory(Pasta);
            var raiz = new GameObject("CenarioPraia").transform;

            Material mar = Mat("Mar", new Color(0.12f, 0.42f, 0.55f), 0.9f);
            Material espuma = Mat("Espuma", new Color(0.92f, 0.95f, 0.95f), 0.2f);
            Material areiaFora = Mat("AreiaFora", new Color(0.9f, 0.78f, 0.56f), 0f);
            Material calcadao = Mat("Calcadao", new Color(0.88f, 0.86f, 0.82f), 0.1f);
            Material tronco = Mat("TroncoCoqueiro", new Color(0.45f, 0.33f, 0.22f), 0f);
            Material folha = Mat("FolhaCoqueiro", new Color(0.18f, 0.42f, 0.16f), 0.1f);
            Material lona = Mat("LonaBarraca", new Color(0.95f, 0.45f, 0.15f), 0.1f);
            Material lona2 = Mat("LonaBarraca2", new Color(0.15f, 0.55f, 0.85f), 0.1f);
            Material mastro = Mat("Mastro", new Color(0.9f, 0.9f, 0.88f), 0.3f);
            Material[] predios =
            {
                Mat("Predio1", new Color(0.92f, 0.86f, 0.76f), 0.2f), Mat("Predio2", new Color(0.82f, 0.74f, 0.66f), 0.2f),
                Mat("Predio3", new Color(0.7f, 0.72f, 0.74f), 0.3f), Mat("Predio4", new Color(0.95f, 0.92f, 0.88f), 0.2f),
            };

            // Faixa de areia larga em volta da quadra e o mar no horizonte.
            Cubo(raiz, "AreiaLarga", new Vector3(0f, -0.52f, 8f), new Vector3(220f, 1f, 70f), areiaFora);
            Cubo(raiz, "Mar", new Vector3(0f, -0.35f, 243f), new Vector3(1200f, 0.1f, 400f), mar);
            Cubo(raiz, "Espuma", new Vector3(0f, -0.3f, 43.5f), new Vector3(220f, 0.05f, 1.2f), espuma);

            // Calçadão com ondas pretas e brancas (faixas alternadas) atrás da câmera.
            Material pedraPreta = Mat("PedraPreta", new Color(0.12f, 0.12f, 0.12f), 0.1f);
            Cubo(raiz, "Calcadao", new Vector3(0f, -0.4f, -28f), new Vector3(220f, 1f, 8f), calcadao);
            for (int i = -22; i <= 22; i++)
                Cubo(raiz, "Onda", new Vector3(i * 5f, 0.11f, -28f + Mathf.Sin(i) * 1.5f), new Vector3(2.4f, 0.02f, 0.6f), pedraPreta);

            // Coqueiros e barracas ao longo da areia.
            var rng = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                float x = -65f + i * 10f + (float)rng.NextDouble() * 3f;
                if (Mathf.Abs(x) < 14f) continue; // não tapa a quadra
                Coqueiro(raiz, new Vector3(x, 0f, -21f + (float)rng.NextDouble() * 2f), tronco, folha, rng);
            }
            for (int i = 0; i < 10; i++)
            {
                float x = -48f + i * 11f;
                if (Mathf.Abs(x) < 13f) continue;
                Barraca(raiz, new Vector3(x, 0f, 22f + (float)rng.NextDouble() * 6f), i % 2 == 0 ? lona : lona2, mastro);
            }

            // Morros ao longe, à direita (silhueta do Rio no pôr do sol).
            Material morro = Mat("Morro", new Color(0.12f, 0.16f, 0.13f), 0f);
            var m1 = Primitiva(raiz, PrimitiveType.Sphere, "Morro", new Vector3(230f, -45f, 300f), new Vector3(120f, 150f, 80f), morro);
            var m2 = Primitiva(raiz, PrimitiveType.Sphere, "Morro", new Vector3(150f, -45f, 340f), new Vector3(90f, 110f, 70f), morro);
            m1.transform.rotation = Quaternion.Euler(0f, 0f, -12f);
            m2.transform.rotation = Quaternion.Euler(0f, 0f, 8f);

            // Prédios nas pontas da orla, longe da câmera.
            for (int i = 0; i < 24; i++)
            {
                float x = (i < 12 ? -1f : 1f) * (75f + (i % 12) * 9f);
                float h = 18f + (float)rng.NextDouble() * 30f;
                Cubo(raiz, "Predio", new Vector3(x, h / 2f - 0.5f, -45f - (float)rng.NextDouble() * 10f),
                    new Vector3(8f, h, 10f), predios[i % predios.Length]);
            }

            // Refletores para o horário da noite.
            var refletores = new Light[4];
            // Dois do lado do mar e dois atrás da câmera de TV, para não tapar a quadra.
            Vector3[] cantos = { new Vector3(-12f, 9f, -18f), new Vector3(12f, 9f, -18f), new Vector3(-12f, 9f, 10f), new Vector3(12f, 9f, 10f) };
            for (int i = 0; i < 4; i++)
            {
                Cubo(raiz, "PosteRefletor", new Vector3(cantos[i].x, 4.5f, cantos[i].z), new Vector3(0.2f, 9f, 0.2f), mastro);
                var go = new GameObject("Refletor");
                go.transform.SetParent(raiz, false);
                go.transform.position = cantos[i];
                go.transform.LookAt(Vector3.zero);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.range = 30f;
                l.spotAngle = 75f;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.96f, 0.88f);
                l.enabled = false;
                refletores[i] = l;
            }

            string caminhoCeu = Pasta + "/CeuPraia.mat";
            var ceu = AssetDatabase.LoadAssetAtPath<Material>(caminhoCeu);
            if (!ceu)
            {
                ceu = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(ceu, caminhoCeu);
            }

            var ilum = sol.gameObject.AddComponent<IluminacaoPraia>();
            ilum.sol = sol;
            ilum.refletores = refletores;
            ilum.ceu = ceu;
            ilum.horario = IluminacaoPraia.Horario.PorDoSol;
            ilum.Aplicar();
            return ilum;
        }

        static void Coqueiro(Transform raiz, Vector3 base_, Material tronco, Material folha, System.Random rng)
        {
            var c = new GameObject("Coqueiro").transform;
            c.SetParent(raiz, false);
            c.position = base_;
            float altura = 7f + (float)rng.NextDouble() * 3f;
            float inclina = -8f + (float)rng.NextDouble() * 16f;
            var t = Primitiva(c, PrimitiveType.Cylinder, "Tronco", base_ + Vector3.up * altura / 2f, new Vector3(0.35f, altura / 2f, 0.35f), tronco);
            t.transform.RotateAround(base_, Vector3.forward, inclina);
            Vector3 topo = base_ + Quaternion.Euler(0f, 0f, inclina) * Vector3.up * altura;
            for (int i = 0; i < 7; i++)
            {
                var f = Primitiva(c, PrimitiveType.Cube, "Folha", topo, new Vector3(0.5f, 0.06f, 3.4f), folha);
                f.transform.rotation = Quaternion.Euler(25f, i * 360f / 7f, 0f);
                f.transform.position = topo + f.transform.forward * 1.5f - Vector3.up * 0.5f;
            }
        }

        static void Barraca(Transform raiz, Vector3 base_, Material lona, Material mastro)
        {
            var b = new GameObject("Barraca").transform;
            b.SetParent(raiz, false);
            Primitiva(b, PrimitiveType.Cylinder, "Mastro", base_ + Vector3.up * 1.2f, new Vector3(0.06f, 1.2f, 0.06f), mastro);
            Primitiva(b, PrimitiveType.Cylinder, "Guarda-sol", base_ + Vector3.up * 2.35f, new Vector3(2.6f, 0.12f, 2.6f), lona);
            Primitiva(b, PrimitiveType.Cube, "Cadeira", base_ + new Vector3(0.9f, 0.25f, -0.6f), new Vector3(0.5f, 0.5f, 0.6f), mastro);
        }

        static GameObject Cubo(Transform pai, string nome, Vector3 pos, Vector3 escala, Material mat) =>
            Primitiva(pai, PrimitiveType.Cube, nome, pos, escala, mat);

        static GameObject Primitiva(Transform pai, PrimitiveType tipo, string nome, Vector3 pos, Vector3 escala, Material mat)
        {
            var go = GameObject.CreatePrimitive(tipo);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(pai, false);
            go.transform.position = pos;
            go.transform.localScale = escala;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = escala.magnitude > 60f ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            go.isStatic = true;
            return go;
        }

        static Material Mat(string nome, Color cor, float brilho)
        {
            string caminho = $"{Pasta}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (!m)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.color = cor;
            m.SetFloat("_Glossiness", brilho);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
