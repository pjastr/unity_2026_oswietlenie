using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 10: mgła (Lighting > Environment > Fog). Spacja – tryb Linear / Exponential / Exponential Squared,
    /// LPM – mgła wł./wył., A/D + W/S – parametry.
    /// </summary>
    public class FogDemo : DemoActionBase
    {
        ParamPanel m_Params;
        float m_Hue = 0.58f;

        void Start()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 5f;
            RenderSettings.fogEndDistance = 45f;
            RenderSettings.fogDensity = 0.04f;
            m_Params = new ParamPanel()
                .Add("Start (Linear)", () => RenderSettings.fogStartDistance, v => RenderSettings.fogStartDistance = Mathf.Min(v, RenderSettings.fogEndDistance - 1f), 1f, 0f, 100f, v => v.ToString("0") + " m")
                .Add("End (Linear)", () => RenderSettings.fogEndDistance, v => RenderSettings.fogEndDistance = Mathf.Max(v, RenderSettings.fogStartDistance + 1f), 1f, 2f, 200f, v => v.ToString("0") + " m")
                .Add("Density (Exp, Exp²)", () => RenderSettings.fogDensity, v => RenderSettings.fogDensity = v, 0.005f, 0f, 0.3f, v => v.ToString("0.000"))
                .Add("odcień mgły", () => m_Hue, v => { m_Hue = v; ApplyColor(); }, 0.02f, 0f, 1f);
            ApplyColor();
        }

        void ApplyColor()
        {
            var c = Color.HSVToRGB(m_Hue, 0.2f, 0.75f);
            RenderSettings.fogColor = c;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = c; }
        }

        public override void OnMainAction()
        {
            RenderSettings.fogMode = RenderSettings.fogMode == FogMode.Linear ? FogMode.Exponential
                : RenderSettings.fogMode == FogMode.Exponential ? FogMode.ExponentialSquared : FogMode.Linear;
            DemoHud.Log("fogMode = " + RenderSettings.fogMode);
        }

        public override void OnSecondaryAction()
        {
            RenderSettings.fog = !RenderSettings.fog;
            DemoHud.Log("fog = " + RenderSettings.fog);
        }

        void Update()
        {
            m_Params.Update();
            var sb = new StringBuilder();
            sb.Append("<b>Mgła</b>: ").Append(RenderSettings.fog ? RenderSettings.fogMode.ToString() : "wyłączona").Append('\n');
            sb.Append("f – udział koloru obiektu (1 = brak mgły), d – odległość od kamery\n");
            sb.Append("Linear: f = (end − d) / (end − start)\n");
            sb.Append("Exponential: f = e^(−density·d)\n");
            sb.Append("Exponential Squared: f = e^(−(density·d)²)\n");
            sb.Append("Mgła ukrywa granicę rysowania (far plane), buduje nastrój i głębię.\n");
            sb.Append("Tło kamery w kolorze mgły – horyzont zlewa się z mgłą.\n\n");
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("fog", sb.ToString());
        }
    }
}
