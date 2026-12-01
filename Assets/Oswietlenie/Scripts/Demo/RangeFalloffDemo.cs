using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 03: zanikanie światła punktowego. Wykres pokazuje tłumienie URP: 1/d² · (1 − (d²/r²)²)².
    /// A/D, W/S – intensity, range, wysokość. Spacja – ruch lampy wł./wył.
    /// </summary>
    public class RangeFalloffDemo : DemoActionBase
    {
        public Light lamp;
        public LineRenderer graph;
        public LineRenderer inverseSquare;
        public Vector3 graphOrigin;
        public float graphWidth = 8f;
        public float graphHeight = 2.5f;
        public Transform rangeMarker;

        ParamPanel m_Params;
        bool m_Move;
        Vector3 m_Start;

        void Start()
        {
            m_Start = lamp.transform.position;
            m_Params = new ParamPanel()
                .Add("intensity", () => lamp.intensity, v => lamp.intensity = v, 0.5f, 0f, 40f)
                .Add("range", () => lamp.range, v => lamp.range = v, 0.25f, 0.5f, 12f, v => v.ToString("0.0") + " m")
                .Add("wysokość lampy", () => lamp.transform.position.y, v => SetHeight(v), 0.1f, 0.3f, 4f, v => v.ToString("0.0") + " m");
            Redraw();
        }

        void SetHeight(float y)
        {
            var p = lamp.transform.position;
            lamp.transform.position = new Vector3(p.x, y, p.z);
            m_Start.y = y;
        }

        public override void OnMainAction()
        {
            m_Move = !m_Move;
            DemoHud.Log(m_Move ? "Lampa w ruchu" : "Lampa nieruchoma");
        }

        /// <summary>Tłumienie odległościowe jak w URP (Lighting.hlsl, DistanceAttenuation).</summary>
        public static float UrpAttenuation(float d, float range)
        {
            float d2 = Mathf.Max(d * d, 0.0001f);
            float factor = d2 / (range * range);
            float smooth = Mathf.Clamp01(1f - factor * factor);
            return 1f / d2 * smooth * smooth;
        }

        void Redraw()
        {
            const int n = 80;
            var pts = new Vector3[n + 1];
            var inv = new Vector3[n + 1];
            float maxD = 12f;
            for (int i = 0; i <= n; i++)
            {
                float d = Mathf.Lerp(0.3f, maxD, i / (float)n);
                float a = Mathf.Min(UrpAttenuation(d, lamp.range), 1f);
                float b = Mathf.Min(1f / (d * d), 1f);
                pts[i] = graphOrigin + new Vector3(d / maxD * graphWidth, a * graphHeight, 0f);
                inv[i] = graphOrigin + new Vector3(d / maxD * graphWidth, b * graphHeight, -0.01f);
            }
            graph.positionCount = pts.Length;
            graph.SetPositions(pts);
            inverseSquare.positionCount = inv.Length;
            inverseSquare.SetPositions(inv);
            if (rangeMarker != null)
                rangeMarker.position = graphOrigin + new Vector3(Mathf.Min(lamp.range, maxD) / maxD * graphWidth, graphHeight * 0.5f, 0f);
        }

        void Update()
        {
            if (m_Params.Update()) Redraw();
            if (m_Move)
            {
                var p = m_Start + Vector3.right * Mathf.Sin(Time.time * 0.6f) * 4f;
                lamp.transform.position = p;
            }
            var sb = new StringBuilder();
            sb.Append("<b>Zanikanie światła punktowego</b>\n");
            sb.Append("fizyka: natężenie ~ 1 / d² (prawo odwrotności kwadratu)\n");
            sb.Append("URP: 1/d² × (1 − (d²/r²)²)² – płynnie do zera na granicy range\n");
            sb.Append("wykres: <color=#FFD966>URP</color>, <color=#9fb4cc>samo 1/d²</color>; pionowy znacznik = range\n\n");
            for (int d = 1; d <= 6; d++)
                sb.Append("   d = ").Append(d).Append(" m → ").Append((lamp.intensity * UrpAttenuation(d, lamp.range)).ToString("0.000")).Append('\n');
            sb.Append('\n').Append(m_Params.Describe());
            DemoHud.SetStatus("range", sb.ToString());
        }
    }
}
