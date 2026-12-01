using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie
{
    /// <summary>
    /// Scena 07: Shadow Distance i kaskady (ustawienia URP Asset). Spacja – liczba kaskad 1…4,
    /// A/D + W/S – parametry. Wartości są przywracane po wyjściu ze sceny (URP Asset to plik projektu).
    /// </summary>
    public class ShadowCascadesDemo : DemoActionBase
    {
        UniversalRenderPipelineAsset m_Asset;
        float m_Distance;
        int m_Cascades;
        ParamPanel m_Params;

        void Start()
        {
            m_Asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (m_Asset == null) return;
            m_Distance = m_Asset.shadowDistance;
            m_Cascades = m_Asset.shadowCascadeCount;
            m_Params = new ParamPanel()
                .Add("Max Distance (shadowDistance)", () => m_Asset.shadowDistance, v => m_Asset.shadowDistance = v, 5f, 5f, 300f, v => v.ToString("0") + " m")
                .AddOptions("Cascade Count", () => m_Asset.shadowCascadeCount - 1, v => m_Asset.shadowCascadeCount = v + 1, "1", "2", "3", "4");
        }

        void OnDestroy()
        {
            if (m_Asset == null) return;
            m_Asset.shadowDistance = m_Distance;
            m_Asset.shadowCascadeCount = m_Cascades;
        }

        public override void OnMainAction()
        {
            if (m_Asset == null) return;
            m_Asset.shadowCascadeCount = m_Asset.shadowCascadeCount % 4 + 1;
            DemoHud.Log("shadowCascadeCount = " + m_Asset.shadowCascadeCount);
        }

        void Update()
        {
            if (m_Asset == null)
            {
                DemoHud.SetStatus("casc", "Brak URP Asset w Graphics Settings.");
                return;
            }
            m_Params.Update();
            var sb = new StringBuilder();
            sb.Append("<b>Shadow Distance</b> – do jakiej odległości od kamery rysowane są cienie.\n");
            sb.Append("Mapa cieni słońca obejmuje cały ten obszar: im dalej, tym mniej\n");
            sb.Append("pikseli mapy na metr – cienie blisko kamery stają się rozmyte i schodkowe.\n");
            sb.Append("<b>Kaskady</b> dzielą odległość na strefy: blisko kamery – dużo pikseli\n");
            sb.Append("mapy na metr, daleko – mało. Każda kaskada to dodatkowe renderowanie sceny.\n");
            sb.Append("Kolory stref: Window > Analysis > Rendering Debugger > Lighting > Shadow Cascades.\n\n");
            sb.Append(m_Params.Describe());
            sb.Append("\nPo wyjściu ze sceny ustawienia URP Asset wracają do wartości początkowych.");
            DemoHud.SetStatus("casc", sb.ToString());
        }
    }
}
