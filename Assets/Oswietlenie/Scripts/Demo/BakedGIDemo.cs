using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 15: oświetlenie wypiekane (Baked GI) – dwa identyczne pokoje: lewy oświetlony w czasie rzeczywistym
    /// (bez światła odbitego), prawy wypieczony (lightmapy: światło odbite, przenikanie kolorów, światło powierzchniowe).
    /// Spacja – lampa lewego pokoju wł./wył., LPM – ruch kuli dynamicznej.
    /// </summary>
    public class BakedGIDemo : DemoActionBase
    {
        public Light realtimeLamp;
        public Transform dynamicBall;
        public Vector3 ballFrom;
        public Vector3 ballTo;
        bool m_Move = true;

        public override void OnMainAction()
        {
            realtimeLamp.enabled = !realtimeLamp.enabled;
            DemoHud.Log("Lampa realtime " + (realtimeLamp.enabled ? "wł." : "wył."));
        }

        public override void OnSecondaryAction() => m_Move = !m_Move;

        void Update()
        {
            if (m_Move && dynamicBall != null)
                dynamicBall.position = Vector3.Lerp(ballFrom, ballTo, Mathf.PingPong(Time.time * 0.15f, 1f));
            int maps = LightmapSettings.lightmaps != null ? LightmapSettings.lightmaps.Length : 0;
            var sb = new StringBuilder();
            sb.Append("<b>Lewy pokój</b>: światło Realtime – tylko światło bezpośrednie,\n");
            sb.Append("cienie i kąty są ciemne (tylko ambient).\n");
            sb.Append("<b>Prawy pokój</b>: światła Baked + obiekty Static (Contribute GI) –\n");
            sb.Append("lightmapy zawierają światło odbite (kilka odbić), przenikanie kolorów\n");
            sb.Append("ze ścian (czerwona, zielona), miękkie cienie i światło powierzchniowe (Area).\n");
            sb.Append("Koszt w grze ≈ 0 (tekstura), ale nic się nie zmienia w czasie gry.\n\n");
            sb.Append("lightmap w scenie: <b>").Append(maps).Append("</b>");
            if (maps == 0) sb.Append("  <color=#FF7B7B>(brak – Window > Rendering > Lighting > Generate Lighting)</color>");
            sb.Append("\nKula dynamiczna nie ma lightmapy – bierze światło z sond (scena 16).");
            DemoHud.SetStatus("baked", sb.ToString());
        }
    }
}
