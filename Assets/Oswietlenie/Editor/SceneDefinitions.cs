using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Oswietlenie.EditorTools
{
    public static partial class SceneBuilder
    {
        /// <summary>Lista scen (bake = true – scena z wypiekanym oświetleniem, generowanie trwa dłużej).</summary>
        public static readonly SceneDef[] Scenes =
        {
            new SceneDef("01_Typy_swiatel", S01_Types),
            new SceneDef("02_Kolor_i_temperatura", S02_Temperature),
            new SceneDef("03_Zasieg_i_zanikanie", S03_Range),
            new SceneDef("04_Reflektor_i_cookie", S04_Spot),
            new SceneDef("05_Cienie_typy_i_jakosc", S05_Shadows),
            new SceneDef("06_Cienie_bias", S06_Bias),
            new SceneDef("07_Cienie_dystans_kaskady", S07_Cascades),
            new SceneDef("08_Swiatlo_otoczenia", S08_Ambient),
            new SceneDef("09_Cykl_dnia_i_nocy", S09_DayNight),
            new SceneDef("10_Mgla", S10_Fog),
            new SceneDef("11_Reflection_Probe", S11_Reflections),
            new SceneDef("12_Materialy_PBR", S12_Pbr),
            new SceneDef("13_Emisja_i_Bloom", S13_Bloom),
            new SceneDef("14_HDR_Tonemapping_PostProcessing", S14_PostProcess),
            new SceneDef("15_Wypiekanie_GI", S15_Baked, true),
            new SceneDef("16_Light_Probes", S16_LightProbes, true),
            new SceneDef("17_Wiele_swiatel_Forward_plus", S17_ManyLights),
        };

        // =====================================================================
        //  ZASOBY WSPÓLNE
        // =====================================================================

        static readonly string[] CookieNames = { "okno", "kraty", "liście", "latarka" };

        static void CreateSharedAssets()
        {
            for (int i = 0; i < CookieNames.Length; i++)
                MakeCookie(i);
            Skybox();
            AssetDatabase.SaveAssets();
        }

        static string CookiePath(int i) => $"{TexDir}/Cookie_{i + 1}.png";

        /// <summary>Tekstury cookie generowane kodem: biel = światło przechodzi, czerń = zasłania.</summary>
        static void MakeCookie(int kind)
        {
            string path = CookiePath(kind);
            if (File.Exists(path)) return;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var rnd = new System.Random(11);
            var leaves = new List<Vector3>();
            for (int i = 0; i < 70; i++) leaves.Add(new Vector3(rnd.Next(n), rnd.Next(n), 10 + rnd.Next(26)));
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float edge = Mathf.Clamp01((0.98f - r) * 12f);          // okrągła krawędź, czarny brzeg
                float val = 1f;
                switch (kind)
                {
                    case 0: // okno 2×2 z ramami
                        val = (Mathf.Abs(u) < 0.6f && Mathf.Abs(v) < 0.6f && Mathf.Abs(u) > 0.04f && Mathf.Abs(v) > 0.04f) ? 1f : 0f;
                        edge = 1f;
                        break;
                    case 1: // kraty
                        val = Mathf.Repeat(u * 5f, 1f) < 0.22f ? 0f : 1f;
                        break;
                    case 2: // liście
                        foreach (var l in leaves)
                            if ((new Vector2(x, y) - new Vector2(l.x, l.y)).sqrMagnitude < l.z * l.z) { val = 0f; break; }
                        val = Mathf.Max(val, 0.15f);
                        break;
                    default: // latarka: jasny środek, pierścień
                        val = r < 0.35f ? 1f : (r > 0.55f && r < 0.62f ? 0.8f : 0.35f);
                        break;
                }
                float c = val * edge;
                tex.SetPixel(x, y, new Color(c, c, c, c));
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = false;
            imp.alphaSource = TextureImporterAlphaSource.FromGrayScale;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        static Material Skybox()
        {
            string path = $"{MatDir}/Niebo_proceduralne.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetFloat("_SunDisk", 2f);
            m.SetFloat("_SunSize", 0.04f);
            m.SetFloat("_SunSizeConvergence", 5f);
            m.SetFloat("_AtmosphereThickness", 1f);
            m.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
            m.SetColor("_GroundColor", new Color(0.37f, 0.35f, 0.34f));
            m.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Emissive(string name, Color baseColor, Color emission, bool bakedEmission = false)
        {
            var m = Mat(name, baseColor);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = bakedEmission ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Metal(string name, Color c, float metallic, float smoothness)
        {
            var m = Mat(name, c, smoothness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Light MakeLight(string name, LightType type, Vector3 pos, Vector3 euler, Color color, float intensity, float range = 10f,
            LightShadows shadows = LightShadows.Soft, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows;
            l.GetUniversalAdditionalLightData();   // dodatkowe ustawienia URP (dodawane, jeśli ich brak)
            return l;
        }

        /// <summary>Mała kula „żarówka” w miejscu światła (emisyjna – widać, gdzie jest źródło).</summary>
        static GameObject Bulb(Light l, float size = 0.25f, Color? c = null)
        {
            var b = Ball("Zarowka_" + l.name, l.transform.position, size, Emissive("Zarowka_" + ColorUtility.ToHtmlStringRGB(c ?? l.color), Color.black, (c ?? l.color) * 3f));
            NoCollider(b);
            b.transform.SetParent(l.transform, true);
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return b;
        }

        /// <summary>Ciemne otoczenie – widać działanie pojedynczych świateł.</summary>
        static void Dark(float ambient = 0.06f, bool sunOff = true)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(ambient, ambient, ambient * 1.2f);
            RenderSettings.reflectionIntensity = 0.3f;
            RenderSettings.skybox = null;
            if (sunOff) Sun.enabled = false;
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color(0.03f, 0.035f, 0.05f);
        }

        static void SkyAmbient()
        {
            RenderSettings.skybox = Skybox();
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.sun = Sun;
        }

        static Volume GlobalVolume(string profileName, System.Action<VolumeProfile> fill)
        {
            string path = $"{DataDir}/{profileName}.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            foreach (var c in profile.components)
            {
                c.name = c.GetType().Name;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            var go = new GameObject("Global Volume");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 10f;
            v.sharedProfile = profile;
            Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return v;
        }

        const string Params = "<b>A / D</b> – parametr   <b>W / S</b> – wartość";

        // =====================================================================
        // 01 – TYPY ŚWIATEŁ
        // =====================================================================
        static void S01_Types()
        {
            Begin("01 · Typy świateł",
                "Komponent <b>Light</b> – cztery typy:\n\n" +
                "• <b>Directional</b> – światło z nieskończenie daleka (słońce, księżyc): liczy się tylko <b>kierunek</b>, " +
                "promienie są równoległe, oświetla całą scenę jednakowo,\n" +
                "• <b>Point</b> – punkt świecący we wszystkie strony (żarówka, pochodnia); natężenie maleje z odległością, " +
                "<b>Range</b> ogranicza zasięg,\n" +
                "• <b>Spot</b> – stożek światła (latarka, reflektor): <b>Spot Angle</b> i <b>Inner Spot Angle</b>,\n" +
                "• <b>Area</b> (Rectangle, Disc) – świecąca powierzchnia, miękkie cienie; w URP tylko <b>wypiekane</b> (scena 15).\n\n" +
                "Wspólne parametry: <b>Color</b>, <b>Intensity</b>, <b>Mode</b> (Realtime / Mixed / Baked), <b>Shadow Type</b>, " +
                "<b>Culling Mask</b> / Rendering Layers.\n\n" +
                "Otoczenie jest ciemne, żeby było widać udział każdego źródła.",
                "<b>Spacja</b> – solo kolejnego światła   <b>LPM</b> – ruch świateł   " + Params, "", statusWidth: 560f);
            Floor();
            Dark(0.04f, false);
            Sun.intensity = 0.5f;
            Sun.transform.rotation = Quaternion.Euler(35f, -60f, 0f);
            Cam(new Vector3(0f, 5.5f, -10f), new Vector3(0f, 0.8f, 0.5f));
            for (int i = 0; i < 6; i++)
            {
                if (i % 2 == 0) Box("Szescian_" + i, new Vector3(-4f + i * 1.6f, 0.5f, 1.5f), Vector3.one, M_White);
                else Ball("Kula_" + i, new Vector3(-4f + i * 1.6f, 0.5f, 1.5f), 1f, M_White);
            }
            Prim(PrimitiveType.Cylinder, "Kolumna", new Vector3(-1.5f, 1f, -0.5f), new Vector3(0.6f, 1f, 0.6f), M_Gray);
            var point = MakeLight("Point", LightType.Point, new Vector3(-2.5f, 1.6f, -0.2f), Vector3.zero, new Color(1f, 0.7f, 0.4f), 6f, 6f);
            Bulb(point);
            Prim(PrimitiveType.Cylinder, "Slup_reflektora", new Vector3(3.5f, 1.75f, -1f), new Vector3(0.12f, 1.75f, 0.12f), M_Dark);
            var spot = MakeLight("Spot", LightType.Spot, new Vector3(3.5f, 3.6f, -1f), new Vector3(70f, 180f, 0f), new Color(0.6f, 0.8f, 1f), 30f, 12f);
            spot.spotAngle = 50f;
            spot.innerSpotAngle = 30f;
            Bulb(spot, 0.3f);
            var demo = Manager<LightTypesDemo>();
            demo.directional = Sun;
            demo.point = point;
            demo.spot = spot;
            Label(point.gameObject, "Point", 0.4f, 14);
            Label(spot.gameObject, "Spot", 0.4f, 14);
        }

        // =====================================================================
        // 02 – KOLOR I TEMPERATURA BARWOWA
        // =====================================================================
        static void S02_Temperature()
        {
            Begin("02 · Kolor i temperatura barwowa",
                "Barwę światła można ustawić <b>kolorem</b> (Color) albo <b>temperaturą barwową</b> w kelwinach " +
                "(Use Color Temperature – wymaga Graphics Settings > Lights Use Color Temperature).\n\n" +
                "Temperatura barwowa to barwa ciała doskonale czarnego rozgrzanego do T kelwinów:\n" +
                "• ~1900 K – płomień świecy (pomarańczowa),\n" +
                "• ~2700 K – żarówka, „ciepła biel”,\n" +
                "• ~4000 K – świetlówka, „neutralna biel”,\n" +
                "• 5500–6500 K – światło dzienne,\n" +
                "• 10 000 K – błękitne niebo, cień w słoneczny dzień.\n\n" +
                "Przy temperaturze pole Color działa jak <b>filtr</b> (mnożnik). Ciepłe światło buduje nastrój wnętrza, " +
                "zimne – noc, chłód, technologię. Kontrast ciepłe/zimne pomaga oddzielić plany sceny.",
                "<b>Spacja</b> – Use Color Temperature wł./wył.   " + Params, "", statusWidth: 560f);
            Floor();
            Dark(0.03f);
            Cam(new Vector3(0f, 4f, -9f), new Vector3(0f, 1f, 1f));
            var lamps = new List<Light>();
            for (int i = 0; i < 6; i++)
            {
                float x = -6.25f + i * 2.5f;
                Box("Panel_" + (i + 1), new Vector3(x, 1.25f, 2f), new Vector3(2.2f, 2.5f, 0.1f), M_White);
                Ball("Kula_" + (i + 1), new Vector3(x, 0.5f, 0.5f), 1f, M_White);
                var l = MakeLight("Lampa_" + (i + 1), LightType.Spot, new Vector3(x, 3.5f, -0.5f), new Vector3(60f, 0f, 0f), Color.white, 6f, 10f);
                l.spotAngle = 60f;
                l.innerSpotAngle = 40f;
                lamps.Add(l);
                Bulb(l, 0.2f, Color.white);
                SectionLabel(new[] { "1900 K", "2700 K", "4000 K", "5500 K", "6500 K", "10000 K" }[i], new Vector3(x, 0.05f, -0.6f), null, 15);
            }
            Manager<ColorTemperatureDemo>().lamps = lamps.ToArray();
        }

        // =====================================================================
        // 03 – ZASIĘG I ZANIKANIE
        // =====================================================================
        static void S03_Range()
        {
            Begin("03 · Zasięg i zanikanie światła",
                "Natężenie światła punktowego i reflektora <b>maleje z kwadratem odległości</b> (prawo odwrotności kwadratu): " +
                "2× dalej = 4× ciemniej.\n\n" +
                "Czysta funkcja 1/d² nigdy nie spada do zera, więc URP mnoży ją przez czynnik wygaszający do zera na granicy " +
                "<b>Range</b>: światło nie wpływa na obiekty poza zasięgiem – silnik nie musi ich liczyć (wydajność).\n\n" +
                "Wykres w tle (oś X – odległość 0…12 m, oś Y – natężenie, przycięte do 1):\n" +
                "• <color=#FFD966>żółty</color> – tłumienie URP dla bieżącego Range,\n" +
                "• <color=#9fb4cc>szary</color> – samo 1/d².\n\n" +
                "Za mały Range – widoczna granica światła; za duży – niepotrzebny koszt. W URP natężenie i Range są " +
                "niezależne: Intensity ustala jasność, Range – gdzie światło się kończy.",
                "<b>Spacja</b> – ruch lampy   " + Params, "", statusWidth: 560f);
            Floor();
            Dark(0.03f);
            Cam(new Vector3(0f, 4.5f, -10.5f), new Vector3(0f, 1.6f, 1f));
            var lamp = MakeLight("Lampa", LightType.Point, new Vector3(-5f, 1.2f, 0f), Vector3.zero, new Color(1f, 0.85f, 0.6f), 10f, 6f, LightShadows.None);
            Bulb(lamp);
            for (int i = 0; i < 12; i++)
            {
                Prim(PrimitiveType.Cylinder, "Slupek_" + (i + 1), new Vector3(-4.5f + i * 1f, 0.5f, 0.6f), new Vector3(0.35f, 0.5f, 0.35f), M_White);
                if (i % 2 == 0) SectionLabel((i + 0.5f).ToString("0.#") + " m", new Vector3(-4.5f + i * 1f, 0.05f, -0.4f), null, 12);
            }
            var origin = new Vector3(-5f, 2.2f, 3.5f);
            Line("Os_X", new[] { origin, origin + new Vector3(8.4f, 0f, 0f) }, new Color(0.5f, 0.5f, 0.55f), 0.03f, false);
            Line("Os_Y", new[] { origin, origin + new Vector3(0f, 2.7f, 0f) }, new Color(0.5f, 0.5f, 0.55f), 0.03f, false);
            var g = Line("Wykres_URP", new[] { origin, origin }, new Color(1f, 0.85f, 0.4f), 0.06f, false);
            var inv = Line("Wykres_1_d2", new[] { origin, origin }, new Color(0.6f, 0.7f, 0.8f), 0.04f, false);
            var marker = Box("Znacznik_range", origin, new Vector3(0.04f, 2.7f, 0.04f), UnlitMat("Znacznik", new Color(1f, 0.4f, 0.3f)));
            NoCollider(marker);
            SectionLabel("natężenie(d)", origin + new Vector3(0f, 3f, 0f), null, 14);
            var demo = Manager<RangeFalloffDemo>();
            demo.lamp = lamp;
            demo.graph = g;
            demo.inverseSquare = inv;
            demo.graphOrigin = origin;
            demo.graphWidth = 8f;
            demo.graphHeight = 2.5f;
            demo.rangeMarker = marker.transform;
        }

        // =====================================================================
        // 04 – REFLEKTOR I COOKIE
        // =====================================================================
        static void S04_Spot()
        {
            Begin("04 · Reflektor i cookie",
                "Światło <b>Spot</b> świeci w stożku:\n" +
                "• <b>Spot Angle</b> – kąt zewnętrzny stożka (poza nim brak światła),\n" +
                "• <b>Inner Spot Angle</b> – kąt pełnej jasności; między kątami jasność łagodnie spada (miękka krawędź plamy).\n\n" +
                "<b>Cookie</b> – tekstura maskująca światło (jak szablon przed reflektorem): cień okna, kraty, liści, " +
                "wzór latarki – bez dodatkowej geometrii. W URP cookie może być kolorowe (witraż); dla Directional – " +
                "tekstura powtarzana na dużej powierzchni (cienie chmur).\n\n" +
                "Tekstury cookie w tym projekcie są generowane kodem (Textures/Cookie_*.png): biel = światło, czerń = zasłona, " +
                "Wrap Mode = Clamp, czarny brzeg tekstury.\n\n" +
                "URP: obsługa cookies włączona w URP Asset (Lighting > Light Cookies).",
                "<b>Spacja</b> – następne cookie   <b>LPM</b> – obrót cookie   " + Params, "", statusWidth: 560f);
            Floor();
            Dark(0.05f);
            Cam(new Vector3(-1f, 3.5f, -8f), new Vector3(0f, 1.3f, 2f));
            Box("Sciana", new Vector3(0f, 2f, 4f), new Vector3(10f, 4f, 0.2f), M_Wall);
            Box("Skrzynia", new Vector3(1.2f, 0.4f, 2.4f), new Vector3(0.8f, 0.8f, 0.8f), M_Wood);
            Ball("Kula", new Vector3(-1.4f, 0.5f, 2f), 1f, M_White);
            Prim(PrimitiveType.Cylinder, "Statyw", new Vector3(-3.5f, 1.5f, -2f), new Vector3(0.1f, 1.5f, 0.1f), M_Dark);
            var spot = MakeLight("Reflektor", LightType.Spot, new Vector3(-3.5f, 3.1f, -2f), Vector3.zero, new Color(1f, 0.93f, 0.8f), 40f, 20f);
            spot.transform.LookAt(new Vector3(0.2f, 1.6f, 4f));
            spot.spotAngle = 45f;
            spot.innerSpotAngle = 25f;
            var housing = Prim(PrimitiveType.Cylinder, "Obudowa", spot.transform.position, new Vector3(0.4f, 0.25f, 0.4f), M_Dark, spot.transform,
                spot.transform.rotation * Quaternion.Euler(90f, 0f, 0f));
            NoCollider(housing);
            housing.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            housing.transform.position = spot.transform.position - spot.transform.forward * 0.3f;
            var cookies = new List<Texture>();
            for (int i = 0; i < CookieNames.Length; i++) cookies.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(CookiePath(i)));
            var demo = Manager<SpotCookieDemo>();
            demo.spot = spot;
            demo.cookies = cookies.ToArray();
            demo.cookieNames = CookieNames;
        }

        // =====================================================================
        // 05 – CIENIE: TYPY I JAKOŚĆ
        // =====================================================================
        static void S05_Shadows()
        {
            Begin("05 · Cienie – typ i jakość",
                "Cienie w czasie rzeczywistym powstają z <b>mapy cieni</b> (shadow map): scena jest renderowana z punktu widzenia " +
                "światła do tekstury głębokości. Piksel jest w cieniu, gdy coś bliżej światła go zasłania.\n\n" +
                "• <b>Shadow Type</b>: No Shadows / Hard (jedna próbka – ostre, schodkowe krawędzie) / Soft (filtrowanie – miękkie),\n" +
                "• <b>Strength</b> – jak ciemny jest cień (0 = brak, 1 = pełny),\n" +
                "• <b>rozdzielczość mapy</b> – w URP dla słońca w URP Asset (Main Light > Shadow Resolution), " +
                "dla świateł dodatkowych – poziomy Low / Medium / High w URP Asset i w komponencie światła,\n" +
                "• <b>Soft Shadows Quality</b> – jakość filtrowania (Low / Medium / High).\n\n" +
                "Tylko obiekty z <b>Cast Shadows</b> rzucają cień i tylko z <b>Receive Shadows</b> go przyjmują (Mesh Renderer).",
                "<b>Spacja</b> – typ cieni słońca   <b>LPM</b> – cienie lampy   " + Params, "", statusWidth: 600f);
            Floor();
            SkyAmbient();
            Sun.transform.rotation = Quaternion.Euler(40f, -40f, 0f);
            Cam(new Vector3(0f, 5f, -8.5f), new Vector3(0f, 0.6f, 1f));
            var fan = new GameObject("Wiatrak").transform;
            fan.position = new Vector3(-1.5f, 1.6f, 1.5f);
            Prim(PrimitiveType.Cylinder, "Os", new Vector3(-1.5f, 0.8f, 1.5f), new Vector3(0.12f, 0.8f, 0.12f), M_Dark);
            for (int i = 0; i < 4; i++)
                Box("Lopata_" + i, fan.position + Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0.7f, 0f, 0f), new Vector3(1.3f, 0.04f, 0.25f), M_Orange, fan,
                    Quaternion.Euler(0f, i * 90f, 0f));
            Box("Plot_1", new Vector3(2f, 0.6f, 1f), new Vector3(0.08f, 1.2f, 2.6f), M_Wood);
            for (int i = 0; i < 6; i++)
                Box("Sztacheta_" + i, new Vector3(2.6f + i * 0.35f, 0.7f, 2.5f), new Vector3(0.08f, 1.4f, 0.08f), M_Wood);
            Ball("Kula", new Vector3(0.4f, 0.6f, -0.2f), 1.2f, M_White);
            var lamp = MakeLight("Lampa_Spot", LightType.Spot, new Vector3(-3.5f, 3.2f, -1f), Vector3.zero, new Color(1f, 0.8f, 0.6f), 25f, 10f, LightShadows.None);
            lamp.transform.LookAt(new Vector3(-1.5f, 0f, 1.5f));
            lamp.spotAngle = 70f;
            Bulb(lamp, 0.25f);
            var demo = Manager<ShadowTypesDemo>();
            demo.sun = Sun;
            demo.lamp = lamp;
            demo.rotating = fan;
        }

        // =====================================================================
        // 06 – BIAS
        // =====================================================================
        static void S06_Bias()
        {
            Begin("06 · Cienie – Depth Bias i Normal Bias",
                "Mapa cieni ma skończoną rozdzielczość: jeden jej piksel pokrywa fragment powierzchni, więc powierzchnia " +
                "częściowo „zasłania samą siebie”. Efekt: paski i kropki cienia na oświetlonych ścianach – " +
                "<b>shadow acne</b>.\n\n" +
                "Korekty (komponent Light, gdy Bias = Custom; domyślnie z URP Asset):\n" +
                "• <b>Depth Bias</b> – odsuwa porównanie głębokości od światła,\n" +
                "• <b>Normal Bias</b> – wsuwa powierzchnię wzdłuż jej normalnej.\n\n" +
                "Za duże wartości: cień odrywa się od podstawy obiektu (<b>peter panning</b> – obiekt „lewituje”), " +
                "cienkie obiekty (płyta, ogrodzenie) tracą cień, światło przecieka przez narożniki.\n\n" +
                "Problem jest najsilniejszy przy niskim słońcu – promienie padają prawie równolegle do podłoża. " +
                "Spacja przełącza: domyślne → za małe → za duże.",
                "<b>Spacja</b> – zestaw wartości   " + Params, "", statusWidth: 600f);
            Floor();
            SkyAmbient();
            Sun.transform.rotation = Quaternion.Euler(14f, -50f, 0f);
            Cam(new Vector3(-1f, 3.2f, -7f), new Vector3(0f, 0.6f, 1f));
            Box("Rampa", new Vector3(-2.5f, 0.5f, 1.5f), new Vector3(3f, 0.1f, 3f), M_White, null, Quaternion.Euler(0f, 0f, 18f));
            Box("Plyta_cienka", new Vector3(0.5f, 0.75f, 1.5f), new Vector3(1.6f, 1.5f, 0.03f), M_Orange, null, Quaternion.Euler(0f, 30f, 0f));
            Box("Szescian_na_podlodze", new Vector3(2.5f, 0.4f, 0.5f), Vector3.one * 0.8f, M_Blue);
            Ball("Kula", new Vector3(1.8f, 0.35f, -1f), 0.7f, M_Green);
            Box("Kostka_mala", new Vector3(-0.8f, 0.1f, -0.8f), Vector3.one * 0.2f, M_Red);
            var demo = Manager<ShadowBiasDemo>();
            demo.sun = Sun;
        }

        // =====================================================================
        // 07 – DYSTANS I KASKADY
        // =====================================================================
        static void S07_Cascades()
        {
            Begin("07 · Cienie – dystans i kaskady",
                "Słońce rzuca cień na całą widoczną scenę, ale mapa cieni ma stałą liczbę pikseli. URP rysuje cienie tylko do " +
                "<b>Max Distance</b> od kamery (URP Asset > Shadows).\n\n" +
                "• duży dystans – cienie daleko, ale mało pikseli mapy na metr: rozmyte, schodkowe cienie blisko kamery,\n" +
                "• mały dystans – ostre cienie, ale dalekie obiekty bez cieni (widoczna granica).\n\n" +
                "<b>Kaskady</b> (Cascade Count 1–4) dzielą dystans na strefy z osobnymi mapami: najbliższa strefa jest mała " +
                "i bardzo szczegółowa, dalsze – większe i mniej dokładne. Więcej kaskad = lepsza jakość i więcej renderowania " +
                "sceny (każda kaskada to osobny przebieg).\n\n" +
                "Swobodna kamera: przejdź się wzdłuż alei i obserwuj krawędzie cieni.",
                "<b>Spacja</b> – liczba kaskad   " + Params, "", freeCamera: true, statusWidth: 560f);
            Floor(400f);
            SkyAmbient();
            Sun.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
            Cam(new Vector3(0f, 2.2f, -6f), new Vector3(0f, 1.2f, 10f));
            for (int i = 0; i < 40; i++)
            {
                float z = i * 5f;
                Prim(PrimitiveType.Cylinder, "Kolumna_L_" + i, new Vector3(-3f, 1.5f, z), new Vector3(0.5f, 1.5f, 0.5f), M_White);
                Prim(PrimitiveType.Cylinder, "Kolumna_P_" + i, new Vector3(3f, 1.5f, z), new Vector3(0.5f, 1.5f, 0.5f), M_White);
                Box("Belka_" + i, new Vector3(0f, 3.1f, z), new Vector3(6.6f, 0.2f, 0.4f), M_Wall);
                if (i % 4 == 0) SectionLabel(z + " m", new Vector3(0f, 0.05f, z), null, 14);
            }
            Manager<ShadowCascadesDemo>();
        }

        // =====================================================================
        // 08 – ŚWIATŁO OTOCZENIA
        // =====================================================================
        static void S08_Ambient()
        {
            Begin("08 · Światło otoczenia (Environment Lighting)",
                "W rzeczywistości światło odbija się od wszystkiego dookoła i rozjaśnia strony nieoświetlone bezpośrednio. " +
                "Najprostsze przybliżenie to <b>światło otoczenia</b> (ambient) – Window > Rendering > Lighting > Environment:\n\n" +
                "• <b>Skybox</b> – kolory z materiału nieba (zapisane jako harmoniki sferyczne): z góry niebieskie, z dołu kolor " +
                "ziemi; <b>Intensity Multiplier</b>,\n" +
                "• <b>Gradient</b> – trzy kolory: niebo, horyzont, ziemia,\n" +
                "• <b>Color</b> – jeden kolor ze wszystkich stron (najmniej realistyczny).\n\n" +
                "Ten sam panel ustala <b>Environment Reflections</b> – odbicia nieba w gładkich materiałach.\n\n" +
                "LPM wyłącza słońce: zostaje tylko światło otoczenia – bez niego cień byłby czarny. Ambient nie rzuca cieni: " +
                "kąty i szczeliny przyciemnia dopiero okluzja otoczenia (SSAO, Ambient Occlusion w materiale lub wypiekana).",
                "<b>Spacja</b> – źródło: Skybox / Gradient / Color   <b>LPM</b> – słońce   " + Params, "", statusWidth: 580f);
            Floor();
            SkyAmbient();
            Cam(new Vector3(0f, 3.5f, -8f), new Vector3(0f, 1f, 1f));
            for (int i = 0; i < 5; i++)
                Ball("Kula_" + i, new Vector3(-4f + i * 2f, 0.6f, 1f), 1.2f, i == 2 ? M_White : Palette[i]);
            Box("Luk_L", new Vector3(-1.5f, 1.2f, 3.2f), new Vector3(0.4f, 2.4f, 0.4f), M_White);
            Box("Luk_P", new Vector3(1.5f, 1.2f, 3.2f), new Vector3(0.4f, 2.4f, 0.4f), M_White);
            Box("Luk_gora", new Vector3(0f, 2.6f, 3.2f), new Vector3(3.4f, 0.4f, 0.4f), M_White);
            var demo = Manager<AmbientDemo>();
            demo.sun = Sun;
            demo.skybox = Skybox();
        }

        // =====================================================================
        // 09 – CYKL DNIA I NOCY
        // =====================================================================
        static void S09_DayNight()
        {
            Begin("09 · Cykl dnia i nocy",
                "Dynamiczna pora dnia to kilka zsynchronizowanych zmian w czasie rzeczywistym:\n\n" +
                "• <b>obrót słońca</b> (Directional Light) – wysokość nad horyzontem decyduje o długości cieni,\n" +
                "• <b>barwa i natężenie</b> słońca z gradientu i krzywej – pomarańczowe o świcie i zachodzie, białe w południe,\n" +
                "• <b>światło otoczenia</b> i kolor mgły – ciemnoniebieskie w nocy,\n" +
                "• <b>niebo proceduralne</b> (Skybox/Procedural) – tarcza słońca podąża za RenderSettings.sun, ekspozycja nieba maleje nocą,\n" +
                "• <b>księżyc</b> – drugie, słabe i chłodne światło kierunkowe,\n" +
                "• <b>latarnie</b> – światła punktowe i emisja żarówek włączane o zmroku.\n\n" +
                "Oświetlenia wypiekanego nie da się w ten sposób zmieniać – cykl dnia wymaga świateł Realtime " +
                "(albo kilku zestawów wypieczonych danych i mieszania).",
                "<b>Spacja</b> – pauza   " + Params, "", statusWidth: 560f);
            Floor();
            SkyAmbient();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 120f;
            Cam(new Vector3(0f, 6f, -14f), new Vector3(0f, 1.5f, 3f));
            var rnd = new System.Random(3);
            for (int i = 0; i < 8; i++)
            {
                float x = -12f + i * 3.4f;
                float h = 2f + (float)rnd.NextDouble() * 3f;
                Box("Dom_" + i, new Vector3(x, h / 2f, 6f), new Vector3(2.8f, h, 3f), i % 2 == 0 ? M_Wall : M_Gray);
                Box("Dach_" + i, new Vector3(x, h + 0.25f, 6f), new Vector3(3f, 0.5f, 3.2f), M_Red);
            }
            var bulbMat = Emissive("Latarnia_zarowka", new Color(0.9f, 0.9f, 0.8f), Color.black);
            var lamps = new List<Light>();
            var bulbs = new List<Renderer>();
            for (int i = 0; i < 5; i++)
            {
                float x = -10f + i * 5f;
                Prim(PrimitiveType.Cylinder, "Slup_" + i, new Vector3(x, 1.6f, 2f), new Vector3(0.12f, 1.6f, 0.12f), M_Dark);
                var b = Ball("Zarowka_" + i, new Vector3(x, 3.3f, 2f), 0.35f, bulbMat);
                b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                bulbs.Add(b.GetComponent<Renderer>());
                var l = MakeLight("Latarnia_" + i, LightType.Point, new Vector3(x, 3f, 2f), Vector3.zero, new Color(1f, 0.75f, 0.45f), 6f, 7f, LightShadows.None);
                lamps.Add(l);
            }
            Sun.name = "Slonce";
            var moon = MakeLight("Ksiezyc", LightType.Directional, Vector3.zero, new Vector3(50f, 150f, 0f), new Color(0.55f, 0.65f, 1f), 0.25f, 10f, LightShadows.Soft);
            var demo = Manager<DayNightDemo>();
            demo.sun = Sun;
            demo.moon = moon;
            demo.streetLamps = lamps.ToArray();
            demo.lampBulbs = bulbs.ToArray();
            demo.skybox = Skybox();
            var sc = new Gradient();
            sc.SetKeys(new[]
            {
                new GradientColorKey(new Color(0.2f, 0.25f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.25f), 0.26f),
                new GradientColorKey(new Color(1f, 0.95f, 0.88f), 0.4f), new GradientColorKey(new Color(1f, 0.97f, 0.92f), 0.6f),
                new GradientColorKey(new Color(1f, 0.45f, 0.2f), 0.75f), new GradientColorKey(new Color(0.2f, 0.25f, 0.5f), 1f),
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            demo.sunColor = sc;
            demo.sunIntensity = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.24f, 0f), new Keyframe(0.3f, 0.7f),
                new Keyframe(0.5f, 1.4f), new Keyframe(0.7f, 0.7f), new Keyframe(0.76f, 0f), new Keyframe(1f, 0f));
            var ac = new Gradient();
            ac.SetKeys(new[]
            {
                new GradientColorKey(new Color(0.04f, 0.05f, 0.1f), 0f), new GradientColorKey(new Color(0.35f, 0.25f, 0.25f), 0.26f),
                new GradientColorKey(new Color(0.45f, 0.5f, 0.6f), 0.5f), new GradientColorKey(new Color(0.4f, 0.28f, 0.25f), 0.75f),
                new GradientColorKey(new Color(0.04f, 0.05f, 0.1f), 0.82f), new GradientColorKey(new Color(0.04f, 0.05f, 0.1f), 1f),
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            demo.ambientColor = ac;
        }

        // =====================================================================
        // 10 – MGŁA
        // =====================================================================
        static void S10_Fog()
        {
            Begin("10 · Mgła",
                "<b>Mgła</b> (Lighting > Environment > Other Settings > Fog) miesza kolor obiektu z kolorem mgły zależnie " +
                "od odległości od kamery. Tryby:\n\n" +
                "• <b>Linear</b> – liniowo między Start a End (pełna mgła za End),\n" +
                "• <b>Exponential</b> – wykładniczo z gęstością Density,\n" +
                "• <b>Exponential Squared</b> – dłużej przejrzyście blisko kamery, potem gwałtownie gęstnieje.\n\n" +
                "Zastosowania: głębia i skala (perspektywa powietrzna), nastrój (horror, poranek), ukrycie granicy " +
                "rysowania (far plane) i doczytywania terenu – mniej obiektów do renderowania.\n\n" +
                "Mgła nie działa na tło kamery – kolor tła ustawiony jak kolor mgły. Shadery własne muszą ją obsłużyć " +
                "(w URP: ComputeFogFactor / MixFog). Mgła objętościowa (światło w mgle) – w HDRP lub własne efekty.",
                "<b>Spacja</b> – tryb mgły   <b>LPM</b> – mgła wł./wył.   " + Params, "", statusWidth: 560f);
            Floor(300f);
            SkyAmbient();
            Cam(new Vector3(0f, 2f, -6f), new Vector3(0f, 1.5f, 20f));
            var rnd = new System.Random(5);
            for (int i = 0; i < 90; i++)
            {
                float x = -25f + (float)rnd.NextDouble() * 50f;
                float z = (float)rnd.NextDouble() * 110f;
                if (Mathf.Abs(x) < 2f) x += 4f * Mathf.Sign(x == 0f ? 1f : x);
                float h = 2f + (float)rnd.NextDouble() * 3f;
                Prim(PrimitiveType.Cylinder, "Pien_" + i, new Vector3(x, h / 2f, z), new Vector3(0.35f, h / 2f, 0.35f), M_Wood);
                Prim(PrimitiveType.Sphere, "Korona_" + i, new Vector3(x, h + 0.8f, z), Vector3.one * 2.2f, M_Green);
            }
            for (int i = 0; i < 12; i++)
            {
                SectionLabel(i * 10 + " m", new Vector3(0f, 0.05f, i * 10f), null, 13);
                Box("Znacznik_" + i, new Vector3(1.2f, 0.3f, i * 10f), new Vector3(0.3f, 0.6f, 0.3f), M_Orange);
            }
            Manager<FogDemo>();
        }

        // =====================================================================
        // 11 – REFLECTION PROBE
        // =====================================================================
        static void S11_Reflections()
        {
            Begin("11 · Odbicia – Reflection Probe",
                "Gładkie materiały odbijają otoczenie, ale renderowanie odbić dla każdego piksela byłoby bardzo drogie. Unity " +
                "używa <b>sond odbić</b> (Reflection Probe): w punkcie sondy renderowana jest cubemapa (6 kierunków), a materiały " +
                "w jej zasięgu (Box Size) z niej korzystają. Poza sondami – odbicia nieba (Environment Reflections).\n\n" +
                "• <b>Type</b>: Baked (wypiekana z obiektów statycznych, najtańsza), Realtime (w grze), Custom (własna cubemapa),\n" +
                "• <b>Refresh Mode</b> (Realtime): On Awake / Every Frame / Via Scripting – RenderProbe(),\n" +
                "• <b>Box Projection</b> – odbicie dopasowane do prostokątnego wnętrza (podłoga odbija ściany we właściwym miejscu),\n" +
                "• <b>Resolution</b>, <b>Importance</b>, <b>Blend Distance</b> – mieszanie sąsiednich sond.\n\n" +
                "Sonda Realtime odświeżana co klatkę = 6 dodatkowych renderów sceny – używaj oszczędnie.",
                "<b>Spacja</b> – RenderProbe()   <b>LPM</b> – co klatkę   <b>PPM</b> – Box Projection   " + Params, "", statusWidth: 600f);
            SkyAmbient();
            Cam(new Vector3(0f, 3f, -5.5f), new Vector3(0f, 1.2f, 2f));
            var room = Group("Pokoj");
            Box("Podloga", new Vector3(0f, -0.05f, 2f), new Vector3(10f, 0.1f, 8f), Metal("Podloga_polysk", new Color(0.25f, 0.25f, 0.28f), 0f, 0.85f), room);
            Box("Sciana_tyl", new Vector3(0f, 2f, 6f), new Vector3(10f, 4f, 0.2f), M_Blue, room);
            Box("Sciana_L", new Vector3(-5f, 2f, 2f), new Vector3(0.2f, 4f, 8f), M_Red, room);
            Box("Sciana_P", new Vector3(5f, 2f, 2f), new Vector3(0.2f, 4f, 8f), M_Green, room);
            Box("Sufit", new Vector3(0f, 4f, 2f), new Vector3(10f, 0.2f, 8f), M_White, room);
            var lamp = MakeLight("Lampa", LightType.Point, new Vector3(0f, 3.4f, 2f), Vector3.zero, new Color(1f, 0.95f, 0.85f), 12f, 12f);
            Bulb(lamp, 0.3f);
            var chrome = Metal("Chrom", new Color(0.95f, 0.95f, 0.95f), 1f, 0.95f);
            var spheres = new List<Renderer>();
            for (int i = 0; i < 3; i++)
                spheres.Add(Ball("Kula_chrom_" + i, new Vector3(-2.5f + i * 2.5f, 0.7f, 1.5f), 1.4f, chrome).GetComponent<Renderer>());
            var mover = Box("Ruchomy_szescian", new Vector3(0f, 1f, 2.5f), Vector3.one * 0.8f, M_Orange);
            var probeGo = new GameObject("Reflection Probe");
            probeGo.transform.position = new Vector3(0f, 1.5f, 2f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(10f, 4.2f, 8f);
            probe.center = new Vector3(0f, 0.5f, 0f);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            var demo = Manager<ReflectionProbeDemo>();
            demo.probe = probe;
            demo.mover = mover.transform;
            demo.spheres = spheres.ToArray();
            demo.sphereMaterial = chrome;
        }

        // =====================================================================
        // 12 – MATERIAŁY PBR
        // =====================================================================
        static void S12_Pbr()
        {
            Begin("12 · Materiały PBR a światło",
                "Wygląd obiektu to wynik spotkania <b>światła</b> z <b>materiałem</b>. Shader URP <b>Lit</b> to model PBR " +
                "(Physically Based Rendering) – materiał opisują wielkości fizyczne, więc wygląda wiarygodnie w każdym oświetleniu.\n\n" +
                "Siatka kul: kolumny – <b>Metallic</b> 0 → 1, wiersze – <b>Smoothness</b> 0 → 1 (od dołu).\n" +
                "• dielektryk (Metallic 0): kolor rozproszony + słaby, biały odblask,\n" +
                "• metal (Metallic 1): brak koloru rozproszonego, odbicia w kolorze materiału,\n" +
                "• Smoothness – mały i jasny odblask (gładka) albo duży i słaby (matowa).\n\n" +
                "Pozostałe mapy: <b>Normal Map</b> (detal bez geometrii), <b>Occlusion</b> (zaciemnienie zagłębień), " +
                "<b>Emission</b> (scena 13). Workflow Specular – kolor odblasku zamiast Metallic.\n" +
                "Metale potrzebują odbić otoczenia – bez nieba i sond są ciemne.",
                "<b>Spacja</b> – kolor (albedo)   <b>LPM</b> – obrót słońca   " + Params, "", statusWidth: 580f);
            Floor();
            SkyAmbient();
            Cam(new Vector3(0f, 3.6f, -9f), new Vector3(0f, 2.4f, 1f));
            var list = new List<Renderer>();
            for (int m = 0; m < 5; m++)
            for (int s = 0; s < 5; s++)
            {
                var mat = Metal($"PBR_M{m}_S{s}", new Color(0.8f, 0.8f, 0.8f), m / 4f, s / 4f);
                var b = Ball($"Kula_M{m}_S{s}", new Vector3(-4f + m * 2f, 0.6f + s * 1.1f, 2f), 1f, mat);
                list.Add(b.GetComponent<Renderer>());
            }
            for (int m = 0; m < 5; m++) SectionLabel("Metallic " + (m / 4f).ToString("0.00"), new Vector3(-4f + m * 2f, 0.05f, 0.8f), null, 13);
            for (int s = 0; s < 5; s++) SectionLabel("Smoothness " + (s / 4f).ToString("0.00"), new Vector3(-6.2f, 0.6f + s * 1.1f, 2f), null, 13);
            var demo = Manager<PbrMaterialsDemo>();
            demo.spheres = list.ToArray();
            demo.sun = Sun;
        }

        // =====================================================================
        // 13 – EMISJA I BLOOM
        // =====================================================================
        static void S13_Bloom()
        {
            Begin("13 · Emisja i Bloom",
                "<b>Emisja</b> (Lit > Emission) – materiał świeci własnym kolorem: ekrany, neony, lawa, oczy robota. Kolor emisji " +
                "jest <b>HDR</b> – może mieć jasność większą od 1 (Intensity w wybieraku koloru).\n\n" +
                "Emisja nie oświetla otoczenia w czasie rzeczywistym. Żeby rzucała światło: wypiekanie z Global Illumination = " +
                "Baked w materiale albo dodatkowe światło (Point) w tym samym miejscu.\n\n" +
                "<b>Bloom</b> (post-processing) symuluje rozpraszanie jasnego światła w obiektywie/oku: piksele jaśniejsze od " +
                "<b>Threshold</b> rozmywają się na otoczenie (<b>Intensity</b>, <b>Scatter</b>). Wymaga:\n" +
                "• kamera: Rendering > Post Processing,\n" +
                "• obiekt <b>Volume</b> (Global) z profilem i efektem Bloom,\n" +
                "• HDR w URP Asset (jasności > 1 przechodzą przez potok).\n\n" +
                "Kule od lewej: emisja ×0,5, ×1, ×2, ×4, ×8.",
                "<b>Spacja</b> – Bloom   <b>LPM</b> – światła sceny   " + Params, "", statusWidth: 600f);
            Floor();
            Dark(0.05f, false);
            Sun.intensity = 0.25f;
            Cam(new Vector3(0f, 2.8f, -7f), new Vector3(0f, 1f, 1f));
            var em = Emissive("Emisja_kule", new Color(0.1f, 0.1f, 0.1f), new Color(1f, 0.45f, 0.15f));
            var list = new List<Renderer>();
            for (int i = 0; i < 5; i++)
            {
                var b = Ball("Kula_emisja_" + i, new Vector3(-4f + i * 2f, 0.8f, 1.5f), 1f, em);
                list.Add(b.GetComponent<Renderer>());
                SectionLabel("×" + new[] { "0,5", "1", "2", "4", "8" }[i], new Vector3(-4f + i * 2f, 0.05f, 0.4f), null, 14);
            }
            Box("Neon", new Vector3(0f, 2.6f, 3f), new Vector3(6f, 0.15f, 0.15f), Emissive("Neon", Color.black, new Color(0.2f, 0.8f, 3f)));
            Box("Sciana", new Vector3(0f, 1.6f, 3.2f), new Vector3(10f, 3.2f, 0.2f), M_Gray);
            var fill = MakeLight("Swiatlo_wypelniajace", LightType.Point, new Vector3(0f, 2.5f, -1f), Vector3.zero, new Color(0.8f, 0.85f, 1f), 3f, 10f, LightShadows.None);
            var vol = GlobalVolume("Profil_Bloom", p =>
            {
                var bloom = p.Add<Bloom>(true);
                bloom.threshold.Override(0.9f);
                bloom.intensity.Override(1.5f);
                bloom.scatter.Override(0.7f);
                var tone = p.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.Neutral);
            });
            var demo = Manager<EmissionBloomDemo>();
            demo.volume = vol;
            demo.sceneLights = new[] { Sun, fill };
            demo.emissive = list.ToArray();
        }

        // =====================================================================
        // 14 – HDR, TONEMAPPING, POST-PROCESSING
        // =====================================================================
        static void S14_PostProcess()
        {
            Begin("14 · HDR, ekspozycja i tonemapping",
                "Oświetlenie liczone jest w <b>HDR</b> (High Dynamic Range): jasność piksela może wynosić 5, 20, 100… Monitor " +
                "pokazuje tylko 0…1, więc na końcu potoku działa <b>tonemapping</b> – krzywa ściskająca jasne partie:\n\n" +
                "• <b>None</b> – obcinanie: prześwietlone, płaskie plamy, przesycone kolory,\n" +
                "• <b>Neutral</b> – łagodne ściśnięcie, kolory prawie niezmienione,\n" +
                "• <b>ACES</b> – krzywa filmowa: kontrast, ciemniejsze cienie, desaturacja bardzo jasnych barw.\n\n" +
                "<b>Color Adjustments</b> (Post Exposure w EV, Contrast, Saturation), <b>White Balance</b> (temperatura i odcień), " +
                "<b>Vignette</b> – składniki korekcji barwnej (color grading).\n\n" +
                "Volume: <b>Global</b> albo lokalny (collider + Blend Distance – efekt zmienia się przy wejściu w strefę), " +
                "<b>Priority</b> i <b>Weight</b> – mieszanie kilku profili. Słońce w tej scenie ma intensity 4.",
                "<b>Spacja</b> – tryb tonemappingu   <b>LPM</b> – winieta   <b>PPM</b> – post-processing kamery   " + Params, "", statusWidth: 600f);
            Floor();
            SkyAmbient();
            Sun.intensity = 4f;
            Sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            Cam(new Vector3(0f, 3f, -8f), new Vector3(0f, 1f, 1.5f));
            for (int i = 0; i < 5; i++)
                Ball("Kula_" + i, new Vector3(-4f + i * 2f, 0.6f, 1.5f), 1.2f, Palette[i]);
            Box("Biala_sciana", new Vector3(0f, 1.5f, 4f), new Vector3(10f, 3f, 0.2f), M_White);
            Box("Panel_swiecacy", new Vector3(3f, 2f, 3.85f), new Vector3(2f, 1f, 0.05f), Emissive("Panel_HDR", Color.black, new Color(6f, 5f, 3.5f)));
            var vol = GlobalVolume("Profil_PostProcessing", p =>
            {
                p.Add<Tonemapping>(true).mode.Override(TonemappingMode.None);
                var ca = p.Add<ColorAdjustments>(true);
                ca.postExposure.Override(0f);
                ca.contrast.Override(0f);
                ca.saturation.Override(0f);
                var wb = p.Add<WhiteBalance>(true);
                wb.temperature.Override(0f);
                var vg = p.Add<Vignette>(true);
                vg.intensity.Override(0.35f);
                vg.smoothness.Override(0.4f);
            });
            Manager<PostProcessDemo>().volume = vol;
        }

        // =====================================================================
        // 15 – WYPIEKANIE GI
        // =====================================================================
        static GameObject Room(string name, Vector3 c, bool isStatic, Material left, Material right)
        {
            var root = Group(name);
            root.position = c;
            Box("Podloga", c + new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 6f), M_White, root);
            Box("Sufit", c + new Vector3(0f, 3.55f, 0f), new Vector3(6f, 0.1f, 6f), M_White, root);
            Box("Sciana_tyl", c + new Vector3(0f, 1.75f, 3f), new Vector3(6f, 3.5f, 0.1f), M_White, root);
            Box("Sciana_L", c + new Vector3(-3f, 1.75f, 0f), new Vector3(0.1f, 3.5f, 6f), left, root);
            Box("Sciana_P", c + new Vector3(3f, 1.75f, 0f), new Vector3(0.1f, 3.5f, 6f), right, root);
            Box("Skrzynia", c + new Vector3(-1f, 0.6f, 0.8f), new Vector3(1.2f, 1.2f, 1.2f), M_White, root, Quaternion.Euler(0f, 25f, 0f));
            Box("Wysoka_skrzynia", c + new Vector3(1.2f, 1f, 1.5f), new Vector3(0.9f, 2f, 0.9f), M_White, root, Quaternion.Euler(0f, -15f, 0f));
            Ball("Kula", c + new Vector3(0.6f, 0.45f, -0.6f), 0.9f, M_White, root);
            if (isStatic) MakeStatic(root.gameObject);
            return root.gameObject;
        }

        static void S15_Baked()
        {
            Begin("15 · Oświetlenie wypiekane (Baked GI)",
                "<b>Global Illumination</b> – światło odbite od powierzchni: rozjaśnia cienie i kąty, przenosi kolor ścian " +
                "na sąsiednie obiekty (color bleeding). Liczenie go w każdej klatce jest bardzo drogie, więc w Unity najczęściej " +
                "się je <b>wypieka</b> (Window > Rendering > Lighting > Generate Lighting) do <b>lightmap</b> – tekstur ze światłem.\n\n" +
                "Warunki: obiekty <b>Static</b> (Contribute GI) z UV lightmap (Generate Lightmap UVs przy imporcie), światła w trybie " +
                "<b>Baked</b> lub <b>Mixed</b>, Lighting Settings z Baked Global Illumination.\n\n" +
                "Lewy pokój: lampa Realtime, obiekty dynamiczne – tylko światło bezpośrednie i ambient.\n" +
                "Prawy pokój: lampa i światło powierzchniowe (Area – Rectangle) Baked, obiekty statyczne – lightmapy.\n\n" +
                "Wada: nic się nie zmienia w czasie gry (przesunięcie obiektu statycznego nie przesunie jego cienia). " +
                "Tryb <b>Mixed</b> łączy oba podejścia (np. Shadowmask – cienie dynamicznych obiektów w czasie rzeczywistym).",
                "<b>Spacja</b> – lampa lewego pokoju   <b>LPM</b> – ruch kuli dynamicznej", "", statusWidth: 560f);
            Floor();
            Dark(0.04f);
            Cam(new Vector3(0f, 4f, -11f), new Vector3(0f, 1.5f, 0.5f));
            Room("Pokoj_realtime", new Vector3(-3.6f, 0f, 0f), false, M_Red, M_Green);
            Room("Pokoj_baked", new Vector3(3.6f, 0f, 0f), true, M_Red, M_Green);
            var rt = MakeLight("Lampa_realtime", LightType.Point, new Vector3(-3.6f, 3f, -0.5f), Vector3.zero, new Color(1f, 0.85f, 0.65f), 8f, 7f);
            var bk = MakeLight("Lampa_baked", LightType.Point, new Vector3(3.6f, 3f, -0.5f), Vector3.zero, new Color(1f, 0.85f, 0.65f), 8f, 7f);
            bk.lightmapBakeType = LightmapBakeType.Baked;
            var area = MakeLight("Swiatlo_powierzchniowe", LightType.Rectangle, new Vector3(3.6f, 3.45f, 1.2f), new Vector3(90f, 0f, 0f), new Color(0.7f, 0.85f, 1f), 3f, 8f);
            area.areaSize = new Vector2(2f, 1f);
            area.lightmapBakeType = LightmapBakeType.Baked;
            Box("Panel_swiatla", new Vector3(3.6f, 3.48f, 1.2f), new Vector3(2f, 0.02f, 1f), Emissive("Panel_swiatla", Color.black, new Color(1.5f, 1.8f, 2f)));
            SectionLabel("REALTIME", new Vector3(-3.6f, 3.8f, -3f), null, 18);
            SectionLabel("BAKED (lightmapy)", new Vector3(3.6f, 3.8f, -3f), null, 18);
            var ball = Ball("Kula_dynamiczna", new Vector3(-3.6f, 0.4f, -2f), 0.8f, M_Yellow);
            var demo = Manager<BakedGIDemo>();
            demo.realtimeLamp = rt;
            demo.dynamicBall = ball.transform;
            demo.ballFrom = new Vector3(-3.6f, 0.4f, -2f);
            demo.ballTo = new Vector3(3.6f, 0.4f, -2f);
        }

        // =====================================================================
        // 16 – LIGHT PROBES
        // =====================================================================
        static void S16_LightProbes()
        {
            Begin("16 · Light Probes – światło dla obiektów dynamicznych",
                "Lightmapy działają tylko na obiektach statycznych. Obiekty ruchome (postacie, przeciwniki, rzeczy do podniesienia) " +
                "biorą wypieczone światło z <b>Light Probes</b> – punktów, w których zapisano światło docierające ze wszystkich " +
                "kierunków (harmoniki sferyczne).\n\n" +
                "• <b>Light Probe Group</b> – rozmieszczenie sond (Edit Light Probes); gęściej tam, gdzie światło się zmienia: " +
                "przy granicy cienia, przy kolorowych ścianach, przy lampach,\n" +
                "• obiekt dynamiczny interpoluje 4 sondy (czworościan) – <b>Mesh Renderer > Probes > Light Probes = Blend Probes</b>,\n" +
                "• duże obiekty – <b>Light Probe Proxy Volume</b> (siatka sond zamiast jednego punktu),\n" +
                "• URP 17: <b>Adaptive Probe Volumes</b> – automatyczne rozmieszczanie sond (Lighting > Light Probe System).\n\n" +
                "Pokój oświetlają wypiekane światła: czerwone z lewej, niebieskie z prawej. Kula 1 używa sond, kula 2 – nie.",
                "<b>Spacja</b> – sondy kuli 2 wł./wył.   <b>LPM</b> – pauza", "", statusWidth: 580f);
            Floor();
            Dark(0.03f);
            Cam(new Vector3(0f, 4.5f, -8.5f), new Vector3(0f, 1f, 0.5f));
            var room = Group("Pokoj");
            Box("Podloga", new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 7f), M_White, room);
            Box("Sciana_tyl", new Vector3(0f, 1.75f, 3.5f), new Vector3(10f, 3.5f, 0.1f), M_White, room);
            Box("Sciana_L", new Vector3(-5f, 1.75f, 0f), new Vector3(0.1f, 3.5f, 7f), M_Red, room);
            Box("Sciana_P", new Vector3(5f, 1.75f, 0f), new Vector3(0.1f, 3.5f, 7f), M_Blue, room);
            Box("Przegroda", new Vector3(0f, 1f, 1.8f), new Vector3(0.3f, 2f, 2.5f), M_White, room);
            MakeStatic(room.gameObject);
            var l1 = MakeLight("Lampa_czerwona", LightType.Point, new Vector3(-3.8f, 2.6f, 0f), Vector3.zero, new Color(1f, 0.25f, 0.2f), 12f, 8f);
            l1.lightmapBakeType = LightmapBakeType.Baked;
            var l2 = MakeLight("Lampa_niebieska", LightType.Point, new Vector3(3.8f, 2.6f, 0f), Vector3.zero, new Color(0.25f, 0.45f, 1f), 12f, 8f);
            l2.lightmapBakeType = LightmapBakeType.Baked;
            Bulb(l1);
            Bulb(l2);
            var probesGo = new GameObject("Light Probe Group");
            var group = probesGo.AddComponent<LightProbeGroup>();
            var pos = new List<Vector3>();
            for (int x = 0; x < 9; x++)
            for (int y = 0; y < 3; y++)
            for (int z = 0; z < 5; z++)
                pos.Add(new Vector3(-4.4f + x * 1.1f, 0.3f + y * 1.2f, -2.8f + z * 1.4f));
            group.probePositions = pos.ToArray();
            var a = Ball("Kula_1_z_sondami", new Vector3(-2f, 0.6f, 0f), 0.9f, M_White);
            var b = Ball("Kula_2_bez_sond", new Vector3(2f, 0.6f, 0f), 0.9f, M_White);
            b.GetComponent<Renderer>().lightProbeUsage = LightProbeUsage.Off;
            Label(a, "1 – Blend Probes", 0.8f, 14);
            Label(b, "2 – Light Probes: Off", 0.8f, 14);
            var demo = Manager<LightProbesDemo>();
            demo.withProbes = a.GetComponent<Renderer>();
            demo.withoutProbes = b.GetComponent<Renderer>();
            demo.center = new Vector3(0f, 0f, -0.3f);
            demo.radius = 3.4f;
        }

        // =====================================================================
        // 17 – WIELE ŚWIATEŁ
        // =====================================================================
        static void S17_ManyLights()
        {
            Begin("17 · Wiele świateł i wydajność (Forward+)",
                "Koszt świateł zależy od <b>ścieżki renderowania</b> (URP Renderer > Rendering Path):\n\n" +
                "• <b>Forward</b> – każdy obiekt liczy światła w swoim shaderze; limit świateł dodatkowych na obiekt " +
                "(URP Asset > Additional Lights > Per Object Limit, maks. 8) – nadmiarowe światła są pomijane,\n" +
                "• <b>Forward+</b> (ten projekt) – ekran dzielony na klastry, piksel liczy tylko światła swojego klastra; " +
                "brak limitu na obiekt, dobra skalowalność,\n" +
                "• <b>Deferred</b> – geometria zapisywana do G-buffera, oświetlenie w osobnym przebiegu.\n\n" +
                "Najdroższe są <b>cienie</b> (światło punktowe = 6 map cieni) i światła o dużym zasięgu (dotykają wielu pikseli). " +
                "Zasady: mały Range, cienie tylko tam, gdzie widać różnicę, oświetlenie wypiekane dla świateł nieruchomych, " +
                "emisja + Bloom zamiast prawdziwego światła dla drobnych źródeł.\n\n" +
                "Profiler: Window > Analysis > Profiler; Frame Debugger – liczba przebiegów renderowania.",
                "<b>Spacja</b> – +16 świateł   <b>LPM</b> – usuń   <b>PPM</b> – cienie świateł", "", statusWidth: 580f);
            Floor();
            Dark(0.03f, false);
            Sun.intensity = 0.1f;
            Cam(new Vector3(0f, 9f, -11f), new Vector3(0f, 0f, 0.5f));
            for (int x = 0; x < 6; x++)
            for (int z = 0; z < 4; z++)
                Prim(PrimitiveType.Cylinder, $"Slupek_{x}_{z}", new Vector3(-6.25f + x * 2.5f, 0.6f, -3.75f + z * 2.5f), new Vector3(0.5f, 0.6f, 0.5f), M_White);
            Manager<ManyLightsDemo>().bulbMaterial = UnlitMat("Zarowka_unlit", new Color(1f, 0.95f, 0.8f));
        }
    }
}
