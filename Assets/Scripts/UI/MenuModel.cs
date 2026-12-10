using System;
using System.Collections.Generic;

namespace PeNaAreia.UI
{
    /// <summary>Uma linha de menu: botão, escolha de opções, barra de valor, liga/desliga ou só informação.</summary>
    public sealed class MenuRow
    {
        public enum Kind { Button, Choice, Slider, Toggle, Info }

        public Kind Type { get; private set; }
        public string Label { get; private set; }
        /// <summary>Explicação mostrada no rodapé quando a linha está selecionada.</summary>
        public string Hint;
        /// <summary>Linha desligada aparece apagada e não faz nada ao confirmar (ex.: "em breve").</summary>
        public bool Enabled = true;

        Action onSubmit;
        string[] options;
        Func<int> getIndex;
        Action<int> setIndex;
        Func<float> getValue;
        Action<float> setValue;
        float step;
        Func<bool> getBool;
        Action<bool> setBool;
        string infoValue;

        /// <summary>Dá para parar o cursor nesta linha.</summary>
        public bool Selectable => Type != Kind.Info;
        public bool Adjustable => Enabled && (Type == Kind.Choice || Type == Kind.Slider || Type == Kind.Toggle);

        public static MenuRow Button(string label, Action onSubmit, string hint = null) =>
            new MenuRow { Type = Kind.Button, Label = label, onSubmit = onSubmit, Hint = hint };

        public static MenuRow Disabled(string label, string hint) =>
            new MenuRow { Type = Kind.Button, Label = label, Enabled = false, Hint = hint };

        public static MenuRow Choice(string label, string[] options, Func<int> get, Action<int> set, string hint = null) =>
            new MenuRow { Type = Kind.Choice, Label = label, options = options, getIndex = get, setIndex = set, Hint = hint };

        public static MenuRow Slider(string label, Func<float> get, Action<float> set, float step = 0.1f, string hint = null) =>
            new MenuRow { Type = Kind.Slider, Label = label, getValue = get, setValue = set, step = step, Hint = hint };

        public static MenuRow Toggle(string label, Func<bool> get, Action<bool> set, string hint = null) =>
            new MenuRow { Type = Kind.Toggle, Label = label, getBool = get, setBool = set, Hint = hint };

        public static MenuRow Info(string label, string value) =>
            new MenuRow { Type = Kind.Info, Label = label, infoValue = value };

        /// <summary>Texto à direita da linha.</summary>
        public string ValueText()
        {
            switch (Type)
            {
                case Kind.Choice: return options[Clamp(getIndex(), options.Length)];
                case Kind.Slider: return $"{(int)Math.Round(getValue() * 100f)}%";
                case Kind.Toggle: return getBool() ? "Ligado" : "Desligado";
                case Kind.Info: return infoValue;
                default: return "";
            }
        }

        /// <summary>Esquerda/direita: troca a opção, mexe na barra ou liga/desliga.</summary>
        public void Adjust(int direction)
        {
            if (!Adjustable || direction == 0) return;
            switch (Type)
            {
                case Kind.Choice:
                    int n = options.Length;
                    setIndex(((getIndex() + direction) % n + n) % n);
                    break;
                case Kind.Slider:
                    setValue(Math.Max(0f, Math.Min(1f, (float)Math.Round((getValue() + direction * step) / step) * step)));
                    break;
                case Kind.Toggle:
                    setBool(!getBool());
                    break;
            }
        }

        /// <summary>Confirmar: executa o botão ou avança a opção.</summary>
        public void Submit()
        {
            if (!Enabled) return;
            if (Type == Kind.Button) onSubmit?.Invoke();
            else Adjust(1);
        }

        static int Clamp(int i, int n) => i < 0 ? 0 : i >= n ? n - 1 : i;
    }

    /// <summary>Uma aba (ou a única página) de uma tela: lista de linhas e a linha selecionada.</summary>
    public sealed class MenuPage
    {
        public string Name;
        public readonly List<MenuRow> Rows = new List<MenuRow>();
        public int Selected = -1;

        public MenuPage(string name = "") { Name = name; }

        public MenuRow Current => Selected >= 0 && Selected < Rows.Count ? Rows[Selected] : null;

        /// <summary>Garante que o cursor está numa linha onde dá para parar.</summary>
        public void EnsureSelection()
        {
            if (Selected >= 0 && Selected < Rows.Count && Rows[Selected].Selectable) return;
            Selected = -1;
            for (int i = 0; i < Rows.Count; i++)
            {
                if (!Rows[i].Selectable) continue;
                Selected = i;
                return;
            }
        }

        /// <summary>Move o cursor (+1 para baixo, -1 para cima), pulando linhas que são só informação.</summary>
        public void Move(int direction)
        {
            EnsureSelection();
            if (Selected < 0 || direction == 0) return;
            int n = Rows.Count;
            int i = Selected;
            for (int step = 0; step < n; step++)
            {
                i = ((i + direction) % n + n) % n;
                if (!Rows[i].Selectable) continue;
                Selected = i;
                return;
            }
        }
    }
}
