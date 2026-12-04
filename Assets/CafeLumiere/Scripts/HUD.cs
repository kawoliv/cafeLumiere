using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Interface na tela (feita com OnGUI para não depender de nenhum pacote):
    /// mira, "[E] ação", mensagens, painel do cardápio, ajuda de controles e título de abertura.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD I;
        public Interacao interacao;
        public string tituloAbertura = "Café Lumière";
        public string subtituloAbertura = "Projeto A3 — Computação Gráfica e Realidade Virtual";

        string mensagem;
        float mensagemAte;
        bool painelAberto;
        string painelTitulo, painelTexto;
        bool mostrarAjuda = true;
        bool depurar;
        float ajudaAte, inicio;

        GUIStyle sCentro, sAjuda, sTitulo, sSub, sPainelTitulo, sPainelTexto;
        int alturaUsada = -1;

        void Awake()
        {
            I = this;
            inicio = Time.time;
            ajudaAte = Time.time + 12f;
        }

        public static void Mensagem(string texto, float duracao = 3f)
        {
            if (I == null) return;
            I.mensagem = texto;
            I.mensagemAte = Time.time + duracao;
        }

        public void AbrirPainel(string titulo, string texto)
        {
            painelTitulo = titulo;
            painelTexto = texto;
            painelAberto = true;
        }

        public void FecharPainel() { painelAberto = false; }

        void Update()
        {
            if (Inp.Depurar()) depurar = !depurar;
            if (Inp.Ajuda())
            {
                mostrarAjuda = !(mostrarAjuda && Time.time < ajudaAte);
                ajudaAte = float.MaxValue;
            }
        }

        void Estilos()
        {
            if (alturaUsada == Screen.height && sCentro != null) return;
            alturaUsada = Screen.height;
            float s = Screen.height / 1080f;
            sCentro = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(26 * s), fontStyle = FontStyle.Bold };
            sAjuda = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft, fontSize = Mathf.RoundToInt(19 * s), richText = true };
            sTitulo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(78 * s), fontStyle = FontStyle.Bold };
            sSub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(24 * s) };
            sPainelTitulo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.RoundToInt(38 * s), fontStyle = FontStyle.Bold };
            sPainelTexto = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontSize = Mathf.RoundToInt(25 * s), wordWrap = true };
        }

        static void ComSombra(Rect r, string t, GUIStyle st, Color cor)
        {
            var antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, cor.a * 0.75f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st);
            GUI.color = cor;
            GUI.Label(r, t, st);
            GUI.color = antes;
        }

        static void Caixa(Rect r, Color cor)
        {
            var antes = GUI.color;
            GUI.color = cor;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = antes;
        }

        void OnGUI()
        {
            Estilos();
            float s = Screen.height / 1080f;
            float w = Screen.width, h = Screen.height;
            Color creme = new Color(1f, 0.95f, 0.85f, 1f);

            // título de abertura (some em ~5 s)
            float ta = Time.time - inicio;
            if (ta < 5.5f)
            {
                float a = Mathf.Clamp01(ta < 1f ? ta : (5.5f - ta) / 1.5f);
                Caixa(new Rect(0, 0, w, h), new Color(0.05f, 0.03f, 0.02f, a * 0.55f));
                ComSombra(new Rect(0, h * 0.36f, w, 110 * s), tituloAbertura, sTitulo, new Color(1f, 0.85f, 0.55f, a));
                ComSombra(new Rect(0, h * 0.36f + 110 * s, w, 40 * s), subtituloAbertura, sSub, new Color(1f, 1f, 1f, a));
            }

            if (painelAberto)
            {
                float pw = Mathf.Min(760 * s, w * 0.9f), ph = 620 * s;
                var r = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
                Caixa(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.45f));
                Caixa(r, new Color(0.11f, 0.17f, 0.14f, 0.97f));
                Caixa(new Rect(r.x + 10 * s, r.y + 10 * s, r.width - 20 * s, 2 * s), new Color(0.9f, 0.8f, 0.6f, 0.8f));
                ComSombra(new Rect(r.x, r.y + 28 * s, r.width, 50 * s), painelTitulo, sPainelTitulo, creme);
                ComSombra(new Rect(r.x + 50 * s, r.y + 110 * s, r.width - 100 * s, r.height - 170 * s), painelTexto, sPainelTexto, creme);
                ComSombra(new Rect(r.x, r.yMax - 55 * s, r.width, 40 * s), "[E] fechar", sCentro, new Color(1f, 1f, 1f, 0.7f));
                return;
            }

            // mira
            float d = 6f * s;
            Caixa(new Rect(w / 2f - d / 2f, h / 2f - d / 2f, d, d), new Color(1f, 1f, 1f, 0.8f));

            string acao = interacao != null ? interacao.TextoAtual() : null;
            if (!string.IsNullOrEmpty(acao))
                ComSombra(new Rect(0, h * 0.55f, w, 40 * s), "[E]  " + acao, sCentro, creme);
            if (interacao != null && interacao.AssentoAtual != null)
                ComSombra(new Rect(0, h * 0.55f + 40 * s, w, 34 * s), "[Espaço]  levantar", sCentro, new Color(1f, 1f, 1f, 0.6f));

            if (interacao != null && interacao.XicaraNaMao != null)
            {
                var x = interacao.XicaraNaMao;
                float baseY = h * 0.64f;
                string txtBeber = x.GolesRestantes > 0
                    ? "[F / Clique Esq]  Beber café (" + x.GolesRestantes + "/" + x.golesMaximos + ")"
                    : "Xícara vazia — mire numa lixeira e aperte [E]";
                Color corBeber = x.GolesRestantes > 0 ? creme : new Color(1f, 1f, 1f, 0.55f);
                ComSombra(new Rect(0, baseY, w, 34 * s), txtBeber, sCentro, corBeber);
                Color corPousar = interacao.PodePousarCafe ? creme : new Color(1f, 1f, 1f, 0.45f);
                ComSombra(new Rect(0, baseY + 34 * s, w, 34 * s), "[Q / Clique Dir]  Pousar café", sCentro, corPousar);
            }

            if (depurar && interacao != null)
                ComSombra(new Rect(24 * s, 20 * s, w, 40 * s), "mira: " + interacao.UltimoAcerto + "   | alvo: " + (acao ?? "-"), sAjuda, new Color(0.6f, 1f, 0.6f, 1f));

            if (!string.IsNullOrEmpty(mensagem) && Time.time < mensagemAte)
                ComSombra(new Rect(0, h * 0.78f, w, 44 * s), mensagem, sCentro, new Color(1f, 0.88f, 0.6f, 1f));

            if (mostrarAjuda && Time.time < ajudaAte)
            {
                string txt = "<b>WASD</b> andar   <b>Shift</b> correr   <b>Espaço</b> pular   <b>Mouse</b> olhar\n" +
                             "<b>E</b> interagir   <b>N</b> dia/noite   <b>R</b> chuva   <b>M</b> música   <b>H</b> esconder ajuda\n" +
                             "<b>F2</b> FPS   <b>Esc</b> soltar o mouse  (clique para voltar)";
                ComSombra(new Rect(24 * s, h - 120 * s, w, 100 * s), txt, sAjuda, new Color(1f, 1f, 1f, 0.9f));
            }
        }
    }
}
