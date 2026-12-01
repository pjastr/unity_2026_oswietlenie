using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 13: emisja (HDR) i Bloom. Spacja – Bloom wł./wył., LPM – światła sceny wł./wył.,
    /// A/D + W/S – parametry Bloom i jasność emisji.
    /// </summary>
    public class EmissionBloomDemo : DemoActionBase
    {
        public Volume volume;
        public Light[] sceneLights;
        public Renderer[] emissive;
        public float[] baseIntensities = { 0.5f, 1f, 2f, 4f, 8f };
        public Color emissionColor = new Color(1f, 0.45f, 0.15f);

        Bloom m_Bloom;
        float m_Multiplier = 1f;
        ParamPanel m_Params;
        MaterialPropertyBlock m_Block;

        void Start()
        {
            m_Block = new MaterialPropertyBlock();
            volume.profile.TryGet(out m_Bloom);   // volume.profile = kopia profilu tylko dla tej sceny
            m_Params = new ParamPanel()
                .Add("Bloom – Threshold", () => m_Bloom.threshold.value, v => m_Bloom.threshold.value = v, 0.05f, 0f, 4f)
                .Add("Bloom – Intensity", () => m_Bloom.intensity.value, v => m_Bloom.intensity.value = v, 0.1f, 0f, 10f)
                .Add("Bloom – Scatter", () => m_Bloom.scatter.value, v => m_Bloom.scatter.value = v, 0.05f, 0f, 1f)
                .Add("mnożnik emisji", () => m_Multiplier, v => { m_Multiplier = v; ApplyEmission(); }, 0.1f, 0f, 4f);
            ApplyEmission();
        }

        void ApplyEmission()
        {
            for (int i = 0; i < emissive.Length; i++)
            {
                emissive[i].GetPropertyBlock(m_Block);
                m_Block.SetColor("_EmissionColor", emissionColor * baseIntensities[i % baseIntensities.Length] * m_Multiplier);
                emissive[i].SetPropertyBlock(m_Block);
            }
        }

        public override void OnMainAction()
        {
            m_Bloom.active = !m_Bloom.active;
            DemoHud.Log("Bloom " + (m_Bloom.active ? "wł." : "wył."));
        }

        public override void OnSecondaryAction()
        {
            bool on = !sceneLights[0].enabled;
            foreach (var l in sceneLights) l.enabled = on;
            DemoHud.Log(on ? "Światła wł." : "Światła wył. – emisja nadal świeci, ale nie oświetla otoczenia");
        }

        void Update()
        {
            m_Params.Update();
            var sb = new StringBuilder();
            sb.Append("<b>Emisja</b> (Emission w materiale Lit) – powierzchnia świeci własnym kolorem,\n");
            sb.Append("niezależnie od oświetlenia. Kolor HDR może mieć jasność > 1.\n");
            sb.Append("Emisja <b>nie oświetla</b> innych obiektów w czasie rzeczywistym – tylko po\n");
            sb.Append("wypieczeniu GI (Global Illumination: Baked) albo dodatkowym światłem.\n");
            sb.Append("<b>Bloom</b> (post-processing) – piksele jaśniejsze od Threshold „rozlewają się”.\n");
            sb.Append("Wymaga: kamera → Post Processing wł., Volume z efektem Bloom, HDR w URP Asset.\n");
            sb.Append("Kule: emisja ×0,5, ×1, ×2, ×4, ×8 – świecą tylko te powyżej progu.\n\n");
            sb.Append("Bloom: ").Append(m_Bloom.active ? "wł." : "wył.").Append('\n').Append(m_Params.Describe());
            DemoHud.SetStatus("bloom", sb.ToString());
        }
    }
}
