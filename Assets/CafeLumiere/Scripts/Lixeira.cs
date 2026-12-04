using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Lata de lixo: com a xícara vazia na mão, o jogador mira na lixeira e aperta E;
    /// a xícara voa em arco até a boca da lixeira e cai dentro, com som de lata.
    /// Se ainda tiver café, avisa para terminar de beber antes.
    /// </summary>
    public class Lixeira : Interagivel
    {
        [Tooltip("Altura da boca acima do topo do objeto (use negativo se a boca for mais baixa que a tampa).")]
        public float ajusteBoca = 0f;

        public int XicarasRecebidas { get; private set; }

        AudioClip somLata;

        void Start()
        {
            somLata = SonsProcedurais.Lata();
        }

        public override string Texto(Interacao quem)
        {
            if (quem == null || quem.XicaraNaMao == null) return null;   // sem xícara na mão a lixeira não chama atenção
            return "Jogar a xícara no lixo";
        }

        public override void Interagir(Interacao quem)
        {
            if (quem == null || quem.XicaraNaMao == null || quem.Bebendo) return;
            if (quem.XicaraNaMao.GolesRestantes > 0)
            {
                HUD.Mensagem("Ainda tem café na xícara! Termine de beber antes de jogar fora.", 2.5f);
                return;
            }
            quem.DescartarXicara(this);
        }

        /// <summary>Centro da boca da lixeira (topo dos limites visuais), em coordenadas do mundo.</summary>
        public Vector3 Boca()
        {
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return transform.position + Vector3.up * (0.5f + ajusteBoca);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return new Vector3(b.center.x, b.max.y + ajusteBoca, b.center.z);
        }

        /// <summary>Chamado quando a xícara termina de cair dentro.</summary>
        public void AoReceber()
        {
            XicarasRecebidas++;
            if (somLata == null) somLata = SonsProcedurais.Lata();
            AudioSource.PlayClipAtPoint(somLata, Boca(), 0.8f);
            HUD.Mensagem(XicarasRecebidas == 1
                ? "Xícara no lixo! Obrigado por deixar o café arrumado."
                : "Mais uma no lixo! (" + XicarasRecebidas + " xícaras)", 2.5f);
        }
    }
}
