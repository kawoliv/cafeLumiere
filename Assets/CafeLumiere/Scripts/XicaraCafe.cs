using UnityEngine;
using UnityEngine.Rendering;

namespace CafeLumiere
{
    /// <summary>
    /// Xícara de café interativa: pode ser pega no balcão/mesa (E),
    /// bebida em 3 goles (F / Clique Esq), pousada em superfícies planas (Q / Clique Dir)
    /// e, depois de vazia, jogada numa lixeira (mirar na lixeira + E).
    /// Exibe vapor enquanto cheia e limpa o interior visualmente quando esvazia.
    /// </summary>
    public class XicaraCafe : Interagivel
    {
        public int golesMaximos = 3;

        public int GolesRestantes { get; private set; }
        public bool SendoSegurada { get; private set; }

        Collider col;
        MeshRenderer mr;
        Vector3 escalaOriginal;
        int idxLiquido = -1, idxLouca = -1;
        Material matVazia;
        ParticleSystem vaporXicara;

        void Awake()
        {
            GolesRestantes = golesMaximos;
            col = GetComponent<Collider>();
            mr = GetComponentInChildren<MeshRenderer>();
            escalaOriginal = transform.localScale;
            MapearMateriais();
        }

        void OnDestroy()
        {
            if (matVazia != null) Destroy(matVazia);
        }

        void MapearMateriais()
        {
            if (mr == null) return;
            var mats = mr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (idxLiquido < 0 && mats[i].name.Contains("Cafe_Liquido")) idxLiquido = i;
                if (idxLouca < 0 && mats[i].name.Contains("Louca_Branca")) idxLouca = i;
            }
            if (idxLiquido < 0 && mats.Length > 1) idxLiquido = 1;
        }

        public void ConfigurarVapor(Material matVapor)
        {
            if (vaporXicara != null) return;

            var go = new GameObject("Vapor_Xicara");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.062f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.9f;
            main.startSpeed = 0.14f;
            main.startSize = 0.035f;
            main.startColor = new Color(1f, 1f, 1f, 0.28f);
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;

            var em = ps.emission;
            em.rateOverTime = 9f;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 10f;
            sh.radius = 0.025f;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.8f)));

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colLife.color = g;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (matVapor != null) pr.sharedMaterial = matVapor;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;

            vaporXicara = ps;
            AtualizarVapor();
        }

        void AtualizarVapor()
        {
            if (vaporXicara == null) return;
            if (GolesRestantes <= 0)
            {
                vaporXicara.Stop();
                return;
            }
            var em = vaporXicara.emission;
            em.rateOverTime = GolesRestantes * 3f;
            if (!vaporXicara.isPlaying) vaporXicara.Play();
        }

        public override string Texto(Interacao quem)
        {
            if (quem != null && quem.XicaraNaMao != null) return null;
            return GolesRestantes > 0 ? "Pegar café" : "Pegar xícara vazia";
        }

        public override void Interagir(Interacao quem)
        {
            if (quem == null || quem.XicaraNaMao != null) return;
            quem.PegarXicara(this);
        }

        public void AoPegar(Transform pontoMao)
        {
            SendoSegurada = true;
            if (col == null) col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            transform.SetParent(pontoMao, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = escalaOriginal;
        }

        public void AoPousar(Vector3 ponto, float yaw)
        {
            SendoSegurada = false;
            transform.SetParent(null, true);
            transform.position = ponto;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            transform.localScale = escalaOriginal;
            if (col == null) col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }

        /// <summary>Solta da mão sem colisor (vai ser arremessada na lixeira).</summary>
        public void AoDescartar()
        {
            SendoSegurada = false;
            transform.SetParent(null, true);
            if (col == null) col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            if (vaporXicara != null) vaporXicara.Stop();
        }

        public string ConsumirGole()
        {
            if (GolesRestantes <= 0) return "A xícara já está vazia.";
            GolesRestantes--;
            AtualizarVapor();

            if (GolesRestantes == 0)
            {
                AplicarVisualVazio();
                return "Último gole... café acabado! Jogue a xícara numa lixeira.";
            }

            return "Que café bom! (" + GolesRestantes + "/" + golesMaximos + ")";
        }

        void AplicarVisualVazio()
        {
            if (mr == null) return;
            var mats = mr.sharedMaterials;
            if (idxLiquido < 0 || idxLiquido >= mats.Length) return;

            Material baseMat = (idxLouca >= 0 && idxLouca < mats.Length && mats[idxLouca] != null)
                ? mats[idxLouca]
                : mats[idxLiquido];
            if (baseMat == null) return;

            if (matVazia == null)
            {
                matVazia = new Material(baseMat);
                Color corVazia = new Color(0.86f, 0.83f, 0.78f, 1f);
                if (matVazia.HasProperty("_BaseColor")) matVazia.SetColor("_BaseColor", corVazia);
                if (matVazia.HasProperty("_Color")) matVazia.SetColor("_Color", corVazia);
                if (matVazia.HasProperty("_Smoothness")) matVazia.SetFloat("_Smoothness", 0.15f);
            }

            mats[idxLiquido] = matVazia;
            mr.sharedMaterials = mats;
        }
    }
}
