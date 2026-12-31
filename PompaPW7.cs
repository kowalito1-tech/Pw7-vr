using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;

// Model pogladowy PW.7.13-14. Wymiary oszacowane z przekroju (w mm).
public class PompaPW7 : MonoBehaviour
{
    class Czesc { public Transform t; public Vector3 baza, rozsun; }
    class Pierscien { public MeshFilter mf; public float r0, r1, x0, x1, cy; }

    readonly List<Czesc> czesci = new List<Czesc>();
    readonly List<Pierscien> korpusy = new List<Pierscien>();
    readonly List<Transform> wirujace = new List<Transform>();
    readonly List<Transform> opisy = new List<Transform>();
    bool rozlozona, przekroj = true, obroty = true, etykiety = true;
    bool bylA, bylB, bylX, bylY;
    float k;

    const float Ecc = -37f;   // mimosrod korpusu wzgledem walu
    const float S = 0.001f;   // mm -> m

    void Start()
    {
        var zeliwo = Mat(new Color(0.25f, 0.4f, 0.55f));
        var stal = Mat(new Color(0.75f, 0.75f, 0.78f));
        var braz = Mat(new Color(0.75f, 0.55f, 0.25f));
        var guma = Mat(new Color(0.15f, 0.15f, 0.15f));
        var czerw = Mat(new Color(0.7f, 0.2f, 0.15f));

        // Wal
        var wal = Grupa("Wał", Vector3.zero, new Vector3(0, -450, 0), 80);
        Pierscien3D(wal, 0, 30, -605, 710, 0, stal, false);
        Pierscien3D(wal, 30, 50, -300, 300, 0, stal, false);
        wirujace.Add(wal);

        Pierscien3D(Grupa("Element dystansowy (korpus)", Vector3.zero, new Vector3(0, 550, 0), 270),
            245, 265, -175, 175, Ecc, zeliwo, true);

        Pierscien3D(Grupa("Tarcza rozdzielcza", Vector3.zero, new Vector3(0, 0, -500), 230),
            55, 245, -9, 9, Ecc, braz, true);

        foreach (int s in new[] { -1, 1 })
        {
            string str = s < 0 ? " L" : " P";

            var wirnik = Grupa("Wirnik" + str, new Vector3(s * 88, 0, 0), new Vector3(s * 130, 0, 0), 215);
            Pierscien3D(wirnik, 50, 85, -78, 78, 0, braz, false);
            for (int i = 0; i < 18; i++)
            {
                var l = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                l.SetParent(wirnik, false);
                var q = Quaternion.Euler(i * 20, 0, 0);
                l.localRotation = q;
                l.localPosition = q * new Vector3(0, 139 * S, 0);
                l.localScale = new Vector3(156, 110, 8) * S;
                l.GetComponent<Renderer>().material = braz;
            }
            wirujace.Add(wirnik);

            Para("Człon ssąco-tłoczny" + str, s, 167, 185, 55, 255, Ecc, 300, 270, stal);
            Para("Kadłub pompy" + str, s, 185, 295, 230, 255, Ecc, 450, 300, zeliwo);
            Para("", s, 275, 295, 60, 230, 0, 450, 0, zeliwo);
            Para("Obudowa uszczelnienia" + str, s, 295, 345, 58, 110, 0, 600, 150, zeliwo);
            Para("Uszczelnienie" + str, s, 300, 335, 32, 55, 0, 730, 110, guma);
            Para("Dławnica" + str, s, 345, 370, 35, 75, 0, 840, 180, czerw);
            Para("Obudowa łożyska" + str, s, 390, 460, 70, 105, 0, 960, 140, zeliwo);
            Para("Łożysko" + str, s, 400, 445, 30, 70, 0, 1090, 100, stal);
            Para("Pokrywa łożyska" + str, s, 460, 480, 32, 110, 0, 1200, 160, czerw);
        }

        // Kolektor (uproszczony)
        var kol = Grupa("Kolektor", Vector3.zero, new Vector3(0, 900, 0), 460);
        Klocek(kol, new Vector3(0, 370, 0), new Vector3(460, 90, 180), zeliwo);
        Klocek(kol, new Vector3(-190, 285, 0), new Vector3(90, 90, 130), zeliwo);
        Klocek(kol, new Vector3(190, 285, 0), new Vector3(90, 90, 130), zeliwo);

        // Pierscien wodny
        var woda = new Material(Shader.Find("Sprites/Default"));
        woda.color = new Color(0.2f, 0.6f, 1f, 0.3f);
        var w = Grupa("Pierścień wodny", Vector3.zero, new Vector3(0, 0, 500), -260);
        Pierscien3D(w, 130, 243, -165, -11, Ecc, woda, true);
        Pierscien3D(w, 130, 243, 11, 165, Ecc, woda, true);
    }

    void Update()
    {
        var p = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        var lw = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        var kb = Keyboard.current;

        if (Klik(p, UnityEngine.XR.CommonUsages.primaryButton, ref bylA) || (kb != null && kb.eKey.wasPressedThisFrame))
            rozlozona = !rozlozona;
        if (Klik(p, UnityEngine.XR.CommonUsages.secondaryButton, ref bylB) || (kb != null && kb.cKey.wasPressedThisFrame))
        {
            przekroj = !przekroj;
            foreach (var r in korpusy) r.mf.mesh = Siatka(r, przekroj ? 270 : 360);
        }
        if (Klik(lw, UnityEngine.XR.CommonUsages.primaryButton, ref bylX) || (kb != null && kb.rKey.wasPressedThisFrame))
            obroty = !obroty;
        if (Klik(lw, UnityEngine.XR.CommonUsages.secondaryButton, ref bylY) || (kb != null && kb.oKey.wasPressedThisFrame))
        {
            etykiety = !etykiety;
            foreach (var o in opisy) o.gameObject.SetActive(etykiety);
        }

        k = Mathf.MoveTowards(k, rozlozona ? 1 : 0, Time.deltaTime);
        foreach (var c in czesci) c.t.localPosition = c.baza + c.rozsun * k;
        if (obroty) foreach (var t in wirujace) t.Rotate(90 * Time.deltaTime, 0, 0, Space.Self);

        var cam = Camera.main;
        if (cam)
            foreach (var o in opisy)
            {
                // opis nie obraca sie razem z wirnikiem
                var rodzic = o.parent;
                float y = float.Parse(o.name) * S;
                o.position = rodzic.position + transform.up * y;
                o.rotation = Quaternion.LookRotation(o.position - cam.transform.position);
            }
    }

    bool Klik(UnityEngine.XR.InputDevice d, InputFeatureUsage<bool> u, ref bool byl)
    {
        d.TryGetFeatureValue(u, out bool jest);
        bool klik = jest && !byl;
        byl = jest;
        return klik;
    }

    Material Mat(Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        return m;
    }

    Transform Grupa(string nazwa, Vector3 baza, Vector3 rozsun, float yOpisu)
    {
        var t = new GameObject(nazwa).transform;
        t.SetParent(transform, false);
        t.localPosition = baza * S;
        czesci.Add(new Czesc { t = t, baza = baza * S, rozsun = rozsun * S });
        if (nazwa == "") return t;

        var o = new GameObject(yOpisu.ToString());
        o.transform.SetParent(t, false);
        var tm = o.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.text = nazwa;
        tm.fontSize = 60;
        tm.characterSize = 0.003f;
        tm.anchor = TextAnchor.MiddleCenter;
        o.GetComponent<MeshRenderer>().material = font.material;
        opisy.Add(o.transform);
        return t;
    }

    // Para czesci po obu stronach walu (s = -1 lewa, 1 prawa)
    void Para(string n, int s, float x0, float x1, float r0, float r1, float cy,
              float rozsun, float yOpisu, Material m)
    {
        float sr = s * (x0 + x1) / 2, pol = (x1 - x0) / 2;
        var g = Grupa(n, new Vector3(sr, 0, 0), new Vector3(s * rozsun, 0, 0), yOpisu);
        Pierscien3D(g, r0, r1, -pol, pol, cy, m, true);
    }

    void Klocek(Transform rodzic, Vector3 poz, Vector3 rozmiar, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        c.SetParent(rodzic, false);
        c.localPosition = poz * S;
        c.localScale = rozmiar * S;
        c.GetComponent<Renderer>().material = m;
    }

    void Pierscien3D(Transform rodzic, float r0, float r1, float x0, float x1, float cy,
                     Material m, bool tniety)
    {
        var go = new GameObject("pierscien");
        go.transform.SetParent(rodzic, false);
        var p = new Pierscien { mf = go.AddComponent<MeshFilter>(), r0 = r0, r1 = r1, x0 = x0, x1 = x1, cy = cy };
        go.AddComponent<MeshRenderer>().material = m;
        p.mf.mesh = Siatka(p, tniety ? 270 : 360);
        if (tniety) korpusy.Add(p);
    }

    Mesh Siatka(Pierscien p, float kat)
    {
        var v = new List<Vector3>();
        var tr = new List<int>();
        Vector3 P(float x, float r, float a)
        {
            a *= Mathf.Deg2Rad;
            return new Vector3(x, p.cy + r * Mathf.Cos(a), r * Mathf.Sin(a)) * S;
        }
        void Sciana(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            // obie strony, kazda z wlasnymi normalnymi
            int i = v.Count;
            v.AddRange(new[] { a, b, c, d, a, b, c, d });
            tr.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3,
                                i + 4, i + 6, i + 5, i + 4, i + 7, i + 6 });
        }
        const int N = 48;
        for (int i = 0; i < N; i++)
        {
            float a = kat * i / N, b = kat * (i + 1) / N;
            Sciana(P(p.x0, p.r1, a), P(p.x1, p.r1, a), P(p.x1, p.r1, b), P(p.x0, p.r1, b));
            Sciana(P(p.x0, p.r0, a), P(p.x1, p.r0, a), P(p.x1, p.r0, b), P(p.x0, p.r0, b));
            Sciana(P(p.x0, p.r0, a), P(p.x0, p.r1, a), P(p.x0, p.r1, b), P(p.x0, p.r0, b));
            Sciana(P(p.x1, p.r0, a), P(p.x1, p.r1, a), P(p.x1, p.r1, b), P(p.x1, p.r0, b));
        }
        if (kat < 360)
            foreach (float a in new[] { 0f, kat })
                Sciana(P(p.x0, p.r0, a), P(p.x1, p.r0, a), P(p.x1, p.r1, a), P(p.x0, p.r1, a));

        var mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(tr, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
