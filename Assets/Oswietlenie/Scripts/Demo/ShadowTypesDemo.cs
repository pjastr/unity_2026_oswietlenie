using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 05: cienie – typ (None / Hard / Soft), siła, rozdzielczość mapy cieni, jakość miękkich cieni.
    /// Spacja – typ cieni słońca, LPM – cienie lampy (Spot) wł./wył., A/D + W/S – parametry.
    /// </summary>
    public class ShadowTypesDemo : DemoActionBase
    {
        public Light sun;
        public Light lamp;
        public Transform rotating;

        ParamPanel m_Params;
        UniversalRenderPipelineAsset m_Asset;
        int m_OriginalResolution;

        static readonly int[] Resolutions = { 256, 512, 1024, 2048, 4096 };

        void Start()
        {
            m_Asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (m_Asset != null) m_OriginalResolution = m_Asset.mainLightShadowmapResolution;
            var lampData = lamp.GetUniversalAdditionalLightData();
            m_Params = new ParamPanel()
                .AddOptions("słońce – Shadow Type", () => (int)sun.shadows, v => sun.shadows = (LightShadows)v, "No Shadows", "Hard Shadows", "Soft Shadows")
                .Add("słońce – Strength", () => sun.shadowStrength, v => sun.shadowStrength = v, 0.05f, 0f, 1f)
                .AddOptions("mapa cieni słońca (URP Asset)", () => System.Array.IndexOf(Resolutions, m_Asset != null ? m_Asset.mainLightShadowmapResolution : 2048),
                    v => { if (m_Asset != null) m_Asset.mainLightShadowmapResolution = Resolutions[Mathf.Clamp(v, 0, Resolutions.Length - 1)]; },
                    "256", "512", "1024", "2048", "4096");
            if (lampData != null)
                m_Params.AddOptions("lampa – Soft Shadows Quality", () => (int)lampData.softShadowQuality, v => lampData.softShadowQuality = (SoftShadowQuality)v,
                    "UsePipelineSettings", "Low", "Medium", "High");
        }

        void OnDestroy()
        {
            // URP Asset to plik w projekcie – w edytorze zmiany w trybie Play zostałyby zapisane
            if (m_Asset != null) m_Asset.mainLightShadowmapResolution = m_OriginalResolution;
        }

        public override void OnMainAction()
        {
            sun.shadows = (LightShadows)(((int)sun.shadows + 1) % 3);
            DemoHud.Log("sun.shadows = " + sun.shadows);
        }

        public override void OnSecondaryAction()
        {
            lamp.shadows = lamp.shadows == LightShadows.None ? LightShadows.Soft : LightShadows.None;
            DemoHud.Log("lamp.shadows = " + lamp.shadows);
        }

        void Update()
        {
            m_Params.Update();
            if (rotating != null) rotating.Rotate(0f, 20f * Time.deltaTime, 0f, Space.World);
            var sb = new StringBuilder();
            sb.Append("<b>Mapa cieni</b>: scena renderowana z punktu widzenia światła do bufora głębokości;\n");
            sb.Append("piksel jest w cieniu, jeśli coś bliżej światła go zasłania.\n");
            sb.Append("Hard – jedna próbka, ostre krawędzie (schodki). Soft – filtrowanie (PCF), miękkie krawędzie.\n");
            sb.Append("Rozdzielczość mapy: większa = ostrzejszy cień, więcej pamięci i czasu GPU.\n\n");
            sb.Append("lampa (Spot): shadows = ").Append(lamp.shadows).Append('\n');
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("shadows", sb.ToString());
        }
    }
}
