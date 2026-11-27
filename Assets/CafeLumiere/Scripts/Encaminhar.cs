using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Repassa a interação para outro objeto (ex.: a tela da TV liga a TV).</summary>
    public class Encaminhar : Interagivel
    {
        public Interagivel alvo;
        public override string Texto(Interacao quem) { return alvo != null ? alvo.Texto(quem) : null; }
        public override void Interagir(Interacao quem) { if (alvo != null) alvo.Interagir(quem); }
    }
}
