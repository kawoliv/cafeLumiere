using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Banqueta ou banco do booth onde o jogador pode sentar (E senta, Espaço levanta).</summary>
    public class Assento : Interagivel
    {
        public Vector3 posicaoOlhos;
        public Vector3 olharPara;
        public string textoSentar = "Sentar";

        void Start()
        {
            var r = GetComponentInChildren<Renderer>();
            if (r == null) return;
            var b = r.bounds;
            if (Vector3.Distance(posicaoOlhos, b.center) <= 1.2f) return;

            // Recalcula automaticamente caso o assento tenha sido duplicado sem atualizar coordenadas absolutas
            posicaoOlhos = new Vector3(b.center.x, b.min.y + 1.28f, b.center.z);
            Vector3 melhorAlvo = b.center + transform.forward;
            float melhorDist = float.MaxValue;
            foreach (var obj in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!obj.name.StartsWith("Mesa_Booth_", System.StringComparison.Ordinal)) continue;
                float d = (obj.bounds.center - b.center).sqrMagnitude;
                if (d < melhorDist) { melhorDist = d; melhorAlvo = obj.bounds.center; }
            }
            olharPara = new Vector3(melhorAlvo.x, b.min.y + 0.95f, melhorAlvo.z);
        }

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
