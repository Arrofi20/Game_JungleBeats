using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GameController
{
    // =====================================================================
    //  LEVEL 1 - HUTAN BAMBU : tiru pola ketukan bambu (3, 4, lalu 5 ketukan)
    // =====================================================================
    int[] l1pat;

    IEnumerator Level1()
    {
        Level1Refs L = level1;
        On(L.gerbang, false);
        EleSetup(L.ibuGajah);

        hintText = "Bambu-bambu ini berbunyi \"tok, tok, tok\" dan menyala satu per satu. Ketuk bambu dengan urutan yang sama ya!";
        hintAct = () => L1Demo();
        SetProgress(3, 0);
        yield return FadeIn();
        yield return Say(hintText, Bubble.Monyet, "petunjuk_monyet");

        int r = 0;
        foreach (int len in new int[] { 3, 4, 5 })
        {
            l1pat = RandPattern(len, 4);
            yield return Wait(0.5f);
            yield return L1Demo();

            int idx = 0;
            while (idx < len)
            {
                yield return Choose(L.bambu);
                int i = lastPick;
                L1Light(i, true);
                L1Tok(i);
                StartCoroutine(L1Unlight(i, 0.26f));
                if (i == l1pat[idx])
                {
                    idx++;
                }
                else
                {
                    LoseHeart();
                    StartCoroutine(Shake(RT(L.bambu[i])));
                    if (hearts <= 0) yield break;
                    yield return Wait(0.7f);
                    yield return L1Demo();
                    idx = 0;
                }
            }
            r++;
            SetProgress(3, r);
            Sfx("suara_benar", 1f, 0.7f);
            yield return Wait(0.9f);
        }
    }

    void L1Light(int i, bool on)
    {
        Button b = level1.bambu[i];
        if (b == null) return;
        SetSpr(b, on ? "bambu_menyala" : "bambu");
        Glow(b, on);
    }

    void L1Tok(int i) { Sfx("ketukan_bambu", 0.85f + i * 0.12f); }

    IEnumerator L1Unlight(int i, float t)
    {
        yield return Wait(t);
        L1Light(i, false);
    }

    IEnumerator L1Demo()
    {
        foreach (int i in l1pat)
        {
            L1Light(i, true);
            L1Tok(i);
            yield return Wait(0.52f);
            L1Light(i, false);
            yield return Wait(0.23f);
        }
    }

    // =====================================================================
    //  LEVEL 2 - SUNGAI : 6 batu zigzag, 3 langkah x 2 batu (1 aman, 1 tidak)
    // =====================================================================
    Button[] l2act;
    int l2safe;

    IEnumerator Level2()
    {
        Level2Refs L = level2;
        On(L.gerbang, false);
        L.titikSeberang.GetComponent<Image>().enabled = false;   // penanda hanya terlihat di Editor
        EleSetup(L.ibuGajah);
        foreach (Button s in L.batu) s.interactable = false;
        SetReplay(L.tombolDengar, () => L2Hear());

        // letak batu aman diacak, tetapi ketiga langkah tidak boleh semuanya di sisi yang sama
        int[] safes = { Random.Range(0, 2), Random.Range(0, 2), Random.Range(0, 2) };
        if (safes[0] == safes[1] && safes[1] == safes[2]) safes[Random.Range(0, 3)] ^= 1;

        hintText = "Ada buaya di sungai! Di setiap langkah ada dua batu. Dengarkan suaranya: batu yang aman bunyinya merdu. Ketuk batu yang aman!";
        hintAct = () => L2Hear();
        SetProgress(3, 0);
        yield return FadeIn();
        yield return Say(hintText, Bubble.Monyet, "petunjuk_monyet");

        for (int r = 0; r < 3; r++)
        {
            l2safe = safes[r];
            l2act = new Button[] { L.batu[2 * r], L.batu[2 * r + 1] };
            foreach (Button a in l2act) a.interactable = true;
            yield return Wait(0.3f);
            yield return L2Hear();

            while (true)
            {
                yield return Choose(l2act);
                int i = lastPick;
                if (i == l2safe)
                {
                    SetSpr(l2act[i], "batu_benar");
                    Sfx("suara_benar");
                    // gajah melompat ke atas batu yang benar (titik pegang gajah = kaki, tengah-bawah)
                    Vector3[] sc = new Vector3[4];
                    RT(l2act[i]).GetWorldCorners(sc);                              // sc[1]=kiri-atas, sc[2]=kanan-atas
                    Vector2 sp = ToAnchored((sc[1] + sc[2]) / 2f) + new Vector2(0f, -28f);
                    StartCoroutine(Tween(ele, sp, 0.6f, true, 80f));
                    foreach (Button a in l2act) a.interactable = false;
                    break;
                }
                SetSpr(l2act[i], "batu_salah");
                l2act[i].interactable = false;
                StartCoroutine(Snap(L.buaya));
                LoseHeart();
                if (hearts <= 0) yield break;
                yield return Wait(0.5f);
            }
            SetProgress(3, r + 1);
            yield return Wait(1f);
        }

        // melompat ke rumput kanan (TitikSeberang) dan tetap di sana saat gerbang terbuka
        yield return Tween(ele, L.titikSeberang.anchoredPosition, 0.8f, true, 80f);
        yield return Wait(0.3f);
        keepPos = true;
    }

    IEnumerator L2Hear()
    {
        var order = new List<int> { 0, 1 };
        Shuf(order);
        foreach (int i in order)
        {
            Glow(l2act[i], true);
            Sfx(i == l2safe ? "batu_aman" : "batu_tidak_aman");
            yield return Wait(i == l2safe ? 0.9f : 0.55f);
            Glow(l2act[i], false);
            yield return Wait(0.25f);
        }
    }

    // =====================================================================
    //  LEVEL 3 - GOA : bedakan tetesan air dan gema hewan (5 suara)
    // =====================================================================
    string l3kind = "air";

    IEnumerator Level3()
    {
        Level3Refs L = level3;
        On(L.gerbang, false);
        EleSetup(L.ibuGajah);
        SetReplay(L.kartuSuara, () => L3Hear());

        // 5 suara: pasti ada kedua jenis, urutan acak
        var seq = new List<string> { "air", "air", "air", "gema", "gema", "gema" };
        Shuf(seq);
        seq = seq.GetRange(0, 5);
        if (!seq.Contains("air")) seq[0] = "air";
        if (!seq.Contains("gema")) seq[0] = "gema";

        hintText = "Di goa gelap ada dua macam suara: tetesan air atau gema hewan. Dengarkan baik-baik, lalu pilih yang sesuai!";
        hintAct = () => L3Hear();
        SetProgress(5, 0);
        yield return FadeIn();
        yield return Say(hintText, Bubble.Monyet, "petunjuk_monyet");

        var buttons = new Button[] { L.tombolAir, L.tombolGema };
        for (int r = 0; r < 5; r++)
        {
            l3kind = seq[r];
            yield return Wait(0.6f);
            yield return L3Hear();
            while (true)
            {
                yield return Choose(buttons);
                int i = lastPick;
                if ((i == 0 ? "air" : "gema") == l3kind)
                {
                    Sfx("suara_benar");
                    SetSpr(L.kartuSuara, l3kind == "air" ? "kartu_suara_air" : "kartu_suara_gema");
                    yield return Wait(1f);
                    SetSpr(L.kartuSuara, "kartu_suara");
                    break;
                }
                StartCoroutine(Shake(RT(buttons[i])));
                LoseHeart();
                if (hearts <= 0) yield break;
                yield return Wait(0.6f);
                yield return L3Hear();
            }
            SetProgress(5, r + 1);
        }
    }

    IEnumerator L3Hear()
    {
        Glow(level3.kartuSuara, true);
        Sfx(l3kind == "air" ? "tetesan_air" : "gema_hewan");
        yield return Wait(l3kind == "air" ? 0.65f : 2.3f);
        Glow(level3.kartuSuara, false);
    }

    // =====================================================================
    //  LEVEL 4 - SARANG HARIMAU : tiga tantangan berturut-turut dengan nyawa yang sama
    //  (1) kunci nada  (2) irama langkah + tanda STOP  (3) kartu suara
    // =====================================================================
    IEnumerator Level4()
    {
        Level4Refs L = level4;
        On(L.gerbang, false); On(L.faseNada, false); On(L.faseIrama, false); On(L.faseKartu, false);
        L.titikIbu.GetComponent<Image>().enabled = false;    // penanda hanya terlihat di Editor
        EleSetup(L.ibuGajah);
        baby = L.anakGajah;                                   // anak_gajah menghadap KIRI
        hasBabyHome = false;

        int startPhase = devPhase;
        devPhase = 0;
        SetProgress(3, 0);
        yield return FadeIn();

        if (startPhase < 1)
        {
            yield return Nada();
            if (hearts <= 0) yield break;
        }
        SetProgress(3, 1);

        if (startPhase < 2)
        {
            yield return Irama();
            if (hearts <= 0) yield break;
        }
        SetProgress(3, 2);

        yield return Cocok();
        if (hearts <= 0) yield break;
        SetProgress(3, 3);

        // akhir level: harimau pergi, IBU GAJAH berjalan menemui anak gajah (anak gajah diam), lalu ganti level
        Sfx("suara_benar");
        yield return Wait(0.6f);
        StartCoroutine(FadeGraphic(L.harimau.GetComponent<Image>(), 0.7f));
        yield return Wait(0.5f);
        yield return WalkTo(L.titikIbu.anchoredPosition, 2.4f);
        StartCoroutine(Hop(ele));
        StartCoroutine(Hop(baby));
        yield return Wait(1.4f);
    }

    IEnumerator PhaseSay(string text)
    {
        hintText = text;
        yield return Say(text, Bubble.Monyet, "petunjuk_monyet");
    }

    // ---------------------------------------------------------------------
    //  (1) KUNCI NADA : tiru urutan 4 nada
    // ---------------------------------------------------------------------
    int[] nPat;

    IEnumerator Nada()
    {
        Level4Refs L = level4;
        On(L.faseNada, true);
        nPat = RandPattern(4, 4);
        hintAct = () => NadaDemo();

        yield return PhaseSay("Pertama, kunci nada! Dengarkan nadanya, lalu ketuk tombol nada dengan urutan yang sama.");
        yield return Wait(0.3f);
        yield return NadaDemo();

        int idx = 0;
        while (idx < nPat.Length)
        {
            yield return Choose(L.nada);
            int i = lastPick;
            NadaLight(i, true);
            Sfx("nada_kunci_" + (i + 1));
            StartCoroutine(NadaUnlight(i, 0.35f));
            if (i == nPat[idx])
            {
                idx++;
            }
            else
            {
                LoseHeart();
                StartCoroutine(Shake(RT(L.kunci)));
                if (hearts <= 0) { On(L.faseNada, false); yield break; }
                yield return Wait(0.8f);
                yield return NadaDemo();
                idx = 0;
            }
        }
        L.kunci.sprite = Spr("kunci_terbuka");
        Sfx("suara_benar");
        yield return Wait(1.3f);
        On(L.faseNada, false);
    }

    void NadaLight(int i, bool on)
    {
        Button b = level4.nada[i];
        if (b == null) return;
        SetSpr(b, "tombol_nada_" + (i + 1) + (on ? "_menyala" : ""));
        Glow(b, on);
    }

    IEnumerator NadaUnlight(int i, float t) { yield return Wait(t); NadaLight(i, false); }

    IEnumerator NadaDemo()
    {
        foreach (int i in nPat)
        {
            NadaLight(i, true);
            Sfx("nada_kunci_" + (i + 1));
            yield return Wait(0.65f);
            NadaLight(i, false);
            yield return Wait(0.2f);
        }
    }

    // ---------------------------------------------------------------------
    //  (2) IRAMA : ketuk layar mengikuti langkah gajah, TAHAN saat ada tanda STOP
    // ---------------------------------------------------------------------
    IEnumerator Irama()
    {
        const int N = 8;
        const float I = 0.9f;                 // jarak antar langkah (detik)
        int[] stops = { 3, 6 };               // langkah ke-4 dan ke-7 adalah STOP
        Level4Refs L = level4;
        hintAct = null;

        yield return PhaseSay("Kedua, ikuti irama! Ketuk layar setiap kali ibu gajah melangkah. Tapi saat ada tanda STOP, tahan jarimu, jangan mengetuk!");

        On(L.faseIrama, true);
        On(L.tandaStopBesar, false);
        On(L.teksSiap, true);
        L.teksSiap.text = "Siap-siap...";

        float t0 = float.MaxValue;            // waktu langkah ke-0 (diisi setelah hitung mundur)
        var hit = new HashSet<int>();
        var err = new HashSet<int>();

        // penangkap ketukan layar penuh
        EventTrigger et = L.penangkap.GetComponent<EventTrigger>();
        if (et != null) et.triggers.Clear();
        AddTrigger(L.penangkap.gameObject, EventTriggerType.PointerDown, e =>
        {
            if (t0 > 1e9f) return;
            float t = Time.time;
            int k = Mathf.RoundToInt((t - t0) / I);
            if (k < 0 || k >= N || Mathf.Abs(t - (t0 + k * I)) > I * 0.5f) return;
            if (System.Array.IndexOf(stops, k) >= 0)
            {
                if (err.Add(k))
                {
                    LoseHeart();
                    StartCoroutine(Shake(L.tandaStopBesar));
                    L.slot[k].color = new Color(1f, 0.5f, 0.5f);
                }
            }
            else if (hit.Add(k))
            {
                Sfx("klik_tombol", 1f, 0.6f);
            }
        });

        yield return Wait(1.2f);
        t0 = Time.time + 2f * I + 0.3f;

        for (int k = -2; k < N; k++)
        {
            float beat = t0 + k * I;
            yield return new WaitUntil(() => Time.time >= beat);
            if (k == -2) L.teksSiap.text = "1 ... 2 ...";
            if (k == 0) On(L.teksSiap, false);
            SetFrame(Frames[((k % 4) + 4) % 4]);
            bool isStop = k >= 0 && System.Array.IndexOf(stops, k) >= 0;
            if (isStop)
            {
                On(L.tandaStopBesar, true);
                Sfx("tanda_stop");
            }
            else
            {
                On(L.tandaStopBesar, false);
                Sfx("langkah_gajah");
            }
            if (k >= 0) L.slot[k].sprite = Spr("penanda_irama_menyala");

            yield return new WaitUntil(() => Time.time >= beat + I * 0.5f);
            if (k >= 0)
            {
                if (!isStop && !hit.Contains(k))
                {
                    LoseHeart();
                    L.slot[k].color = new Color(1f, 0.5f, 0.5f);
                }
                else if (!err.Contains(k))
                {
                    L.slot[k].color = new Color(0.6f, 1f, 0.6f);
                }
                if (hearts <= 0) { On(L.faseIrama, false); yield break; }
            }
        }
        On(L.tandaStopBesar, false);
        SetFrame("ibu_gajah");
        Sfx("suara_benar");
        yield return Wait(1.2f);
        On(L.faseIrama, false);
    }

    // ---------------------------------------------------------------------
    //  (3) KARTU SUARA : satu tombol speaker membunyikan semua kartu secara acak.
    //      Kartu hanya terbuka (menampilkan gambar suaranya) saat dua kartu yang dipilih BENAR.
    // ---------------------------------------------------------------------
    string[] cOrder;
    bool[] cDone;

    static string SoundOf(string kind)
    {
        switch (kind)
        {
            case "air": return "tetesan_air";
            case "gema": return "gema_hewan";
            case "bambu": return "ketukan_bambu";
            default: return "batu_aman";
        }
    }

    static float DurOf(string kind)
    {
        switch (kind)
        {
            case "air": return 0.7f;
            case "gema": return 1.3f;     // gema dipotong 1,3 detik agar tidak terlalu lama
            case "bambu": return 0.45f;
            default: return 0.95f;
        }
    }

    IEnumerator Cocok()
    {
        Level4Refs L = level4;
        On(L.faseKartu, true);
        var kinds = new List<string> { "air", "gema", "bambu", "batu" };
        Shuf(kinds);
        kinds = kinds.GetRange(0, 3);
        var order = new List<string>(kinds);
        order.AddRange(kinds);
        Shuf(order);
        cOrder = order.ToArray();
        cDone = new bool[6];

        var cards = new Button[6];
        for (int i = 0; i < 6; i++)
        {
            cards[i] = L.kartu[i].tombol;
            cards[i].interactable = true;
            SetSpr(cards[i], "kartu_kosong");
            On(L.kartu[i].wajah, false);
            On(L.kartu[i].nomor, true);
        }
        SetReplay(L.tombolSpeaker, () => HearAll());
        hintAct = () => PairHint();

        yield return PhaseSay("Terakhir, cocokkan suara! Ketuk tombol speaker, semua kartu akan berbunyi bergantian. Pilih dua kartu yang suaranya sama!");
        yield return Wait(0.4f);
        yield return HearAll();

        int pairs = 0;
        while (pairs < 3)
        {
            int a, b;
            while (true) { yield return Choose(cards); a = lastPick; if (!cDone[a]) break; }
            Glow(cards[a], true);
            while (true) { yield return Choose(cards); b = lastPick; if (b != a && !cDone[b]) break; }
            Glow(cards[b], true);
            yield return Wait(0.45f);
            Glow(cards[a], false); Glow(cards[b], false);

            if (cOrder[a] == cOrder[b])
            {
                cDone[a] = cDone[b] = true;
                pairs++;
                Sfx("suara_benar");
                cards[a].interactable = false;
                cards[b].interactable = false;
                StartCoroutine(OpenCard(a));
                yield return OpenCard(b);
                yield return Wait(0.6f);
            }
            else
            {
                LoseHeart();
                StartCoroutine(Shake(RT(cards[a])));
                StartCoroutine(Shake(RT(cards[b])));
                if (hearts <= 0) { On(L.faseKartu, false); yield break; }
                yield return Wait(0.6f);
            }
        }
        yield return Wait(0.5f);
        On(L.faseKartu, false);
    }

    /// Membunyikan keenam kartu satu per satu dalam urutan acak (kartu menyala saat berbunyi).
    IEnumerator HearAll()
    {
        var idx = new List<int> { 0, 1, 2, 3, 4, 5 };
        Shuf(idx);
        foreach (int i in idx)
        {
            Glow(level4.kartu[i].tombol, true);
            AudioSource s = Sfx(SoundOf(cOrder[i]));
            if (cOrder[i] == "gema") AudioManager.I.StopAfter(s, 1.3f);
            yield return Wait(DurOf(cOrder[i]));
            Glow(level4.kartu[i].tombol, false);
            yield return Wait(0.25f);
        }
    }

    /// Bantuan monyet: dua kartu yang suaranya sama berbunyi berurutan (kartu TIDAK dibuka).
    IEnumerator PairHint()
    {
        int i0 = -1, j0 = -1;
        for (int i = 0; i < 6 && i0 < 0; i++) if (!cDone[i]) i0 = i;
        for (int j = 0; j < 6 && j0 < 0; j++) if (j != i0 && !cDone[j] && cOrder[j] == cOrder[i0]) j0 = j;
        if (i0 < 0 || j0 < 0) yield break;
        foreach (int i in new int[] { i0, j0 })
        {
            Glow(level4.kartu[i].tombol, true);
            AudioSource s = Sfx(SoundOf(cOrder[i]));
            if (cOrder[i] == "gema") AudioManager.I.StopAfter(s, 1.3f);
            yield return Wait(DurOf(cOrder[i]));
            Glow(level4.kartu[i].tombol, false);
            yield return Wait(0.25f);
        }
    }

    /// Membuka kartu (animasi membalik) dan menampilkan gambar suaranya.
    IEnumerator OpenCard(int i)
    {
        CardRefs c = level4.kartu[i];
        RectTransform rt = RT(c.tombol);
        float bs = BaseScale(rt);
        float t = 0f;
        while (t < 0.15f) { if (rt == null) yield break; t += Time.deltaTime; rt.localScale = new Vector3(bs * Mathf.Max(0f, 1f - t / 0.15f), bs, 1f); yield return null; }
        SetSpr(c.tombol, "kartu_benar");
        On(c.nomor, false);
        c.wajah.sprite = Spr("kartu_suara_" + cOrder[i]);
        On(c.wajah, true);
        t = 0f;
        while (t < 0.15f) { if (rt == null) yield break; t += Time.deltaTime; rt.localScale = new Vector3(bs * Mathf.Min(1f, t / 0.15f), bs, 1f); yield return null; }
        rt.localScale = new Vector3(bs, bs, 1f);
    }

    // =====================================================================
    //  LEVEL 5 - PERJALANAN PULANG : dialog harimau menyesal, lalu layar menang
    //  anak_gajah_1 menghadap KANAN; harimau tetap menghadap kiri (berhadapan dengan ibu & anak gajah)
    // =====================================================================
    IEnumerator Level5()
    {
        Level5Refs L = level5;
        EleSetup(L.ibuGajah);
        baby = L.anakGajah;
        yield return FadeIn();
        yield return Say("Maafkan aku, Ibu Gajah. Aku tidak seharusnya membawa anakmu pergi.", Bubble.Kanan);
        yield return Say("Tidak apa-apa. Yang penting anakku selamat.", Bubble.Kiri);
        yield return Say("Biar aku menjaga kalian berdua sampai tiba di rumah dengan selamat.", Bubble.Kanan);
        Sfx("suara_benar");
        StartCoroutine(Hop(ele));
        StartCoroutine(Hop(baby));
        yield return Wait(1.1f);
    }
}
