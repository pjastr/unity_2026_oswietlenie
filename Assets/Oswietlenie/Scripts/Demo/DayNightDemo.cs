using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 09: cykl dnia i nocy – obrót słońca, barwa i natężenie z gradientu/krzywej, światło otoczenia, mgła,
    /// latarnie włączane o zmroku, niebo proceduralne. Spacja – pauza, A/D + W/S – godzina i tempo.
    /// </summary>
    public class DayNightDemo : DemoActionBase
    {
        public Light sun;
        public Light moon;
        public Light[] streetLamps;
        public Renderer[] lampBulbs;
        public Material skybox;
        public Gradient sunColor;
        public AnimationCurve sunIntensity;
        public Gradient ambientColor;
        public float hour = 7f;
        public float hoursPerSecond = 0.5f;

        bool m_Paused;
        ParamPanel m_Params;
        MaterialPropertyBlock m_Block;

        void Start()
        {
            m_Block = new MaterialPropertyBlock();
            if (skybox != null) RenderSettings.skybox = skybox;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.sun = sun;
            m_Params = new ParamPanel()
                .Add("godzina", () => hour, v => hour = Mathf.Repeat(v, 24f), 0.25f, 0f, 24f, v => FormatHour(v))
                .Add("tempo [h / s]", () => hoursPerSecond, v => hoursPerSecond = v, 0.1f, 0f, 6f, v => v.ToString("0.0"));
        }

        static string FormatHour(float h)
        {
            int hh = Mathf.FloorToInt(h) % 24;
            int mm = Mathf.FloorToInt((h - Mathf.Floor(h)) * 60f);
            return hh.ToString("00") + ":" + mm.ToString("00");
        }

        public override void OnMainAction()
        {
            m_Paused = !m_Paused;
            DemoHud.Log(m_Paused ? "Czas zatrzymany" : "Czas płynie");
        }

        void Update()
        {
            m_Params.Update();
            if (!m_Paused) hour = Mathf.Repeat(hour + hoursPerSecond * Time.deltaTime, 24f);
            float t = hour / 24f;
            // 6:00 – wschód (0°), 12:00 – zenit (90°), 18:00 – zachód (180°)
            float angle = (hour - 6f) / 12f * 180f;
            sun.transform.rotation = Quaternion.Euler(angle, -30f, 0f);
            sun.color = sunColor.Evaluate(t);
            sun.intensity = sunIntensity.Evaluate(t);
            sun.enabled = sun.intensity > 0.01f;
            moon.transform.rotation = Quaternion.Euler(angle + 180f, -30f, 0f);
            moon.enabled = !sun.enabled || sun.intensity < 0.2f;
            Color amb = ambientColor.Evaluate(t);
            RenderSettings.ambientLight = amb;
            RenderSettings.fogColor = amb * 1.2f;
            bool night = hour < 6.5f || hour > 18.5f;
            foreach (var l in streetLamps) if (l != null) l.enabled = night;
            foreach (var r in lampBulbs)
            {
                if (r == null) continue;
                r.GetPropertyBlock(m_Block);
                m_Block.SetColor("_EmissionColor", night ? new Color(4f, 3f, 1.6f) : Color.black);
                r.SetPropertyBlock(m_Block);
            }
            if (skybox != null) skybox.SetFloat("_Exposure", Mathf.Lerp(0.15f, 1.3f, Mathf.Clamp01(sun.intensity / 1.2f)));

            var sb = new StringBuilder();
            sb.Append("<b>Godzina</b>: ").Append(FormatHour(hour)).Append(m_Paused ? " (pauza)" : "").Append('\n');
            sb.Append("słońce: kąt ").Append(Mathf.Repeat(angle, 360f).ToString("0")).Append("°, intensity ").Append(sun.intensity.ToString("0.00"))
              .Append(", kolor #").Append(ColorUtility.ToHtmlStringRGB(sun.color)).Append('\n');
            sb.Append("ambient: #").Append(ColorUtility.ToHtmlStringRGB(amb)).Append("   latarnie: ").Append(night ? "wł." : "wył.").Append('\n');
            sb.Append("RenderSettings.sun = to światło (niebo proceduralne rysuje tarczę słońca).\n");
            sb.Append("Kolor i natężenie z Gradient / AnimationCurve – edytowalne w Inspectorze.\n\n");
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("day", sb.ToString());
        }

        void OnDestroy()
        {
            if (skybox != null) skybox.SetFloat("_Exposure", 1.3f);
        }
    }
}
