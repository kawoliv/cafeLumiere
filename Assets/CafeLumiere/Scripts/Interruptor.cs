using UnityEngine;

namespace CafeLumiere
{
    /// <summary>Interruptor da parede: liga/desliga as luzes internas.</summary>
    public class Interruptor : Interagivel
    {
        AudioClip clique;

        void Start() { clique = SonsProcedurais.Clique(); }

        public override string Texto(Interacao quem)
        {
            bool ligadas = Ambiente.I == null || Ambiente.I.LuzesLigadas;
            return ligadas ? "Apagar as luzes" : "Acender as luzes";
        }

        public override void Interagir(Interacao quem)
        {
            if (Ambiente.I != null) Ambiente.I.AlternarLuzes();
            quem.Tocar(clique, 0.8f);
        }
    }
}
