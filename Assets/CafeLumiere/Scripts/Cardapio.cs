using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Lousa/cavalete do cardápio: abre um painel na tela com os itens.</summary>
    public class Cardapio : Interagivel
    {
        public string textoAcao = "Ler cardápio";
        public string titulo = "Café Lumière — Cardápio";
        [TextArea(6, 16)]
        public string texto =
            "BLEND DA CASA ........................ R$ 9,00\n" +
            "ESPRESSO ................................. R$ 7,00\n" +
            "CAFÉ COADO (sifão) .................. R$ 12,00\n" +
            "CAFÉ AU LAIT ........................... R$ 11,00\n" +
            "CURRY DA CASA ....................... R$ 28,00\n" +
            "TORTA DO DIA ........................... R$ 14,00\n" +
            "CROISSANT ............................... R$ 10,00\n\n" +
            "Aberto todos os dias, das 8h às 22h.";

        bool aberto;
        int frameAbriu;
        Interacao quem;

        public override string Texto(Interacao q) { return textoAcao; }

        public override void Interagir(Interacao q)
        {
            aberto = true;
            frameAbriu = Time.frameCount;
            quem = q;
            q.jogador.Bloqueado = true;
            if (HUD.I != null) HUD.I.AbrirPainel(titulo, texto);
        }

        void LateUpdate()
        {
            if (!aberto || Time.frameCount <= frameAbriu) return;
            if (Inp.Interagir() || Inp.Sair() || Inp.Pular())
            {
                aberto = false;
                quem.jogador.Bloqueado = false;
                if (HUD.I != null) HUD.I.FecharPainel();
                ControladorJogador.TravarCursor(true);
            }
        }
    }
}
