using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 01: Directional, Point, Spot (+ informacja o Area). Spacja – solo kolejnego światła,
    /// LPM – ruch świateł wł./wył., A/D + W/S – parametry wybranego światła.
    /// </summary>
    public class LightTypesDemo : DemoActionBase
    {
        public Light directional;
        public Light point;
        public Light spot;
        public Transform pointPath;

        int m_Solo = -1;   // -1 = wszystkie
        bool m_Animate = true;
        ParamPanel m_Params;
        Vector3 m_PointStart;

        void Start()
        {
            m_PointStart = point.transform.position;
            m_Params = new ParamPanel()
                .Add("Directional – intensity", () => directional.intensity, v => directional.intensity = v, 0.1f, 0f, 3f)
                .Add("Directional – kąt nad horyzontem", () => directional.transform.eulerAngles.x, v => SetDirPitch(v), 2f, 2f, 90f, v => v.ToString("0") + "°")
                .Add("Point – intensity", () => point.intensity, v => point.intensity = v, 0.5f, 0f, 30f)
                .Add("Point – range", () => point.range, v => point.range = v, 0.25f, 0.5f, 15f, v => v.ToString("0.0") + " m")
                .Add("Spot – intensity", () => spot.intensity, v => spot.intensity = v, 1f, 0f, 60f)
                .Add("Spot – spot angle", () => spot.spotAngle, v => spot.spotAngle = v, 2f, 5f, 160f, v => v.ToString("0") + "°");
            Apply();
        }

        void SetDirPitch(float pitch)
        {
            var e = directional.transform.eulerAngles;
            directional.transform.rotation = Quaternion.Euler(pitch, e.y, 0f);
        }

        public override void OnMainAction()
        {
            m_Solo = m_Solo >= 2 ? -1 : m_Solo + 1;
            Apply();
            DemoHud.Log(m_Solo < 0 ? "Wszystkie światła" : "Solo: " + Name(m_Solo));
        }

        public override void OnSecondaryAction()
        {
            m_Animate = !m_Animate;
            DemoHud.Log(m_Animate ? "Ruch świateł wł." : "Ruch świateł wył.");
        }

        static string Name(int i) => i == 0 ? "Directional" : i == 1 ? "Point" : "Spot";

        void Apply()
        {
            directional.enabled = m_Solo < 0 || m_Solo == 0;
            point.enabled = m_Solo < 0 || m_Solo == 1;
            spot.enabled = m_Solo < 0 || m_Solo == 2;
        }

        void Update()
        {
            m_Params.Update();
            if (m_Animate)
            {
                float t = Time.time;
                point.transform.position = m_PointStart + new Vector3(Mathf.Sin(t * 0.7f) * 1.5f, Mathf.Sin(t * 1.3f) * 0.4f, Mathf.Cos(t * 0.7f) * 1.2f);
                spot.transform.rotation = Quaternion.Euler(70f, 180f + Mathf.Sin(t * 0.6f) * 25f, 0f);
            }
            var sb = new StringBuilder();
            sb.Append(m_Solo < 0 ? "<b>Wszystkie światła</b>" : "<b>Solo: " + Name(m_Solo) + "</b>").Append('\n');
            sb.Append("Directional – kierunek ważny, pozycja bez znaczenia; oświetla całą scenę.\n");
            sb.Append("Point – we wszystkich kierunkach, zanika z odległością (range).\n");
            sb.Append("Spot – stożek: spot angle (zewnętrzny) i inner spot angle.\n");
            sb.Append("Area (Rectangle / Disc) – w URP tylko wypiekane (scena 15).\n\n");
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("types", sb.ToString());
        }
    }
}
