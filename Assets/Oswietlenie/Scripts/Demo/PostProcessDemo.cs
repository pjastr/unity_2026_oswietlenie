using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 14: HDR, ekspozycja i tonemapping. Spacja – tryb Tonemapping (None / Neutral / ACES),
    /// LPM – winieta wł./wył., PPM – cały post-processing kamery wł./wył., A/D + W/S – parametry.
    /// </summary>
    public class PostProcessDemo : DemoActionBase
    {
        public Volume volume;
        Tonemapping m_Tone;
        ColorAdjustments m_Color;
        WhiteBalance m_White;
        Vignette m_Vignette;
        ParamPanel m_Params;
        UniversalAdditionalCameraData m_CamData;

        void Start()
        {
            var p = volume.profile;
            p.TryGet(out m_Tone);
            p.TryGet(out m_Color);
            p.TryGet(out m_White);
            p.TryGet(out m_Vignette);
            var cam = Camera.main;
            if (cam != null) m_CamData = cam.GetUniversalAdditionalCameraData();
            m_Params = new ParamPanel()
                .AddOptions("Tonemapping – Mode", () => (int)m_Tone.mode.value, v => m_Tone.mode.value = (TonemappingMode)v, "None", "Neutral", "ACES")
                .Add("Color Adjustments – Post Exposure", () => m_Color.postExposure.value, v => m_Color.postExposure.value = v, 0.1f, -4f, 4f, v => v.ToString("+0.0;-0.0;0") + " EV")
                .Add("Color Adjustments – Contrast", () => m_Color.contrast.value, v => m_Color.contrast.value = v, 5f, -100f, 100f, v => v.ToString("0"))
                .Add("Color Adjustments – Saturation", () => m_Color.saturation.value, v => m_Color.saturation.value = v, 5f, -100f, 100f, v => v.ToString("0"))
                .Add("White Balance – Temperature", () => m_White.temperature.value, v => m_White.temperature.value = v, 5f, -100f, 100f, v => v.ToString("0"))
                .Add("Vignette – Intensity", () => m_Vignette.intensity.value, v => m_Vignette.intensity.value = v, 0.05f, 0f, 1f);
        }

        public override void OnMainAction()
        {
            m_Tone.mode.value = (TonemappingMode)(((int)m_Tone.mode.value + 1) % 3);
            DemoHud.Log("Tonemapping = " + m_Tone.mode.value);
        }

        public override void OnSecondaryAction()
        {
            m_Vignette.active = !m_Vignette.active;
            DemoHud.Log("Vignette " + (m_Vignette.active ? "wł." : "wył."));
        }

        public override void OnTertiaryAction()
        {
            if (m_CamData == null) return;
            m_CamData.renderPostProcessing = !m_CamData.renderPostProcessing;
            DemoHud.Log("Camera > Post Processing = " + m_CamData.renderPostProcessing);
        }

        void Update()
        {
            m_Params.Update();
            var sb = new StringBuilder();
            sb.Append("<b>HDR</b>: oświetlenie liczone w zakresie > 1 (słońce, lampy, emisja).\n");
            sb.Append("<b>Tonemapping</b> sprowadza je do zakresu ekranu 0…1:\n");
            sb.Append("• None – wartości > 1 obcinane (prześwietlone, płaskie plamy),\n");
            sb.Append("• Neutral – łagodne ściśnięcie jasnych partii, kolory prawie bez zmian,\n");
            sb.Append("• ACES – filmowy kontrast i nasycenie (standard branży filmowej).\n");
            sb.Append("<b>Post Exposure</b> – ekspozycja w EV (+1 EV = 2× jaśniej).\n");
            sb.Append("Volume: Global lub lokalny (Is Global wył. + Collider, Blend Distance), Priority, Weight.\n\n");
            sb.Append("post-processing kamery: ").Append(m_CamData != null && m_CamData.renderPostProcessing ? "wł." : "wył.").Append('\n');
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("pp", sb.ToString());
        }
    }
}
