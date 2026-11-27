using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Máquina de bebidas da ruela: "vende" uma bebida aleatória.</summary>
    public class MaquinaBebidas : Interagivel
    {
        public string[] bebidas = { "um chá gelado", "um café em lata", "uma água com gás", "um suco de laranja", "um refrigerante de uva" };
        AudioClip som;

        void Start() { som = SonsProcedurais.Lata(); }

        public override string Texto(Interacao quem) { return "Comprar uma bebida"; }

        public override void Interagir(Interacao quem)
        {
            AudioSource.PlayClipAtPoint(som, transform.position, 0.9f);
            HUD.Mensagem("Você comprou " + bebidas[Random.Range(0, bebidas.Length)] + ".", 2.5f);
        }
    }
}
