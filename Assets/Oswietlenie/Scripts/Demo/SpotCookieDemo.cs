using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 04: reflektor (Spot) – kąt zewnętrzny i wewnętrzny, cookie (maska światła).
    /// Spacja – następne cookie, LPM – obrót wokół osi, A/D + W/S – parametry.
    /// </summary>
    public class SpotCookieDemo : DemoActionBase
    {
        public Light spot;
        public Texture[] cookies;
        public string[] cookieNames;
        int m_Cookie;
        bool m_Spin;
        ParamPanel m_Params;

        void Start()
        {
            m_Params = new ParamPanel()
                .Add("spot angle (zewnętrzny)", () => spot.spotAngle, v => { spot.spotAngle = v; spot.innerSpotAngle = Mathf.Min(spot.innerSpotAngle, v); }, 2f, 5f, 170f, v => v.ToString("0") + "°")
                .Add("inner spot angle", () => spot.innerSpotAngle, v => spot.innerSpotAngle = Mathf.Min(v, spot.spotAngle), 2f, 0f, 170f, v => v.ToString("0") + "°")
                .Add("intensity", () => spot.intensity, v => spot.intensity = v, 2f, 0f, 120f)
                .Add("range", () => spot.range, v => spot.range = v, 0.5f, 1f, 30f, v => v.ToString("0.0") + " m");
            ApplyCookie();
        }

        public override void OnMainAction()
        {
            m_Cookie = (m_Cookie + 1) % (cookies.Length + 1);
            ApplyCookie();
        }

        public override void OnSecondaryAction()
        {
            m_Spin = !m_Spin;
        }

        void ApplyCookie()
        {
            spot.cookie = m_Cookie == 0 ? null : cookies[m_Cookie - 1];
            DemoHud.Log("Light.cookie = " + (m_Cookie == 0 ? "brak" : cookieNames[m_Cookie - 1]));
        }

        void Update()
        {
            m_Params.Update();
            if (m_Spin) spot.transform.Rotate(0f, 0f, 30f * Time.deltaTime, Space.Self);
            var sb = new StringBuilder();
            sb.Append("<b>Cookie</b>: ").Append(m_Cookie == 0 ? "brak" : cookieNames[m_Cookie - 1]).Append('\n');
            sb.Append("Cookie = tekstura maskująca światło (okno, kraty, liście, latarka).\n");
            sb.Append("Inner spot angle – w środku pełna jasność, między kątami łagodne przejście.\n\n");
            sb.Append(m_Params.Describe());
            DemoHud.SetStatus("spot", sb.ToString());
        }
    }
}
