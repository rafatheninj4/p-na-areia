using System;
using System.Collections.Generic;
using PeNaAreia.Core;
using UnityEngine;

namespace PeNaAreia.Visual
{
    /// <summary>
    /// Catálogo dos modelos e cosméticos dos atletas. Gerado pelo menu "Pé na Areia → Atualizar catálogo de atletas"
    /// a partir de Assets/Art/Characters, e pode ser editado à mão (raridade, desbloqueio, nome).
    /// </summary>
    [CreateAssetMenu(menuName = "Pé na Areia/Catálogo de atletas", fileName = "CatalogoAtletas")]
    public class CatalogoAtletas : ScriptableObject
    {
        [Serializable]
        public class Corpo
        {
            public CorpoBase tipo;
            public GameObject modelo;
        }

        [Serializable]
        public class Cabelo
        {
            public string nome;
            public RegraCosmetico regra;
            [Tooltip("Um modelo por corpo base, porque o cabelo é ajustado à cabeça de cada corpo")]
            public GameObject modeloMasculino;
            public GameObject modeloFeminino;
            [Tooltip("Atleta pronto que já vem com este cabelo esculpido (corpo, roupa e cabelo numa peça só). Vale no lugar do corpo base")]
            public GameObject atletaMasculino;
            public GameObject atletaFeminino;
            [Tooltip("Uma máscara por material do atleta pronto (Corpo_mascara, Cabeca_mascara): vermelho = cor da dupla, verde = detalhe, azul = pele")]
            public Texture2D[] mascarasMasculino;
            public Texture2D[] mascarasFeminino;

            public GameObject Para(CorpoBase corpo) => corpo == CorpoBase.Feminino ? modeloFeminino : modeloMasculino;
            public Texture2D[] Mascaras(CorpoBase corpo) => corpo == CorpoBase.Feminino ? mascarasFeminino : mascarasMasculino;
            public GameObject AtletaPronto(CorpoBase corpo) => corpo == CorpoBase.Feminino ? atletaFeminino : atletaMasculino;
        }

        [Tooltip("Pinta o uniforme dos atletas prontos com a cor da dupla")]
        public Shader shaderUniforme;
        public List<Corpo> corpos = new List<Corpo>();
        public List<Cabelo> cabelos = new List<Cabelo>();

        public GameObject ModeloDoCorpo(CorpoBase tipo)
        {
            foreach (Corpo c in corpos) if (c.tipo == tipo && c.modelo) return c.modelo;
            foreach (Corpo c in corpos) if (c.modelo) return c.modelo;
            return null;
        }

        public Cabelo BuscarCabelo(ushort id)
        {
            foreach (Cabelo c in cabelos) if (c.regra.id == id) return c;
            return null;
        }

        public IEnumerable<RegraCosmetico> Regras()
        {
            foreach (Cabelo c in cabelos) yield return c.regra;
        }
    }
}
