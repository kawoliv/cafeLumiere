using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Base de tudo que reage à tecla E.</summary>
    public abstract class Interagivel : MonoBehaviour
    {
        /// <summary>Texto mostrado na tela quando o jogador mira no objeto (ex.: "Abrir porta").</summary>
        public abstract string Texto(Interacao quem);
        public abstract void Interagir(Interacao quem);
    }
}
