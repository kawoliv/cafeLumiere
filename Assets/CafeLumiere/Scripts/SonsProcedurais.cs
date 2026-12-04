using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Gera os efeitos sonoros por código (chuva, sino da porta, vapor da máquina...),
    /// assim o projeto funciona sem nenhum arquivo de áudio. Podem ser trocados por
    /// sons gravados depois (ex.: freesound.org, CC0).
    /// </summary>
    public static class SonsProcedurais
    {
        const int SR = 44100;
        static AudioClip chuva, sino, porta, vapor, plim, clique, lata, gole, louca, miado, ronronar;

        static AudioClip Criar(string nome, float[] d)
        {
            float pico = 0.0001f;
            foreach (var v in d) pico = Mathf.Max(pico, Mathf.Abs(v));
            float g = 0.7f / pico;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
            var c = AudioClip.Create(nome, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static float Ruido(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }

        public static AudioClip Chuva()
        {
            if (chuva != null) return chuva;
            var r = new System.Random(7);
            int n = SR * 6, f = SR / 2;
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = Ruido(r);
                lp += 0.07f * (w - lp);
                lp2 += 0.45f * (w - lp2);
                d[i] = lp * 2.2f + (lp2 - lp) * 0.22f;
            }
            for (int k = 0; k < 1400; k++)            // gotas
            {
                int p = r.Next(n - 600);
                float a = (float)r.NextDouble() * 0.35f;
                for (int j = 0; j < 500; j++) d[p + j] += a * Ruido(r) * Mathf.Exp(-j / 45f);
            }
            var o = new float[n - f];                  // emenda suave para o loop
            for (int i = 0; i < o.Length; i++)
            {
                if (i < f) { float t = i / (float)f; o[i] = d[i] * t + d[n - f + i] * (1f - t); }
                else o[i] = d[i];
            }
            return chuva = Criar("Chuva", o);
        }

        public static AudioClip Sino()
        {
            if (sino != null) return sino;
            int n = (int)(SR * 1.6f);
            var d = new float[n];
            float[] fr = { 1568f, 2349f, 3136f, 4186f };
            float[] am = { 1f, 0.55f, 0.35f, 0.18f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, v = 0f;
                for (int k = 0; k < fr.Length; k++) v += am[k] * Mathf.Sin(2f * Mathf.PI * fr[k] * t) * Mathf.Exp(-t * (2.2f + k));
                float t2 = Mathf.Max(0f, t - 0.12f);    // segunda batida do sininho
                if (t > 0.12f) for (int k = 0; k < 2; k++) v += 0.5f * am[k] * Mathf.Sin(2f * Mathf.PI * fr[k] * 1.01f * t2) * Mathf.Exp(-t2 * (2.6f + k));
                d[i] = v;
            }
            return sino = Criar("Sino_Porta", d);
        }

        public static AudioClip Porta()
        {
            if (porta != null) return porta;
            var r = new System.Random(3);
            int n = (int)(SR * 0.5f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                lp += 0.05f * (Ruido(r) - lp);
                float rangido = Mathf.Sin(2f * Mathf.PI * (180f + 60f * Mathf.Sin(t * 30f)) * t) * 0.25f * Mathf.Exp(-t * 4f);
                d[i] = lp * 3f * Mathf.Exp(-t * 9f) + rangido;
            }
            return porta = Criar("Porta", d);
        }

        public static AudioClip Vapor()
        {
            if (vapor != null) return vapor;
            var r = new System.Random(11);
            int n = SR * 3;
            var d = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w = Ruido(r), hp = w - prev; prev = w;  // chiado agudo
                float env = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((3f - t) / 0.6f);
                float ronco = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.15f;
                d[i] = (hp * 0.6f + ronco) * env;
            }
            return vapor = Criar("Vapor", d);
        }

        public static AudioClip Plim()
        {
            if (plim != null) return plim;
            int n = (int)(SR * 0.9f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float a = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * Mathf.Exp(-t * 5f);
                float t2 = Mathf.Max(0f, t - 0.11f);
                float b = t > 0.11f ? Mathf.Sin(2f * Mathf.PI * 1568f * t2) * Mathf.Exp(-t2 * 4f) : 0f;
                d[i] = a + b;
            }
            return plim = Criar("Plim", d);
        }

        public static AudioClip Clique()
        {
            if (clique != null) return clique;
            var r = new System.Random(5);
            int n = (int)(SR * 0.05f);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Ruido(r) * Mathf.Exp(-i / 120f);
            return clique = Criar("Clique", d);
        }

        public static AudioClip Lata()
        {
            if (lata != null) return lata;
            var r = new System.Random(9);
            int n = (int)(SR * 0.9f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float baque = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 14f);
                float t2 = Mathf.Max(0f, t - 0.18f);
                float queda = t > 0.18f ? (Mathf.Sin(2f * Mathf.PI * 120f * t2) + Ruido(r) * 0.4f) * Mathf.Exp(-t2 * 18f) : 0f;
                d[i] = baque + queda * 0.8f;
            }
            return lata = Criar("Lata", d);
        }

        public static AudioClip Gole()
        {
            if (gole != null) return gole;
            var r = new System.Random(13);
            int n = (int)(SR * 0.35f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                lp += 0.12f * (Ruido(r) - lp);
                float env = Mathf.Sin(Mathf.PI * (t / 0.35f));
                float engolir = Mathf.Sin(2f * Mathf.PI * (140f + 90f * Mathf.Sin(t * 24f)) * t) * 0.3f;
                d[i] = (lp * 1.8f + engolir) * env * env;
            }
            return gole = Criar("Gole", d);
        }

        public static AudioClip Louca()
        {
            if (louca != null) return louca;
            int n = (int)(SR * 0.18f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float a = Mathf.Sin(2f * Mathf.PI * 2200f * t) * Mathf.Exp(-t * 36f);
                float b = Mathf.Sin(2f * Mathf.PI * 3850f * t) * 0.55f * Mathf.Exp(-t * 48f);
                d[i] = a + b;
            }
            return louca = Criar("Louca", d);
        }

        /// <summary>"Mi-aau": o tom sobe e desce, e o timbre passa de "i" para "a" e "u".</summary>
        public static AudioClip Miado()
        {
            if (miado != null) return miado;
            const float dur = 0.75f;
            int n = (int)(SR * dur);
            var d = new float[n];
            var r = new System.Random(21);
            double fase = 0.0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, u = t / dur;
                // altura: sobe até ~30% e desce no "aau"
                float f0 = u < 0.3f ? Mathf.Lerp(520f, 780f, Mathf.SmoothStep(0f, 1f, u / 0.3f))
                                    : Mathf.Lerp(780f, 430f, Mathf.SmoothStep(0f, 1f, (u - 0.3f) / 0.7f));
                f0 *= 1f + 0.012f * Mathf.Sin(2f * Mathf.PI * 6f * t);        // vibrato leve
                fase += 2.0 * Mathf.PI * f0 / SR;
                // formante: "i" (agudo) -> "a" -> "u" (grave)
                float formante = u < 0.35f ? Mathf.Lerp(2600f, 1300f, u / 0.35f) : Mathf.Lerp(1300f, 650f, (u - 0.35f) / 0.65f);
                float v = 0f;
                for (int k = 1; k <= 8; k++)
                {
                    float fk = f0 * k;
                    float peso = Mathf.Exp(-Mathf.Pow((fk - formante) / 700f, 2f)) + 0.25f / k;
                    v += Mathf.Sin((float)(fase * k)) * peso;
                }
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((dur - t) / 0.18f);
                d[i] = (v + Ruido(r) * 0.04f) * env;
            }
            return miado = Criar("Miado", d);
        }

        /// <summary>Ronronar: ronco grave pulsando ~26 vezes por segundo, em ciclos de respiração.</summary>
        public static AudioClip Ronronar()
        {
            if (ronronar != null) return ronronar;
            const float dur = 2.6f;
            int n = (int)(SR * dur);
            var d = new float[n];
            var r = new System.Random(5);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                lp += 0.05f * (Ruido(r) - lp);                                   // ruído abafado
                float pulso = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 26f * t), 3f);
                float resp = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / 1.3f - 1.2f);   // inspira/expira
                float zumbido = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.35f;
                float env = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((dur - t) / 0.4f);
                d[i] = (lp * 3f + zumbido) * pulso * resp * env;
            }
            return ronronar = Criar("Ronronar", d);
        }
    }
}
