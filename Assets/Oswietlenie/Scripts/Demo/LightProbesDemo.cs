using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 16: Light Probes – wypieczone światło dla obiektów dynamicznych. Dwie kule krążą po pokoju
    /// z kolorowym oświetleniem wypiekanym: lewa używa sond (Blend Probes), prawa nie (Off).
    /// Spacja – przełącz Light Probes drugiej kuli, LPM – pauza ruchu.
    /// </summary>
    public class LightProbesDemo : DemoActionBase
    {
        public Renderer withProbes;
        public Renderer withoutProbes;
        public Vector3 center;
        public float radius = 3f;
        bool m_Pause;
        float m_T;

        public override void OnMainAction()
        {
            withoutProbes.lightProbeUsage = withoutProbes.lightProbeUsage == LightProbeUsage.Off ? LightProbeUsage.BlendProbes : LightProbeUsage.Off;
            DemoHud.Log("kula 2: lightProbeUsage = " + withoutProbes.lightProbeUsage);
        }

        public override void OnSecondaryAction() => m_Pause = !m_Pause;

        void Update()
        {
            if (!m_Pause) m_T += Time.deltaTime * 0.35f;
            withProbes.transform.position = center + new Vector3(Mathf.Cos(m_T) * radius, 0.6f + Mathf.Sin(m_T * 2f) * 0.3f, Mathf.Sin(m_T) * radius * 0.6f);
            withoutProbes.transform.position = center + new Vector3(Mathf.Cos(m_T + Mathf.PI) * radius, 0.6f, Mathf.Sin(m_T + Mathf.PI) * radius * 0.6f);
            int probes = LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0;
            var sb = new StringBuilder();
            sb.Append("<b>Light Probes</b> – punkty w przestrzeni z zapisanym (wypieczonym) światłem\n");
            sb.Append("ze wszystkich kierunków (harmoniki sferyczne). Obiekt dynamiczny miesza\n");
            sb.Append("4 najbliższe sondy (czworościan) – dostaje kolorowe światło odbite.\n");
            sb.Append("Rozmieszczenie: gęściej tam, gdzie światło się zmienia (przy ścianach, w cieniu).\n\n");
            sb.Append("sond w scenie: <b>").Append(probes).Append("</b>");
            if (probes == 0) sb.Append("  <color=#FF7B7B>(brak – wygeneruj oświetlenie)</color>");
            sb.Append("\nkula 1: ").Append(withProbes.lightProbeUsage).Append("   kula 2: ").Append(withoutProbes.lightProbeUsage).Append('\n');
            sb.Append("Kula bez sond dostaje tylko ambient nieba – nie pasuje do pokoju.\n");
            sb.Append("Adaptive Probe Volumes (URP 17) – automatyczna siatka sond (alternatywa).");
            DemoHud.SetStatus("probes", sb.ToString());
        }
    }
}
