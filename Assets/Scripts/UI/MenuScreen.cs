using System.Collections.Generic;

namespace PeNaAreia.UI
{
    /// <summary>Uma tela de menu. Tem uma ou mais páginas (abas, trocadas com Q/E ou LB/RB).</summary>
    public abstract class MenuScreen
    {
        public MenuRouter Router { get; internal set; }
        public readonly List<MenuPage> Pages = new List<MenuPage>();
        public int PageIndex;

        public abstract string Title { get; }
        public virtual string Subtitle => null;
        /// <summary>Menu principal: painel encostado à esquerda. As outras telas ficam no centro.</summary>
        public virtual bool AlignLeft => false;
        /// <summary>Escurece o fundo (pausa, fim de partida). No menu principal a arena aparece limpa.</summary>
        public virtual bool DimBackground => true;
        public virtual float PanelWidth => 760f;

        public MenuPage Page => Pages[PageIndex];

        /// <summary>Monte as páginas aqui.</summary>
        protected abstract void Build();

        internal void Prepare()
        {
            Pages.Clear();
            Build();
            foreach (MenuPage p in Pages) p.EnsureSelection();
        }

        /// <summary>Botão Voltar (B / Esc). Padrão: fecha esta tela.</summary>
        public virtual void OnCancel() => Router.Pop();
        /// <summary>Botão de pausa (Start / Esc) com esta tela no topo.</summary>
        public virtual void OnPause() { }

        protected MenuPage AddPage(string name = "")
        {
            var page = new MenuPage(name);
            Pages.Add(page);
            return page;
        }

        protected MenuPage SinglePage() => AddPage();
    }
}
