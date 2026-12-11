using UnityEngine;

namespace PeNaAreia.Gameplay
{
    /// <summary>
    /// Desenho do HUD legível em cima da areia e do céu claros:
    /// texto com sombra e faixa escura semitransparente atrás das dicas.
    /// </summary>
    public static class HudDraw
    {
        static readonly Color Shadow = new Color(0f, 0f, 0f, 0.85f);
        static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.6f);

        /// <summary>Texto branco com contorno escuro (lê bem em qualquer fundo).</summary>
        public static void Label(Rect rect, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return;
            Color old = GUI.color;
            GUI.color = Shadow;
            for (int dx = -2; dx <= 2; dx += 2)
                for (int dy = -2; dy <= 2; dy += 2)
                    if (dx != 0 || dy != 0) GUI.Label(new Rect(rect.x + dx, rect.y + dy, rect.width, rect.height), text, style);
            GUI.color = old;
            GUI.Label(rect, text, style);
        }

        /// <summary>Faixa escura semitransparente.</summary>
        public static void Panel(Rect rect)
        {
            Color old = GUI.color;
            GUI.color = PanelColor;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Linha de dicas de controle no rodapé, com fundo escuro e fonte maior.</summary>
        public static void Hints(string text, GUIStyle style)
        {
            float h = style.fontSize + 18f;
            var rect = new Rect(0f, Screen.height - h, Screen.width, h);
            Panel(rect);
            GUI.Label(new Rect(12f, rect.y, Screen.width - 24f, h), text, style);
        }

        public static GUIStyle HintStyle() => new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            wordWrap = true,
            normal = { textColor = Color.white },
        };
    }
}
