using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 02: kolor i temperatura barwowa (K). Spacja – Use Color Temperature wł./wył.,
    /// A/D – wybór lampy lub parametru, W/S – zmiana.
    /// </summary>
    public class ColorTemperatureDemo : DemoActionBase
    {
        public Light[] lamps;
        public float[] kelvins = { 1900f, 2700f, 4000f, 5500f, 6500f, 10000f };
        bool m_UseTemperature = true;
        ParamPanel m_Params;
        float m_Intensity = 6f;

        void Start()
        {
            GraphicsSettings.lightsUseColorTemperature = true;
            m_Params = new ParamPanel().Add("intensity (wszystkie lampy)", () => m_Intensity, v => m_Intensity = v, 0.5f, 0f, 30f);
            for (int i = 0; i < lamps.Length; i++)
            {
                int k = i;
                m_Params.Add("lampa " + (i + 1) + " – temperatura", () => lamps[k].colorTemperature, v => lamps[k].colorTemperature = v, 100f, 1000f, 20000f, v => v.ToString("0") + " K");
            }
            for (int i = 0; i < lamps.Length; i++) lamps[i].colorTemperature = kelvins[i % kelvins.Length];
            Apply();
        }

        public override void OnMainAction()
        {
            m_UseTemperature = !m_UseTemperature;
            Apply();
            DemoHud.Log("Light.useColorTemperature = " + m_UseTemperature);
        }

        void Apply()
        {
            foreach (var l in lamps)
            {
                l.useColorTemperature = m_UseTemperature;
                l.color = Color.white;   // filtr koloru; przy temperaturze mnożony przez barwę z kelwinów
                l.intensity = m_Intensity;
            }
        }

        void Update()
        {
            if (m_Params.Update()) Apply();
            var sb = new StringBuilder();
            sb.Append("<b>useColorTemperature</b> = ").Append(m_UseTemperature).Append('\n');
            sb.Append("Kolor światła = Color (filtr) × barwa ciała doskonale czarnego dla T [K]\n");
            sb.Append("1900 K świeca · 2700 K żarówka · 4000 K świetlówka · 5500–6500 K dzień · 10000 K niebo\n\n");
            for (int i = 0; i < lamps.Length; i++)
            {
                Color c = Mathf.CorrelatedColorTemperatureToRGB(lamps[i].colorTemperature);
                sb.Append("   lampa ").Append(i + 1).Append(": ").Append(lamps[i].colorTemperature.ToString("0")).Append(" K → RGB(")
                  .Append(c.r.ToString("0.00")).Append(", ").Append(c.g.ToString("0.00")).Append(", ").Append(c.b.ToString("0.00")).Append(")\n");
            }
            sb.Append('\n').Append(m_Params.Describe());
            DemoHud.SetStatus("temp", sb.ToString());
        }
    }
}
