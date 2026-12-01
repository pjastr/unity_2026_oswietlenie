using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Oswietlenie
{
    /// <summary>
    /// Lista parametrów sceny sterowanych klawiaturą: A / D – wybór parametru, W / S – zmiana wartości
    /// (przytrzymanie przyspiesza zmianę). Opis parametrów trafia do panelu stanu.
    /// </summary>
    public class ParamPanel
    {
        public class Param
        {
            public string name;
            public Func<float> get;
            public Action<float> set;
            public float step;
            public float min;
            public float max;
            public Func<float, string> format;
            public string[] options;   // parametr wyliczeniowy (indeks opcji)
        }

        readonly List<Param> m_List = new List<Param>();
        int m_Selected;
        bool m_HorizontalHeld;
        float m_RepeatTimer;
        float m_HoldTime;

        public int Count => m_List.Count;
        public int Selected => m_Selected;

        public ParamPanel Add(string name, Func<float> get, Action<float> set, float step, float min, float max, Func<float, string> format = null)
        {
            m_List.Add(new Param { name = name, get = get, set = set, step = step, min = min, max = max, format = format });
            return this;
        }

        public ParamPanel AddOptions(string name, Func<int> get, Action<int> set, params string[] options)
        {
            m_List.Add(new Param
            {
                name = name, get = () => get(), set = v => set(Mathf.RoundToInt(v)), step = 1, min = 0, max = options.Length - 1, options = options,
            });
            return this;
        }

        /// <summary>Wołać w Update. Zwraca true, gdy wartość się zmieniła.</summary>
        public bool Update()
        {
            if (m_List.Count == 0) return false;
            Vector2 mv = DemoInput.ReadVector2(DemoInput.Move);
            if (Mathf.Abs(mv.x) > 0.5f)
            {
                if (!m_HorizontalHeld)
                    m_Selected = (m_Selected + (mv.x > 0 ? 1 : m_List.Count - 1)) % m_List.Count;
                m_HorizontalHeld = true;
            }
            else m_HorizontalHeld = false;

            if (Mathf.Abs(mv.y) < 0.5f)
            {
                m_RepeatTimer = 0f;
                m_HoldTime = 0f;
                return false;
            }
            var p = m_List[m_Selected];
            m_HoldTime += Time.unscaledDeltaTime;
            m_RepeatTimer -= Time.unscaledDeltaTime;
            if (m_RepeatTimer > 0f) return false;
            bool first = m_HoldTime <= Time.unscaledDeltaTime + 1e-4f;
            m_RepeatTimer = p.options != null ? 0.35f : (m_HoldTime > 1f ? 0.03f : first ? 0.3f : 0.08f);
            float v = p.get() + Mathf.Sign(mv.y) * p.step;
            if (p.options != null) v = Mathf.Repeat(v, p.options.Length);
            p.set(Mathf.Clamp(v, p.min, p.max));
            return true;
        }

        public string Describe(string title = "Parametry (A / D – wybór, W / S – zmiana)")
        {
            var sb = new StringBuilder();
            sb.Append("<b>").Append(title).Append("</b>\n");
            for (int i = 0; i < m_List.Count; i++)
            {
                var p = m_List[i];
                float v = p.get();
                string val = p.options != null ? p.options[Mathf.Clamp(Mathf.RoundToInt(v), 0, p.options.Length - 1)]
                    : p.format != null ? p.format(v) : v.ToString("0.00");
                bool sel = i == m_Selected;
                sb.Append(sel ? "<color=#7CFC7C>▶ " : "   ").Append(p.name).Append(": <b>").Append(val).Append("</b>");
                if (sel) sb.Append("</color>");
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
