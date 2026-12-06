using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Serializable]
public class NamedSprite
{
    public string name;
    public Sprite sprite;
}

// ---------- Referensi objek tiap layar (diisi otomatis oleh JungleBeatsSceneBuilder, tetap tersimpan di scene) ----------
// Objek-objek ini bebas Anda geser/ubah ukuran/ganti nama: skrip memakai REFERENSI, bukan nama.
[Serializable] public class LevelBase { public RectTransform panel; public RectTransform ibuGajah; public RectTransform gerbang; }
[Serializable] public class Level1Refs : LevelBase { public Button[] bambu = new Button[4]; }
[Serializable] public class Level2Refs : LevelBase { public Button[] batu = new Button[6]; public RectTransform buaya; public Button tombolDengar; public RectTransform titikSeberang; }
[Serializable] public class Level3Refs : LevelBase { public Button kartuSuara, tombolAir, tombolGema; }
[Serializable] public class CardRefs { public Button tombol; public Text nomor; public Image wajah; }
[Serializable]
public class Level4Refs : LevelBase
{
    public RectTransform anakGajah, harimau, titikIbu, faseNada, faseIrama, faseKartu;
    public Image kunci;
    public Button[] nada = new Button[4];
    public Image[] slot = new Image[8];
    public RectTransform tandaStopBesar;
    public Text teksSiap;
    public Image penangkap;
    public CardRefs[] kartu = new CardRefs[6];
    public Button tombolSpeaker;
}
[Serializable] public class Level5Refs : LevelBase { public RectTransform anakGajah; }

/// Pengendali utama Jungle Beats. Semua objek (gambar, tombol, teks) adalah objek biasa di scene yang bisa
/// Anda geser dan ubah ukurannya di Editor. Skrip ini hanya mencari objek berdasarkan NAMA-nya,
/// jadi jangan mengganti nama objek. Level-level ada di GameController.Levels.cs (partial class).
public partial class GameController : MonoBehaviour
{
    // =====================================================================
    //  REFERENSI (diisi JungleBeatsSceneBuilder, tetap tersimpan di scene walau builder dihapus)
    // =====================================================================
    public List<NamedSprite> sprites = new List<NamedSprite>();
    public RectTransform stage;             // "Panggung" 1280x720
    public Image fade;                      // layar hitam untuk transisi
    public RectTransform panelMenu, panelCutscene, panelEnding;
    public RectTransform hud, dialogRoot, settingsPanel;
    public Level1Refs level1 = new Level1Refs();
    public Level2Refs level2 = new Level2Refs();
    public Level3Refs level3 = new Level3Refs();
    public Level4Refs level4 = new Level4Refs();
    public Level5Refs level5 = new Level5Refs();

    static readonly string[] Frames = { "ibu_gajah_jalan_1", "ibu_gajah_jalan_2", "ibu_gajah_jalan_3", "ibu_gajah_jalan_4" };
    static readonly string[] LvName = { "", "Hutan Bambu", "Sungai Berbuaya", "Goa Gelap", "Sarang Harimau", "Perjalanan Pulang" };
    enum Bubble { Monyet, Gagal, Kanan, Kiri }

    // ---------- status ----------
    Dictionary<string, Sprite> spriteMap;
    List<RectTransform> screens;
    RectTransform cur;                      // panel layar yang sedang tampil
    int level;
    int hearts = 3;
    int hintsLeft;
    int pick = -1;
    int lastPick;
    bool inputOn, hintOK, hintBusy, keepPos, dlgClosed;
    int devPhase;
    string hintText = "";
    Func<IEnumerator> hintAct;
    string levelResult;

    // ---------- gajah & anak gajah pada level yang sedang tampil ----------
    RectTransform ele, baby;
    Image eleImg;
    float eleK;                             // skala gambar gajah (mengikuti ukuran pose diam yang Anda atur)
    Vector2 eleHome, babyHome;
    bool hasBabyHome;

    // ---------- snapshot kondisi awal tiap panel (agar level bisa diulang) ----------
    class PanelSnap
    {
        public RectTransform rt; public bool active; public Vector2 pos, size; public Vector3 scale;
        public Image img; public Color color; public Sprite sprite;
        public Text txt; public string text; public Button btn; public bool interactable;
    }
    Dictionary<RectTransform, List<PanelSnap>> snaps = new Dictionary<RectTransform, List<PanelSnap>>();
    Dictionary<RectTransform, Vector3> baseScale = new Dictionary<RectTransform, Vector3>();

    // =====================================================================
    //  SIKLUS HIDUP
    // =====================================================================
    void Awake()
    {
        Application.targetFrameRate = 60;
        spriteMap = new Dictionary<string, Sprite>();
        foreach (NamedSprite s in sprites)
            if (s != null && s.sprite != null) spriteMap[s.name] = s.sprite;

        screens = new List<RectTransform> { panelMenu, panelCutscene, panelEnding };
        screens.AddRange(new RectTransform[] { level1.panel, level2.panel, level3.panel, level4.panel, level5.panel });
        foreach (RectTransform p in screens)
        {
            if (p == null)
            {
                Debug.LogError("Ada panel yang belum terhubung di GameController. Jalankan Tools > Jungle Beats > Bangun Scene.");
                return;
            }
            TakeSnap(p);
        }
        foreach (RectTransform p in screens) p.gameObject.SetActive(false);
        HideAllDialogs();
        settingsPanel.gameObject.SetActive(false);
        fade.color = new Color(0, 0, 0, 0);
        WireButtons();
    }

    void Start()
    {
        StartCoroutine(ShowMenu());
    }

#if UNITY_EDITOR
    // Tombol pintas Editor (klik dulu jendela Game): 1-5 = level, 6 = level 4 fase irama, 7 = level 4 fase kartu,
    // 8 = menu, 9 = layar menang.
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) DevJump(1, 0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) DevJump(2, 0);
        if (Input.GetKeyDown(KeyCode.Alpha3)) DevJump(3, 0);
        if (Input.GetKeyDown(KeyCode.Alpha4)) DevJump(4, 0);
        if (Input.GetKeyDown(KeyCode.Alpha5)) DevJump(5, 0);
        if (Input.GetKeyDown(KeyCode.Alpha6)) DevJump(4, 1);
        if (Input.GetKeyDown(KeyCode.Alpha7)) DevJump(4, 2);
        if (Input.GetKeyDown(KeyCode.Alpha8)) GoMenu();
        if (Input.GetKeyDown(KeyCode.Alpha9)) { StopAllCoroutines(); StartCoroutine(Ending()); }
    }

    void DevJump(int n, int phase)
    {
        StopAllCoroutines();
        inputOn = false; hintOK = false; hintBusy = false;
        devPhase = phase;
        HideAllDialogs();
        settingsPanel.gameObject.SetActive(false);
        fade.color = new Color(0, 0, 0, 0);
        StartCoroutine(RunLevel(n));
    }
#endif

    void LateUpdate()
    {
        var canvasRt = stage.parent as RectTransform;
        if (canvasRt == null) return;
        float s = Mathf.Min(canvasRt.rect.width / 1280f, canvasRt.rect.height / 720f);
        stage.localScale = new Vector3(s, s, 1f);
    }

    // =====================================================================
    //  PENCARIAN OBJEK & SPRITE
    // =====================================================================
    static RectTransform FindDeep(Transform root, string n)
    {
        if (root == null) return null;
        foreach (Transform c in root)
        {
            if (c.name == n) return c as RectTransform;
            RectTransform r = FindDeep(c, n);
            if (r != null) return r;
        }
        return null;
    }

    /// Objek dengan nama n di dalam panel yang sedang tampil.
    RectTransform O(string n)
    {
        RectTransform r = FindDeep(cur, n);
        if (r == null) Debug.LogError("Objek tidak ditemukan: " + (cur != null ? cur.name : "?") + "/" + n + " (jangan ganti nama objek)");
        return r;
    }

    RectTransform H(string n)
    {
        RectTransform r = FindDeep(hud, n);
        if (r == null) Debug.LogError("Objek HUD tidak ditemukan: " + n);
        return r;
    }

    /// Mengambil sprite dari daftar GameController berdasarkan nama file gambarnya.
    Sprite Spr(string name)
    {
        Sprite s;
        if (spriteMap.TryGetValue(name, out s)) return s;
        Debug.LogError("Sprite tidak ada di daftar GameController: " + name);
        return null;
    }

    /// Mengganti gambar pada objek (Button / Image / RectTransform) dengan sprite bernama.
    void SetSpr(Component c, string spriteName)
    {
        Image im = c.GetComponent<Image>();
        Sprite s = Spr(spriteName);
        if (im != null && s != null) im.sprite = s;
    }

    RectTransform RT(Component c) { return c.transform as RectTransform; }
    void On(Component c, bool on) { if (c != null) c.gameObject.SetActive(on); }

    /// Posisi dunia -> anchoredPosition pada layar yang sedang tampil (anchor kiri-atas).
    Vector2 ToAnchored(Vector3 world)
    {
        Vector3 local = cur.InverseTransformPoint(world);
        return new Vector2(local.x - cur.rect.xMin, local.y - cur.rect.yMax);
    }

    /// Tombol "dengar lagi": memutar ulang suara tanpa mengurangi jatah petunjuk.
    void SetReplay(Button b, Func<IEnumerator> f)
    {
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(() => { if (inputOn && hintOK) StartCoroutine(Replay(f)); });
    }

    void SetEnabled(RectTransform r, bool on)
    {
        Button b = r.GetComponent<Button>();
        if (b != null) b.interactable = on;
    }

    void Active(RectTransform r, bool on) { if (r != null) r.gameObject.SetActive(on); }

    void Click(RectTransform root, string n, UnityAction a)
    {
        RectTransform r = FindDeep(root, n);
        if (r == null) { Debug.LogError("Tombol tidak ditemukan: " + n); return; }
        Button b = r.GetComponent<Button>();
        if (b == null) { Debug.LogError("Objek " + n + " tidak punya komponen Button"); return; }
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(a);
    }

    void AddTrigger(GameObject go, EventTriggerType type, UnityAction<BaseEventData> cb)
    {
        EventTrigger et = go.GetComponent<EventTrigger>();
        if (et == null) et = go.AddComponent<EventTrigger>();
        et.triggers.Clear();
        var e = new EventTrigger.Entry();
        e.eventID = type;
        e.callback.AddListener(cb);
        et.triggers.Add(e);
    }

    AudioSource Sfx(string n, float pitch = 1f, float vol = 1f) { return AudioManager.I.Play(n, pitch, vol); }
    IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

    static void Shuf<T>(IList<T> a)
    {
        for (int i = a.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T tmp = a[i]; a[i] = a[j]; a[j] = tmp;
        }
    }

    static int[] RandPattern(int len, int n)
    {
        var p = new int[len];
        for (int i = 0; i < len; i++) p[i] = UnityEngine.Random.Range(0, n);
        return p;
    }

    // =====================================================================
    //  SNAPSHOT (menyimpan kondisi awal panel supaya level bisa diulang)
    // =====================================================================
    void TakeSnap(RectTransform p)
    {
        var list = new List<PanelSnap>();
        foreach (RectTransform rt in p.GetComponentsInChildren<RectTransform>(true))
        {
            if (rt == p) continue;
            var s = new PanelSnap();
            s.rt = rt; s.active = rt.gameObject.activeSelf;
            s.pos = rt.anchoredPosition; s.size = rt.sizeDelta; s.scale = rt.localScale;
            s.img = rt.GetComponent<Image>();
            if (s.img != null) { s.color = s.img.color; s.sprite = s.img.sprite; }
            s.txt = rt.GetComponent<Text>();
            if (s.txt != null) s.text = s.txt.text;
            s.btn = rt.GetComponent<Button>();
            if (s.btn != null) s.interactable = s.btn.interactable;
            baseScale[rt] = rt.localScale;
            list.Add(s);
        }
        snaps[p] = list;
    }

    void RestoreSnap(RectTransform p)
    {
        List<PanelSnap> list;
        if (!snaps.TryGetValue(p, out list)) return;
        foreach (PanelSnap s in list)
        {
            if (s.rt == null) continue;
            s.rt.gameObject.SetActive(s.active);
            s.rt.anchoredPosition = s.pos; s.rt.sizeDelta = s.size; s.rt.localScale = s.scale;
            if (s.img != null) { s.img.color = s.color; s.img.sprite = s.sprite; }
            if (s.txt != null) s.txt.text = s.text;
            if (s.btn != null) s.btn.interactable = s.interactable;
            Outline o = s.rt.GetComponent<Outline>();
            if (o != null) o.enabled = false;
        }
    }

    // =====================================================================
    //  ANIMASI SEDERHANA
    // =====================================================================
    IEnumerator FadeOut() { yield return FadeTo(1f, 0.3f); }
    IEnumerator FadeIn() { yield return FadeTo(0f, 0.3f); }
    IEnumerator FadeTo(float target, float dur)
    {
        float from = fade.color.a, t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            fade.color = new Color(0, 0, 0, Mathf.Lerp(from, target, t / dur));
            yield return null;
        }
        fade.color = new Color(0, 0, 0, target);
    }

    /// Menggerakkan objek ke posisi tujuan. arc > 0 membuat gerakan melompat (busur ke atas).
    IEnumerator Tween(RectTransform r, Vector2 to, float dur, bool ease = true, float arc = 0f)
    {
        if (r == null) yield break;
        Vector2 from = r.anchoredPosition;
        float t = 0f;
        while (t < dur)
        {
            if (r == null) yield break;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float e = ease ? Mathf.SmoothStep(0f, 1f, k) : k;
            Vector2 p = Vector2.Lerp(from, to, e);
            p.y += Mathf.Sin(k * Mathf.PI) * arc;
            r.anchoredPosition = p;
            yield return null;
        }
        if (r != null) r.anchoredPosition = to;
    }

    IEnumerator Hop(RectTransform r)
    {
        if (r == null) yield break;
        yield return Tween(r, r.anchoredPosition, 0.55f, false, 70f);
    }

    IEnumerator Shake(RectTransform r)
    {
        if (r == null) yield break;
        Vector2 p = r.anchoredPosition;
        float t = 0f;
        while (t < 0.4f)
        {
            if (r == null) yield break;
            t += Time.deltaTime;
            r.anchoredPosition = p + new Vector2(Mathf.Sin(t * 60f) * 9f * (1f - t / 0.4f), 0f);
            yield return null;
        }
        if (r != null) r.anchoredPosition = p;
    }

    IEnumerator Snap(RectTransform r)
    {
        if (r == null) yield break;
        yield return Tween(r, r.anchoredPosition, 0.5f, false, 50f);
    }

    float BaseScale(RectTransform r)
    {
        Vector3 v;
        return baseScale.TryGetValue(r, out v) ? v.x : 1f;
    }

    void Glow(Component c, bool on)
    {
        if (c == null) return;
        RectTransform r = RT(c);
        float b = BaseScale(r);
        float sc = on ? b * 1.18f : b;
        r.localScale = new Vector3(sc, sc, 1f);
        Outline o = r.GetComponent<Outline>();
        if (on && o == null)
        {
            o = r.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 0.96f, 0.6f, 0.9f);
            o.effectDistance = new Vector2(6f, -6f);
        }
        if (o != null) o.enabled = on;
    }

    // =====================================================================
    //  GAJAH (ukuran tiap pose dihitung dari ukuran pose diam yang Anda atur)
    // =====================================================================
    void EleSetup(RectTransform ibuGajah)
    {
        ele = ibuGajah;
        eleImg = ele.GetComponent<Image>();
        Sprite idle = Spr("ibu_gajah");
        eleK = ele.sizeDelta.x / idle.rect.width;
        eleHome = ele.anchoredPosition;
        keepPos = false;
        baby = null; hasBabyHome = false;
    }

    void SetFrame(string name)
    {
        if (ele == null) return;
        Sprite s = Spr(name);
        if (s == null) return;
        eleImg.sprite = s;
        ele.sizeDelta = s.rect.size * eleK;
    }

    /// Ibu gajah berjalan (animasi langkah + suara) ke titik target (anchoredPosition kaki), lalu berdiri diam.
    IEnumerator WalkTo(Vector2 target, float seconds)
    {
        StartCoroutine(Tween(ele, target, seconds, false));
        float t0 = Time.time;
        int f = 0;
        while (Time.time - t0 < seconds)
        {
            SetFrame("ibu_gajah_jalan_" + (f % 4 + 1));
            if (f % 2 == 0) Sfx("langkah_gajah", 1f, 0.7f);
            f++;
            yield return new WaitForSeconds(0.175f);
        }
        SetFrame("ibu_gajah");
    }

    /// Memudarkan sebuah gambar sampai tak terlihat.
    IEnumerator FadeGraphic(Graphic g, float seconds)
    {
        if (g == null) yield break;
        Color c = g.color;
        float t = 0f;
        while (t < seconds)
        {
            if (g == null) yield break;
            t += Time.deltaTime;
            g.color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, 0f, t / seconds));
            yield return null;
        }
        if (g != null) g.gameObject.SetActive(false);
    }

    IEnumerator WalkOut(float seconds)
    {
        float halfW = ele.sizeDelta.x * ele.localScale.x / 2f;
        StartCoroutine(Tween(ele, new Vector2(1340f + halfW, ele.anchoredPosition.y), seconds, false));
        float t0 = Time.time;
        int f = 0;
        while (Time.time - t0 < seconds)
        {
            SetFrame(Frames[f % 4]);
            if (f % 2 == 0) Sfx("langkah_gajah", 1f, 0.7f);
            f++;
            yield return new WaitForSeconds(0.175f);
        }
    }

    // =====================================================================
    //  HUD
    // =====================================================================
    void ConfigHud(bool game, bool pill, bool menuBtn)
    {
        hud.gameObject.SetActive(true);
        foreach (string n in new string[] { "Nyawa1", "Nyawa2", "Nyawa3", "TombolMonyet", "LencanaJatah", "TeksJatah" })
            Active(H(n), game);
        Active(H("KotakLevel"), pill);
        Active(H("Titik3"), false);
        Active(H("Titik5"), false);
        Active(H("TombolMenu"), menuBtn);
        UpdMusicIcons();
        if (pill)
        {
            RectTransform t = FindDeep(H("KotakLevel"), "Teks");
            if (t != null) t.GetComponent<Text>().text = "Level " + level + " - " + LvName[level];
        }
        if (game) { UpdHearts(); UpdHint(); }
    }

    void UpdMusicIcons()
    {
        string sp = AudioManager.I.musicOn ? "tombol_musik_hidup" : "tombol_musik_mati";
        SetSpr(H("TombolMusik"), sp);
        RectTransform m = FindDeep(settingsPanel, "TombolMusik");
        if (m != null) SetSpr(m, sp);
    }

    void ToggleMusic()
    {
        Sfx("klik_tombol");
        AudioManager.I.SetMusic(!AudioManager.I.musicOn);
        UpdMusicIcons();
    }

    void UpdHearts()
    {
        for (int i = 0; i < 3; i++) SetSpr(H("Nyawa" + (i + 1)), i < hearts ? "hati_penuh" : "hati_kosong");
    }

    void LoseHeart()
    {
        if (hearts > 0)
        {
            hearts--;
            UpdHearts();
            if (hearts < 3) StartCoroutine(Shake(H("Nyawa" + (hearts + 1))));
        }
        Sfx("suara_salah", 1f, 0.8f);
    }

    void UpdHint()
    {
        FindDeep(hud, "TeksJatah").GetComponent<Text>().text = hintsLeft.ToString();
        H("TombolMonyet").GetComponent<Image>().color = hintsLeft > 0 ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
    }

    /// total = jumlah titik (3 atau 5), done = jumlah yang sudah terisi.
    void SetProgress(int total, int done)
    {
        RectTransform t3 = H("Titik3"), t5 = H("Titik5");
        RectTransform use = total == 5 ? t5 : t3;
        Active(t3, use == t3);
        Active(t5, use == t5);
        for (int i = 0; i < total; i++)
        {
            RectTransform d = FindDeep(use, "Dot" + (i + 1));
            if (d != null) SetSpr(d, i < done ? "titik_progres_isi" : "titik_progres_kosong");
        }
    }

    // =====================================================================
    //  DIALOG & PETUNJUK MONYET
    // =====================================================================
    static string DlgName(Bubble d)
    {
        switch (d)
        {
            case Bubble.Gagal: return "DialogGagal";
            case Bubble.Kanan: return "DialogKanan";
            case Bubble.Kiri: return "DialogKiri";
            default: return "DialogMonyet";
        }
    }

    void HideAllDialogs()
    {
        foreach (Transform c in dialogRoot) c.gameObject.SetActive(false);
    }

    /// Menampilkan dialog sampai pemain mengetuk kotaknya.
    IEnumerator Say(string text, Bubble v = Bubble.Monyet, string snd = null)
    {
        RectTransform d = FindDeep(dialogRoot, DlgName(v));
        HideAllDialogs();
        Text tx = FindDeep(d, "Teks").GetComponent<Text>();
        tx.text = text;
        tx.resizeTextForBestFit = true;
        tx.resizeTextMinSize = 14;
        tx.resizeTextMaxSize = text.Length > 130 ? 21 : (text.Length > 90 ? 23 : 26);
        dlgClosed = false;
        d.gameObject.SetActive(true);
        if (snd != null) Sfx(snd);
        yield return new WaitUntil(() => dlgClosed);
        d.gameObject.SetActive(false);
        Sfx("klik_tombol");
    }

    void OnMonkey()
    {
        if (hintBusy || !hintOK || level > 4) return;
        if (hintsLeft <= 0)
        {
            StartCoroutine(Shake(H("TeksJatah")));
            return;
        }
        StartCoroutine(HintRoutine());
    }

    IEnumerator HintRoutine()
    {
        hintsLeft--;
        UpdHint();
        hintBusy = true;
        bool was = inputOn;
        inputOn = false;
        yield return Say(hintText, Bubble.Monyet, "petunjuk_monyet");
        if (hintAct != null) yield return hintAct();
        inputOn = was;
        hintBusy = false;
    }

    /// Menunggu pemain mengetuk salah satu tombol di daftar. Hasilnya ada di lastPick.
    IEnumerator Choose(Button[] els)
    {
        pick = -1;
        for (int i = 0; i < els.Length; i++)
        {
            int idx = i;
            Button b = els[i];
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() =>
            {
                if (!inputOn) return;
                Sfx("klik_tombol", 1f, 0.5f);
                inputOn = false; hintOK = false;
                pick = idx;
            });
        }
        inputOn = true; hintOK = true;
        yield return new WaitUntil(() => pick >= 0);
        lastPick = pick;
        pick = -1;
    }

    /// Dipakai tombol "dengar lagi": memutar ulang suara tanpa mengurangi jatah petunjuk.
    IEnumerator Replay(Func<IEnumerator> f)
    {
        inputOn = false;
        yield return f();
        inputOn = true;
    }

    // =====================================================================
    //  GERBANG RINTANGAN (transisi antar level)
    // =====================================================================
    RectTransform CurrentGate()
    {
        switch (level)
        {
            case 1: return level1.gerbang;
            case 2: return level2.gerbang;
            case 3: return level3.gerbang;
            default: return level4.gerbang;
        }
    }

    IEnumerator Gate(bool ok)
    {
        RectTransform g = CurrentGate();
        // sembunyikan semua objek tantangan, sisakan latar ("Latar"), gajah, anak gajah, dan gerbang
        foreach (Transform c in cur)
        {
            if (c == g || c == ele || c == baby || c.name == "Latar") continue;
            c.gameObject.SetActive(false);
        }
        yield return Wait(0.3f);

        if (!keepPos) ele.anchoredPosition = eleHome;
        SetFrame("ibu_gajah");
        if (baby != null && hasBabyHome) baby.anchoredPosition = babyHome;

        g.gameObject.SetActive(true);
        SetSpr(g, "rintangan_tertutup");
        if (ok)
        {
            Sfx("suara_benar");
            yield return Wait(0.9f);
            SetSpr(g, "rintangan_terbuka");
            Sfx("rintangan_terbuka");
            yield return Wait(1.3f);
            yield return WalkOut(keepPos ? 1.3f : 2.8f);
        }
        else
        {
            Sfx("suara_salah", 1f, 0.8f);
            StartCoroutine(Shake(g));
            yield return Wait(0.8f);
        }
    }

    // =====================================================================
    //  MENU, PENGATURAN, KELUAR
    // =====================================================================
    void WireButtons()
    {
        Click(panelMenu, "TombolMulai", () => { Sfx("klik_tombol"); StartGame(); });
        Click(panelMenu, "TombolPengaturan", () => { Sfx("klik_tombol"); OpenSettings(); });
        Click(panelMenu, "TombolKeluar", () => { Sfx("klik_tombol"); QuitGame(); });
        Click(panelEnding, "TombolMainLagi", () => { Sfx("klik_tombol"); StartGame(); });
        Click(panelEnding, "TombolMenuUtama", () => { Sfx("klik_tombol"); GoMenu(); });
        Click(hud, "TombolMonyet", OnMonkey);
        Click(hud, "TombolMusik", ToggleMusic);
        Click(hud, "TombolMenu", () => { Sfx("klik_tombol"); GoMenu(); });
        Click(settingsPanel, "TombolMusik", ToggleMusic);
        Click(settingsPanel, "TombolSelesai", () => { Sfx("klik_tombol"); settingsPanel.gameObject.SetActive(false); });

        RectTransform sl = FindDeep(settingsPanel, "Slider");
        if (sl != null)
        {
            Slider slider = sl.GetComponent<Slider>();
            slider.onValueChanged.AddListener(v => { if (AudioManager.I != null) AudioManager.I.sfxVolume = v; });
            AddTrigger(sl.gameObject, EventTriggerType.PointerUp, e => Sfx("suara_benar"));
        }
        foreach (Transform d in dialogRoot)
        {
            RectTransform k = FindDeep(d, "Kotak");
            if (k != null) Click(d as RectTransform, "Kotak", () => { dlgClosed = true; });
        }
    }

    void OpenSettings()
    {
        UpdMusicIcons();
        RectTransform sl = FindDeep(settingsPanel, "Slider");
        if (sl != null) sl.GetComponent<Slider>().SetValueWithoutNotify(AudioManager.I.sfxVolume);
        settingsPanel.gameObject.SetActive(true);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void GoMenu()
    {
        StopAllCoroutines();
        inputOn = false; hintOK = false; hintBusy = false;
        fade.color = new Color(0, 0, 0, 0);
        HideAllDialogs();
        settingsPanel.gameObject.SetActive(false);
        StartCoroutine(ShowMenu());
    }

    // =====================================================================
    //  PINDAH LAYAR
    // =====================================================================
    IEnumerator GoScreen(RectTransform p, bool game, bool pill, bool menuBtn)
    {
        yield return FadeOut();
        inputOn = false; hintOK = false;
        HideAllDialogs();
        foreach (RectTransform s in screens) s.gameObject.SetActive(s == p);
        RestoreSnap(p);
        cur = p;
        ConfigHud(game, pill, menuBtn);
    }

    IEnumerator ShowMenu()
    {
        level = 0;
        yield return GoScreen(panelMenu, false, false, false);
        yield return FadeIn();
    }

    // =====================================================================
    //  ALUR PERMAINAN
    // =====================================================================
    void StartGame()
    {
        StopAllCoroutines();
        settingsPanel.gameObject.SetActive(false);
        hearts = 3;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return Cutscene();
        int lvl = 1;
        while (lvl <= 5)
        {
            yield return RunLevel(lvl);
            if (levelResult == "fail")
            {
                yield return Say("Rintangannya belum terbuka karena nyawanya habis. Tidak apa-apa, yuk coba lagi pelan-pelan!", Bubble.Gagal, "petunjuk_monyet");
                continue;
            }
            lvl++;
        }
        yield return Ending();
    }

    IEnumerator Cutscene()
    {
        level = 0;
        yield return GoScreen(panelCutscene, false, false, true);
        EleSetup(O("IbuGajah"));
        yield return FadeIn();
        yield return Say("Anak gajah diculik harimau! Aku harus menyelamatkannya... tapi hutan bambu ini sangat rapat.", Bubble.Kiri);
        yield return Say("Tunggu, Ibu Gajah! Aku tahu rahasia hutan ini. Semua rintangan akan terbuka kalau kamu berhasil melewati tantangannya.", Bubble.Monyet, "petunjuk_monyet");
        yield return Say("Aku akan membantumu. Ayo kita mulai dari hutan bambu!", Bubble.Monyet, "petunjuk_monyet");
    }

    IEnumerator RunLevel(int n)
    {
        level = n;
        hearts = 3;
        hintsLeft = (n == 4) ? 3 : 2;
        hintOK = false; hintAct = null; hintText = "";
        RectTransform[] lp = { level1.panel, level2.panel, level3.panel, level4.panel, level5.panel };
        yield return GoScreen(lp[n - 1], n <= 4, true, true);

        switch (n)
        {
            case 1: yield return Level1(); break;
            case 2: yield return Level2(); break;
            case 3: yield return Level3(); break;
            case 4: yield return Level4(); break;
            case 5: yield return Level5(); break;
        }

        if (hearts <= 0)
        {
            if (n <= 4) yield return Gate(false);
            levelResult = "fail";
            yield break;
        }
        if (n <= 3) yield return Gate(true);
        levelResult = "win";
    }

    IEnumerator Ending()
    {
        level = 0;
        yield return GoScreen(panelEnding, false, false, true);
        yield return FadeIn();
        Sfx("menang");
    }
}