using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PeNaAreia.UI
{
    /// <summary>
    /// Pilha de telas do menu + desenho em UI Toolkit.
    /// Abrir tela = Push, voltar = Pop (B / Esc). Quem chama Tick todo quadro é o GameFlow.
    /// </summary>
    public sealed class MenuRouter
    {
        static readonly Color Accent = new Color(1f, 0.69f, 0.2f);
        static readonly Color PanelColor = new Color(0.08f, 0.1f, 0.16f, 0.88f);
        static readonly Color RowColor = new Color(1f, 1f, 1f, 0.07f);
        static readonly Color TextColor = new Color(0.97f, 0.95f, 0.9f);
        static readonly Color MutedColor = new Color(0.97f, 0.95f, 0.9f, 0.62f);
        static readonly Color DarkText = new Color(0.1f, 0.09f, 0.12f);

        readonly VisualElement host;
        readonly List<MenuScreen> stack = new List<MenuScreen>();
        bool dirty;
        bool renderedPad;

        public MenuRouter(VisualElement host)
        {
            this.host = host;
            // O elemento raiz do painel precisa ocupar a tela inteira, senão o menu encolhe para o canto.
            host.pickingMode = PickingMode.Ignore;
            host.style.position = Position.Absolute;
            host.style.left = 0;
            host.style.top = 0;
            host.style.right = 0;
            host.style.bottom = 0;
        }

        public bool HasScreens => stack.Count > 0;
        public MenuScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

        public void Push(MenuScreen screen)
        {
            screen.Router = this;
            screen.Prepare();
            stack.Add(screen);
            dirty = true;
        }

        public void Pop()
        {
            if (stack.Count == 0) return;
            stack.RemoveAt(stack.Count - 1);
            dirty = true;
        }

        public void Clear()
        {
            stack.Clear();
            dirty = true;
        }

        public void Invalidate() => dirty = true;

        /// <summary>Redesenha se algo mudou, sem processar a entrada (usado logo depois de abrir uma tela).</summary>
        public void Draw(MenuInput input)
        {
            if (dirty || renderedPad != input.UsingGamepad) Render(input.UsingGamepad);
        }

        /// <summary>Processa a entrada deste quadro na tela do topo e redesenha se algo mudou.</summary>
        public void Tick(MenuInput input)
        {
            MenuScreen top = Top;
            if (top != null)
            {
                MenuPage page = top.Page;

                if (top.Pages.Count > 1 && (input.TabPrevPressed || input.TabNextPressed))
                {
                    int n = top.Pages.Count;
                    top.PageIndex = ((top.PageIndex + (input.TabNextPressed ? 1 : -1)) % n + n) % n;
                    top.Page.EnsureSelection();
                    dirty = true;
                    page = top.Page;
                }

                if (input.MoveY != 0)
                {
                    page.Move(-input.MoveY);
                    dirty = true;
                }
                else if (input.MoveX != 0 && page.Current != null && page.Current.Adjustable)
                {
                    page.Current.Adjust(input.MoveX);
                    dirty = true;
                }

                if (input.SubmitPressed && page.Current != null)
                {
                    page.Current.Submit();
                    dirty = true;
                }

                if (Top == top && input.PausePressed) top.OnPause();
                if (Top == top && input.CancelPressed) top.OnCancel();
            }

            if (dirty || renderedPad != input.UsingGamepad) Render(input.UsingGamepad);
        }

        // ---------- Desenho ----------

        void Render(bool gamepad)
        {
            dirty = false;
            renderedPad = gamepad;
            host.Clear();

            MenuScreen screen = Top;
            if (screen == null) return;

            var overlay = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(overlay);
            overlay.style.flexDirection = FlexDirection.Row;
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = screen.AlignLeft ? Justify.FlexStart : Justify.Center;
            overlay.style.paddingLeft = screen.AlignLeft ? 140 : 0;
            overlay.style.backgroundColor = screen.DimBackground ? new Color(0f, 0f, 0f, 0.55f) : new Color(0f, 0f, 0f, 0f);
            host.Add(overlay);

            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.style.width = screen.PanelWidth;
            panel.style.flexShrink = 0;
            panel.style.backgroundColor = PanelColor;
            Radius(panel, 28);
            panel.style.paddingTop = panel.style.paddingBottom = 36;
            panel.style.paddingLeft = panel.style.paddingRight = 44;
            overlay.Add(panel);

            panel.Add(MakeLabel(screen.Title, screen.AlignLeft ? 64 : 48, TextColor, true));
            if (!string.IsNullOrEmpty(screen.Subtitle))
            {
                Label sub = MakeLabel(screen.Subtitle, 24, MutedColor, false);
                sub.style.marginTop = 4;
                sub.style.whiteSpace = WhiteSpace.Normal;
                panel.Add(sub);
            }

            if (screen.Pages.Count > 1) panel.Add(MakeTabs(screen, gamepad));

            MenuPage page = screen.Page;
            var rows = new VisualElement { pickingMode = PickingMode.Ignore };
            rows.style.marginTop = 24;
            panel.Add(rows);
            for (int i = 0; i < page.Rows.Count; i++) rows.Add(MakeRow(page.Rows[i], i == page.Selected));

            MenuRow current = page.Current;
            if (current != null && !string.IsNullOrEmpty(current.Hint))
            {
                Label hint = MakeLabel(current.Hint, 22, Accent, false);
                hint.style.marginTop = 14;
                hint.style.whiteSpace = WhiteSpace.Normal;
                panel.Add(hint);
            }

            Label footer = MakeLabel(HintLine(screen, gamepad), 20, MutedColor, false);
            footer.style.marginTop = 22;
            footer.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(footer);
        }

        static string HintLine(MenuScreen screen, bool gamepad)
        {
            string tabs = screen.Pages.Count > 1 ? (gamepad ? "   ·   LB/RB: trocar aba" : "   ·   Q/E: trocar aba") : "";
            return gamepad
                ? "Direcional: escolher   ·   A: confirmar   ·   B: voltar" + tabs
                : "Setas/WASD: escolher   ·   Enter: confirmar   ·   Esc: voltar" + tabs;
        }

        static VisualElement MakeTabs(MenuScreen screen, bool gamepad)
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.marginTop = 20;
            for (int i = 0; i < screen.Pages.Count; i++)
            {
                bool on = i == screen.PageIndex;
                Label tab = MakeLabel(screen.Pages[i].Name, 26, on ? Accent : MutedColor, on);
                tab.style.marginRight = 32;
                tab.style.paddingBottom = 6;
                tab.style.borderBottomWidth = 4;
                tab.style.borderBottomColor = on ? Accent : new Color(0f, 0f, 0f, 0f);
                bar.Add(tab);
            }
            return bar;
        }

        static VisualElement MakeRow(MenuRow row, bool selected)
        {
            var el = new VisualElement { pickingMode = PickingMode.Ignore };
            el.style.flexDirection = FlexDirection.Row;
            el.style.alignItems = Align.Center;
            el.style.justifyContent = Justify.SpaceBetween;
            el.style.height = row.Type == MenuRow.Kind.Info ? 52 : 64;
            el.style.marginBottom = 8;
            el.style.flexShrink = 0;
            el.style.paddingLeft = el.style.paddingRight = 24;
            Radius(el, 16);
            bool info = row.Type == MenuRow.Kind.Info;
            el.style.backgroundColor = selected ? Accent : info ? new Color(0f, 0f, 0f, 0f) : RowColor;
            if (!row.Enabled) el.style.opacity = selected ? 0.75f : 0.45f;

            Color ink = selected ? DarkText : TextColor;
            Label label = MakeLabel(row.Label, 30, info ? MutedColor : ink, selected);
            el.Add(label);

            string value = row.ValueText();
            if (!string.IsNullOrEmpty(value))
            {
                if (selected && row.Adjustable) value = "<  " + value + "  >";
                Label v = MakeLabel(value, 28, info ? TextColor : ink, false);
                v.style.unityTextAlign = TextAnchor.MiddleRight;
                el.Add(v);
            }
            return el;
        }

        static Label MakeLabel(string text, int size, Color color, bool bold)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = color;
            label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            return label;
        }

        static void Stretch(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0;
            e.style.top = 0;
            e.style.right = 0;
            e.style.bottom = 0;
        }

        static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        }
    }
}
