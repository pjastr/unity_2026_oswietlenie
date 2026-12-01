using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 08: światło otoczenia (Environment Lighting). Spacja – źródło: Skybox / Gradient / Color,
    /// LPM – słońce wł./wył. (zostaje samo otoczenie), A/D + W/S – parametry.
    /// </summary>
    public class AmbientDemo : DemoActionBase
    {
        public Light sun;
        public Material skybox;
        ParamPanel m_Params;
        Color m_Sky = new Color(0.45f, 0.6f, 0.85f), m_Equator = new Color(0.45f, 0.42f, 0.38f), m_Ground = new Color(0.25f, 0.2f, 0.15f);
        float m_Hue = 0.6f;

        static readonly string[] Modes = { "Skybox", "Gradient (Trilight)", "Color (Flat)" };
        int m_Mode;

        void Start()
        {
            if (skybox != null) RenderSettings.skybox = skybox;
            m_Params = new ParamPanel()
                .Add("Intensity Multiplier (Skybox)", () => RenderSettings.ambientIntensity, v => { RenderSettings.ambientIntensity = v; }, 0.1f, 0f, 3f)
                .Add("odcień nieba (Gradient / Color)", () => m_Hue, v => { m_Hue = v; ApplyColors(); }, 0.02f, 0f, 1f)
                .Add("słońce – intensity", () => sun.intensity, v => sun.intensity = v, 0.1f, 0f, 3f);
            Apply();
        }

        public override void OnMainAction()
        {
            m_Mode = (m_Mode + 1) % Modes.Length;
            Apply();
            DemoHud.Log("RenderSettings.ambientMode = " + RenderSettings.ambientMode);
        }

        public override void OnSecondaryAction()
        {
            sun.enabled = !sun.enabled;
            DemoHud.Log(sun.enabled ? "Słońce wł." : "Słońce wył. – widać tylko światło otoczenia");
        }

        void ApplyColors()
        {
            m_Sky = Color.HSVToRGB(m_Hue, 0.5f, 0.9f);
            m_Equator = Color.HSVToRGB(Mathf.Repeat(m_Hue + 0.08f, 1f), 0.25f, 0.55f);
            m_Ground = Color.HSVToRGB(Mathf.Repeat(m_Hue + 0.5f, 1f), 0.4f, 0.25f);
            Apply();
        }

        void Apply()
        {
            switch (m_Mode)
            {
                case 0:
                    RenderSettings.ambientMode = AmbientMode.Skybox;
                    DynamicGI.UpdateEnvironment();          // przelicz oświetlenie otoczenia z nieba
                    break;
                case 1:
                    RenderSettings.ambientMode = AmbientMode.Trilight;
                    RenderSettings.ambientSkyColor = m_Sky;
                    RenderSettings.ambientEquatorColor = m_Equator;
                    RenderSettings.ambientGroundColor = m_Ground;
                    break;
                default:
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.ambientLight = m_Sky * 0.6f;
                    break;
            }
        }

        void Update()
        {
            m_Params.Update();
            var sb = new StringBuilder();
            sb.Append("<b>Źródło światła otoczenia</b>: ").Append(Modes[m_Mode]).Append('\n');
            sb.Append("Światło otoczenia (ambient) przybliża światło odbite od otoczenia –\n");
            sb.Append("bez niego strony nieoświetlone byłyby czarne.\n");
            sb.Append("• Skybox – kolory z nieba (harmoniki sferyczne), różne dla kierunków,\n");
            sb.Append("• Gradient – trzy kolory: niebo, horyzont, ziemia,\n");
            sb.Append("• Color – jeden kolor ze wszystkich stron (płasko).\n");
            sb.Append("Ustawienia: Window > Rendering > Lighting > Environment.\n\n");
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("amb", sb.ToString());
        }
    }
}
