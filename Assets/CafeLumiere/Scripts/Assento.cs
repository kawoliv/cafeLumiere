using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Banqueta ou banco do booth onde o jogador pode sentar (E senta, Espaço levanta).</summary>
    public class Assento : Interagivel
    {
        public Vector3 posicaoOlhos;
        public Vector3 olharPara;
        public string textoSentar = "Sentar";

        public override string Texto(Interacao quem) { return quem.AssentoAtual == this ? "Levantar" : textoSentar; }

        public override void Interagir(Interacao quem)
        {
            if (quem.AssentoAtual == this) { Levantar(quem); return; }
            if (quem.AssentoAtual != null) quem.AssentoAtual.Levantar(quem);
            quem.jogador.Sentar(posicaoOlhos, olharPara);
            quem.AssentoAtual = this;
        }

        public void Levantar(Interacao quem)
        {
            quem.jogador.Levantar();
            quem.AssentoAtual = null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(posicaoOlhos, 0.06f);
            Gizmos.DrawLine(posicaoOlhos, olharPara);
        }
    }
}
