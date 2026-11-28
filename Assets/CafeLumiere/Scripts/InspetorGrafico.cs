using UnityEngine;

namespace CafeLumiere
{
    /// <summary>
    /// Contador discreto de desempenho (tecla F2): exibe FPS e tempo de frame no canto superior direito.
    /// </summary>
    public class InspetorGrafico : MonoBehaviour
    {
        bool visivel;
        float deltaSuave = 1f / 60f;
        GUIStyle estilo;
        int alturaRef = -1;

        void Update()
        {
            deltaSuave = Mathf.Lerp(deltaSuave, Time.unscaledDeltaTime, 0.08f);
            if (Inp.Inspetor()) visivel = !visivel;
        }

        void OnGUI()
        {
            if (!visivel) return;
            float s = Screen.height / 1080f;
            if (alturaRef != Screen.height || estilo == null)
            {
                alturaRef = Screen.height;
                estilo = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperRight,
                    fontSize = Mathf.RoundToInt(18 * s),
                    fontStyle = FontStyle.Bold
                };
            }

            float fps = 1f / Mathf.Max(0.0001f, deltaSuave);
            float ms = deltaSuave * 1000f;
            string texto = string.Format("{0:0} FPS ({1:0.0} ms)", fps, ms);
            var r = new Rect(Screen.width - 240f * s, 16f * s, 220f * s, 30f * s);

            var antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), texto, estilo);
            GUI.color = new Color(1f, 0.95f, 0.85f, 0.9f);
            GUI.Label(r, texto, estilo);
            GUI.color = antes;
        }
    }
}
