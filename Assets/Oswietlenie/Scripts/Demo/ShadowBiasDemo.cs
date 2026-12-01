using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 06: Depth Bias i Normal Bias. Za małe – "trądzik cieni" (shadow acne), za duże – cień odkleja się
    /// od obiektu (peter panning) i znika przy cienkich obiektach. Spacja – ustawienia domyślne / błędne, A/D + W/S – parametry.
    /// </summary>
    public class ShadowBiasDemo : DemoActionBase
    {
        public Light sun;
        UniversalAdditionalLightData m_Data;
        ParamPanel m_Params;
        int m_Preset;

        static readonly string[] PresetNames = { "domyślne (1, 1)", "za małe (0, 0) – shadow acne", "za duże (8, 6) – peter panning" };
        static readonly Vector2[] Presets = { new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(8f, 6f) };

        void Start()
        {
            m_Data = sun.GetUniversalAdditionalLightData();
            if (m_Data != null) m_Data.usePipelineSettings = false;   // bias z tego światła, nie z URP Asset
            m_Params = new ParamPanel()
                .Add("Depth Bias", () => sun.shadowBias, v => sun.shadowBias = v, 0.1f, 0f, 10f)
                .Add("Normal Bias", () => sun.shadowNormalBias, v => sun.shadowNormalBias = v, 0.1f, 0f, 10f)
                .Add("kąt słońca nad horyzontem", () => sun.transform.eulerAngles.x, v => SetPitch(v), 1f, 3f, 85f, v => v.ToString("0") + "°");
            ApplyPreset();
        }

        void SetPitch(float pitch)
        {
            var e = sun.transform.eulerAngles;
            sun.transform.rotation = Quaternion.Euler(pitch, e.y, 0f);
        }

        public override void OnMainAction()
        {
            m_Preset = (m_Preset + 1) % Presets.Length;
            ApplyPreset();
        }

        void ApplyPreset()
        {
            sun.shadowBias = Presets[m_Preset].x;
            sun.shadowNormalBias = Presets[m_Preset].y;
            DemoHud.Log("Bias: " + PresetNames[m_Preset]);
        }

        void Update()
        {
            m_Params.Update();
            var sb = new StringBuilder();
            sb.Append("<b>Problem</b>: mapa cieni ma skończoną rozdzielczość – powierzchnia może\n");
            sb.Append("zasłaniać samą siebie (paski, kropki = <b>shadow acne</b>).\n");
            sb.Append("<b>Depth Bias</b> – przesuwa porównanie głębokości od światła.\n");
            sb.Append("<b>Normal Bias</b> – wsuwa powierzchnię wzdłuż normalnej.\n");
            sb.Append("Za duże wartości: cień odkleja się od podstawy (<b>peter panning</b>),\n");
            sb.Append("cienkie obiekty tracą cień, światło przecieka przez narożniki.\n");
            sb.Append("Najbardziej widać przy niskim słońcu (płaski kąt padania).\n\n");
            sb.Append(m_Data != null ? "usePipelineSettings = false (bias z komponentu Light)\n" : "");
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("bias", sb.ToString());
        }
    }
}
