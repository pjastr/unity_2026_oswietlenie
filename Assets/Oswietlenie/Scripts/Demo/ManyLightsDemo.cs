using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 17: wiele świateł i wydajność (Forward+). Spacja – +16 świateł, LPM – usuń światła,
    /// PPM – cienie dodawanych świateł wł./wył.
    /// </summary>
    public class ManyLightsDemo : DemoActionBase
    {
        public Material bulbMaterial;
        public Vector2 area = new Vector2(14f, 10f);
        readonly List<Light> m_Lights = new List<Light>();
        readonly List<Vector3> m_Seeds = new List<Vector3>();
        bool m_Shadows;
        float m_Fps = 60f;

        public override void OnMainAction()
        {
            for (int i = 0; i < 16; i++) Spawn();
            DemoHud.Log("Świateł: " + m_Lights.Count);
        }

        public override void OnSecondaryAction()
        {
            foreach (var l in m_Lights) if (l != null) Destroy(l.gameObject);
            m_Lights.Clear();
            m_Seeds.Clear();
        }

        public override void OnTertiaryAction()
        {
            m_Shadows = !m_Shadows;
            foreach (var l in m_Lights) l.shadows = m_Shadows ? LightShadows.Hard : LightShadows.None;
            DemoHud.Log(m_Shadows ? "Cienie świateł punktowych wł. (bardzo kosztowne)" : "Cienie wył.");
        }

        void Spawn()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "Swiatlo_" + (m_Lights.Count + 1);
            go.transform.localScale = Vector3.one * 0.15f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = bulbMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3f;
            l.intensity = 3f;
            l.color = Color.HSVToRGB(Random.value, 0.8f, 1f);
            l.shadows = m_Shadows ? LightShadows.Hard : LightShadows.None;
            m_Lights.Add(l);
            m_Seeds.Add(new Vector3(Random.value * 100f, Random.Range(0.3f, 1f), Random.Range(0.4f, 1.6f)));
        }

        void Update()
        {
            m_Fps = Mathf.Lerp(m_Fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            for (int i = 0; i < m_Lights.Count; i++)
            {
                var s = m_Seeds[i];
                float t = Time.time * s.z * 0.3f + s.x;
                m_Lights[i].transform.position = new Vector3(Mathf.Sin(t) * area.x * 0.5f, 0.4f + s.y * 0.6f, Mathf.Cos(t * 1.3f) * area.y * 0.5f);
            }
            var asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var sb = new StringBuilder();
            sb.Append("<b>Świateł dodatkowych</b>: ").Append(m_Lights.Count).Append("   cienie: ").Append(m_Shadows ? "wł." : "wył.").Append('\n');
            sb.Append("<b>FPS</b> ≈ ").Append(m_Fps.ToString("0")).Append("  (").Append((1000f / Mathf.Max(m_Fps, 1f)).ToString("0.0")).Append(" ms)\n\n");
            sb.Append("Renderer: <b>Forward+</b> – światła dzielone na klastry ekranu, piksel liczy tylko\n");
            sb.Append("światła swojego klastra; limit na obiekt nie obowiązuje.\n");
            sb.Append("Forward – limit świateł na obiekt");
            if (asset != null) sb.Append(" (tu: ").Append(asset.maxAdditionalLightsCount).Append(")");
            sb.Append(", nadmiarowe są pomijane.\n");
            sb.Append("Deferred – oświetlenie w osobnym przebiegu (G-buffer), dużo świateł.\n");
            sb.Append("Najdroższe są <b>cienie</b>: światło punktowe = 6 map cieni (cubemapa).\n");
            sb.Append("Zasięg (range) ma znaczenie – małe światła dotykają mniej pikseli.");
            DemoHud.SetStatus("many", sb.ToString());
        }
    }
}
