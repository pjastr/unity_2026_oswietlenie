using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 12: materiał PBR (URP Lit, workflow Metallic): siatka kul – Metallic (kolumny) × Smoothness (wiersze).
    /// Spacja – kolor Base Map, LPM – obrót światła wł./wył., A/D + W/S – parametry światła.
    /// </summary>
    public class PbrMaterialsDemo : DemoActionBase
    {
        public Renderer[] spheres;
        public Light sun;
        public Color[] albedos =
        {
            new Color(0.8f, 0.8f, 0.8f), new Color(0.85f, 0.2f, 0.15f), new Color(1f, 0.77f, 0.34f), new Color(0.2f, 0.45f, 0.9f),
        };
        static readonly string[] AlbedoNames = { "szary", "czerwony", "złoty", "niebieski" };
        int m_Albedo;
        bool m_Spin = true;
        MaterialPropertyBlock m_Block;
        ParamPanel m_Params;

        void Start()
        {
            m_Block = new MaterialPropertyBlock();
            m_Params = new ParamPanel()
                .Add("słońce – intensity", () => sun.intensity, v => sun.intensity = v, 0.1f, 0f, 4f)
                .Add("otoczenie – intensity", () => RenderSettings.ambientIntensity, v => { RenderSettings.ambientIntensity = v; RenderSettings.reflectionIntensity = v; }, 0.1f, 0f, 2f);
            ApplyColor();
        }

        public override void OnMainAction()
        {
            m_Albedo = (m_Albedo + 1) % albedos.Length;
            ApplyColor();
            DemoHud.Log("Base Map (albedo) = " + AlbedoNames[m_Albedo]);
        }

        public override void OnSecondaryAction() => m_Spin = !m_Spin;

        void ApplyColor()
        {
            foreach (var r in spheres)
            {
                r.GetPropertyBlock(m_Block);
                m_Block.SetColor("_BaseColor", albedos[m_Albedo]);
                r.SetPropertyBlock(m_Block);
            }
        }

        void Update()
        {
            m_Params.Update();
            if (m_Spin) sun.transform.Rotate(0f, 25f * Time.deltaTime, 0f, Space.World);
            var sb = new StringBuilder();
            sb.Append("<b>PBR</b> (Physically Based Rendering) – materiał opisany fizycznymi cechami,\n");
            sb.Append("wygląda poprawnie w każdym oświetleniu.\n");
            sb.Append("• <b>Base Map</b> (albedo) – kolor powierzchni bez cieni i odbić,\n");
            sb.Append("• <b>Metallic</b> 0 → 1 (kolumny): dielektryk / metal – metal odbija\n");
            sb.Append("  światło w kolorze albedo i nie ma koloru rozproszonego,\n");
            sb.Append("• <b>Smoothness</b> 0 → 1 (wiersze): matowa / gładka – im gładsza,\n");
            sb.Append("  tym mniejszy i jaśniejszy odblask, wyraźniejsze odbicia otoczenia,\n");
            sb.Append("• Normal Map, Occlusion, Emission – kolejne mapy materiału Lit.\n");
            sb.Append("Zachowanie energii: powierzchnia nie odbija więcej światła, niż otrzymuje.\n\n");
            sb.Append("albedo: ").Append(AlbedoNames[m_Albedo]).Append('\n').Append(m_Params.Describe());
            DemoHud.SetStatus("pbr", sb.ToString());
        }
    }
}
