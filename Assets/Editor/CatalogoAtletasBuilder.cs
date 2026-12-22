using System.Collections.Generic;
using System.IO;
using PeNaAreia.Core;
using PeNaAreia.Visual;
using UnityEditor;
using UnityEngine;

namespace PeNaAreia.EditorTools
{
    /// <summary>
    /// Cria ou atualiza o catálogo de atletas a partir dos FBX em Assets/Art/Characters.
    /// Mantém raridade e desbloqueio já editados à mão; itens novos entram com regras padrão.
    /// </summary>
    public static class CatalogoAtletasBuilder
    {
        public const string Caminho = "Assets/Art/Characters/CatalogoAtletas.asset";

        // IDs fixos: não mudar depois de publicado, porque vão no save e no online.
        static readonly (string nome, ushort id, Raridade raridade, TipoDesbloqueio tipo, int nivel)[] Cabelos =
        {
            ("Short02", 1, Raridade.Comum, TipoDesbloqueio.Inicial, 0),
            ("Ponytail01", 2, Raridade.Comum, TipoDesbloqueio.Inicial, 0),
            ("Short04", 3, Raridade.Comum, TipoDesbloqueio.Inicial, 0),
            ("Bob02", 4, Raridade.Comum, TipoDesbloqueio.Inicial, 0),
            ("Short01", 5, Raridade.Incomum, TipoDesbloqueio.Nivel, 3),
            ("Braid01", 6, Raridade.Incomum, TipoDesbloqueio.Nivel, 3),
            ("Afro01", 7, Raridade.Raro, TipoDesbloqueio.Nivel, 6),
            ("Dreads", IdDreads, Raridade.Raro, TipoDesbloqueio.Inicial, 0),
            ("Coque", IdCoque, Raridade.Raro, TipoDesbloqueio.Inicial, 0),
        };

        /// <summary>Atletas prontos, feitos pelo gerador de Tools/Gerador3D: Dreads (masculino) e Coque (feminino).</summary>
        public const ushort IdDreads = 8, IdCoque = 9;

        [MenuItem("Pé na Areia/Atualizar catálogo de atletas")]
        public static CatalogoAtletas Atualizar()
        {
            var catalogo = AssetDatabase.LoadAssetAtPath<CatalogoAtletas>(Caminho);
            if (!catalogo)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Caminho));
                catalogo = ScriptableObject.CreateInstance<CatalogoAtletas>();
                AssetDatabase.CreateAsset(catalogo, Caminho);
            }

            catalogo.corpos = new List<CatalogoAtletas.Corpo>
            {
                new CatalogoAtletas.Corpo { tipo = CorpoBase.Masculino, modelo = Modelo("Base/Atleta_M") },
                new CatalogoAtletas.Corpo { tipo = CorpoBase.Feminino, modelo = Modelo("Base/Atleta_F") },
            };

            catalogo.shaderUniforme = Shader.Find("Hidden/PeNaAreia/PintarUniforme");

            foreach (var c in Cabelos)
            {
                CatalogoAtletas.Cabelo item = catalogo.BuscarCabelo(c.id);
                if (item == null)
                {
                    item = new CatalogoAtletas.Cabelo
                    {
                        regra = new RegraCosmetico { id = c.id, slot = SlotCosmetico.Cabelo, raridade = c.raridade, desbloqueio = c.tipo, nivel = c.nivel },
                    };
                    catalogo.cabelos.Add(item);
                }
                item.nome = c.nome;
                item.modeloMasculino = Modelo($"Hair/Cabelo_M_{c.nome}");
                item.modeloFeminino = Modelo($"Hair/Cabelo_F_{c.nome}");
                item.atletaMasculino = c.id == IdDreads ? Modelo("Base/Piloto_M") : null;
                item.mascarasMasculino = c.id == IdDreads ? Mascaras("Piloto_M") : null;
                item.atletaFeminino = c.id == IdCoque ? Modelo("Base/Piloto_F") : null;
                item.mascarasFeminino = c.id == IdCoque ? Mascaras("Piloto_F") : null;
            }

            EditorUtility.SetDirty(catalogo);
            AssetDatabase.SaveAssets();
            return catalogo;
        }

        static Texture2D[] Mascaras(string atleta) => new[]
        {
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Characters/Base/{atleta}.fbm/Corpo_mascara.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Characters/Base/{atleta}.fbm/Cabeca_mascara.png"),
        };

        static GameObject Modelo(string relativo) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Characters/{relativo}.fbx");
    }
}
