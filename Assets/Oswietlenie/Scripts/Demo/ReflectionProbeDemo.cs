using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 11: Reflection Probe w trybie Realtime (odświeżanie skryptem). Spacja – RenderProbe(),
    /// LPM – odświeżanie co klatkę wł./wył., PPM – Box Projection wł./wył., A/D + W/S – parametry.
    /// </summary>
    public class ReflectionProbeDemo : DemoActionBase
    {
        public ReflectionProbe probe;
        public Transform mover;
        public Renderer[] spheres;
        public Material sphereMaterial;

        bool m_EveryFrame;
        int m_Renders;
        ParamPanel m_Params;
        float m_Smooth = 0.95f;

        void Start()
        {
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.RenderProbe();
            m_Params = new ParamPanel()
                .Add("smoothness kul", () => m_Smooth, v => { m_Smooth = v; sphereMaterial.SetFloat("_Smoothness", v); }, 0.05f, 0f, 1f)
                .Add("intensity sondy", () => probe.intensity, v => probe.intensity = v, 0.1f, 0f, 2f)
                .AddOptions("resolution sondy", () => System.Array.IndexOf(new[] { 32, 64, 128, 256, 512 }, probe.resolution),
                    v => { probe.resolution = new[] { 32, 64, 128, 256, 512 }[Mathf.Clamp(v, 0, 4)]; probe.RenderProbe(); }, "32", "64", "128", "256", "512");
        }

        void OnDestroy()
        {
            if (sphereMaterial != null) sphereMaterial.SetFloat("_Smoothness", 0.95f);
        }

        public override void OnMainAction()
        {
            probe.RenderProbe();
            m_Renders++;
            DemoHud.Log("probe.RenderProbe()");
        }

        public override void OnSecondaryAction()
        {
            m_EveryFrame = !m_EveryFrame;
            DemoHud.Log(m_EveryFrame ? "Odświeżanie co klatkę (6 renderów sceny na klatkę!)" : "Odświeżanie na żądanie");
        }

        public override void OnTertiaryAction()
        {
            probe.boxProjection = !probe.boxProjection;
            DemoHud.Log("boxProjection = " + probe.boxProjection);
        }

        void Update()
        {
            m_Params.Update();
            if (mover != null)
                mover.position = new Vector3(Mathf.Sin(Time.time * 0.8f) * 3f, 1f, 2.5f);
            if (m_EveryFrame) { probe.RenderProbe(); m_Renders++; }
            var sb = new StringBuilder();
            sb.Append("<b>Reflection Probe</b> – kamera sferyczna (6 kierunków → cubemapa),\n");
            sb.Append("z której materiały w jej zasięgu biorą odbicia.\n");
            sb.Append("• Baked – wypiekana w edytorze (tylko obiekty statyczne), najtańsza,\n");
            sb.Append("• Realtime – renderowana w grze: On Awake / Every Frame / Via Scripting,\n");
            sb.Append("• Box Projection – odbicia dopasowane do wnętrza prostokątnego pokoju.\n");
            sb.Append("Pomarańczowy sześcian się porusza – odbicie aktualizuje się dopiero po RenderProbe().\n\n");
            sb.Append("renderów sondy: ").Append(m_Renders).Append("   co klatkę: ").Append(m_EveryFrame)
              .Append("   boxProjection: ").Append(probe.boxProjection).Append('\n');
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("probe", sb.ToString());
        }
    }
}
