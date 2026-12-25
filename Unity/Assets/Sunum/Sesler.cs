using System.Collections.Generic;
using CatRoyal.Sunum.AnaEkran;
using UnityEngine;

namespace CatRoyal.Sunum
{
    /// <summary>
    /// Oyunun ses efektleri ve müziği. Sesler <c>Resources/Sesler/&lt;ad&gt;.wav</c> dosyalarından adıyla yüklenir
    /// (<c>Araclar/SesUret</c> üretir); dosya yoksa sessiz kalır. Efektler ve müzik ayarlardan ayrı ayrı açılıp
    /// kapanır. Aynı ses çok kısa arayla tekrar istenirse (bir sütunun taşları aynı anda oturur) bir kez çalınır.
    /// Kural içermez.
    /// </summary>
    public static class Sesler
    {
        public const string Patlama = "patlama";
        public const string Degistir = "degistir";
        public const string Gecersiz = "gecersiz";
        public const string Dusme = "dusme";
        public const string OzelDogdu = "ozel_dogdu";
        public const string Cizgi = "cizgi";
        public const string Bomba = "bomba";
        public const string Kure = "kure";
        public const string Gudumlu = "gudumlu";
        public const string Kombinasyon = "kombinasyon";
        public const string Engel = "engel";
        public const string Toplama = "toplama";
        public const string Karistir = "karistir";
        public const string Tik = "tik";
        public const string Para = "para";
        public const string Kazanma = "kazanma";
        public const string Kaybetme = "kaybetme";
        public const string Muzik = "muzik";

        /// <summary>Aynı sesin yeniden çalınması için en kısa ara (sn).</summary>
        private const float TekrarAraligi = 0.045f;

        private const int KanalSayisi = 14;
        private const float MuzikHacmi = 0.45f;

        private static readonly Dictionary<string, AudioClip> Klipler = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, float> SonCalinma = new Dictionary<string, float>();
        private static GameObject _kok;
        private static AudioSource[] _kanallar;
        private static AudioSource _muzik;
        private static AudioSource _dongu;
        private static int _siradaki;

        /// <summary>Kapalıyken hiçbir ses çalınmaz (testler kapatabilir).</summary>
        public static bool Etkin { get; set; } = true;

        /// <summary>Bir ses efekti çalar. <paramref name="perde"/> 1 = özgün perde.</summary>
        public static void Cal(string ad, float perde = 1f, float hacim = 1f)
        {
            if (!Etkin || !AnaEkranArayuzu.Ses || !Application.isPlaying)
            {
                return;
            }

            float simdi = Time.unscaledTime;
            if (SonCalinma.TryGetValue(ad, out float son) && simdi - son < TekrarAraligi)
            {
                return;
            }

            var klip = Klip(ad);
            if (klip == null || !Hazirla())
            {
                return;
            }

            SonCalinma[ad] = simdi;
            var kanal = BosKanal();
            kanal.clip = klip;
            kanal.pitch = Mathf.Clamp(perde, 0.25f, 3f);
            kanal.volume = Mathf.Clamp01(hacim);
            kanal.Play();
        }

        /// <summary>
        /// Sürekli bir ortam sesini (akan su, motor, vızıltı) verilen güçte çalar; her karede çağrılabilir. Aynı anda bir
        /// ortam sesi olur; ad değişince yenisi başlar.
        /// </summary>
        public static void DonguCal(string ad, float hacim, float perde = 1f)
        {
            if (!Etkin || !AnaEkranArayuzu.Ses || !Application.isPlaying)
            {
                DonguDur();
                return;
            }

            var klip = Klip(ad);
            if (klip == null || !Hazirla())
            {
                return;
            }

            if (_dongu.clip != klip || !_dongu.isPlaying)
            {
                _dongu.clip = klip;
                _dongu.Play();
            }

            _dongu.volume = Mathf.Clamp01(hacim);
            _dongu.pitch = Mathf.Clamp(perde, 0.25f, 3f);
        }

        /// <summary>Ortam sesini susturur.</summary>
        public static void DonguDur()
        {
            if (_dongu != null && _dongu.isPlaying)
            {
                _dongu.Stop();
            }
        }

        /// <summary>Müziği başlatır (zaten çalıyorsa sürer). Ayarda kapalıysa çalmaz.</summary>
        public static void MuzikCal()
        {
            if (!Etkin || !Application.isPlaying || !Hazirla())
            {
                return;
            }

            if (_muzik.clip == null)
            {
                _muzik.clip = Klip(Muzik);
            }

            AyarlariUygula();
        }

        /// <summary>Ayarlar değişti: müziği açar ya da susturur.</summary>
        public static void AyarlariUygula()
        {
            if (_muzik == null)
            {
                return;
            }

            bool calsin = Etkin && AnaEkranArayuzu.Muzik && _muzik.clip != null;
            if (calsin && !_muzik.isPlaying)
            {
                _muzik.Play();
            }
            else if (!calsin && _muzik.isPlaying)
            {
                _muzik.Pause();
            }
        }

        private static AudioClip Klip(string ad)
        {
            if (!Klipler.TryGetValue(ad, out var klip))
            {
                klip = Resources.Load<AudioClip>("Sesler/" + ad);
                Klipler[ad] = klip;
            }

            return klip;
        }

        private static bool Hazirla()
        {
            if (_kok != null)
            {
                return true;
            }

            _kok = new GameObject("Sesler");
            Object.DontDestroyOnLoad(_kok);
            _kanallar = new AudioSource[KanalSayisi];
            for (int i = 0; i < KanalSayisi; i++)
            {
                _kanallar[i] = Kanal();
            }

            _muzik = Kanal();
            _muzik.loop = true;
            _muzik.volume = MuzikHacmi;
            _muzik.priority = 0;
            _dongu = Kanal();
            _dongu.loop = true;
            return true;
        }

        private static AudioSource Kanal()
        {
            var kaynak = _kok.AddComponent<AudioSource>();
            kaynak.playOnAwake = false;
            kaynak.spatialBlend = 0f;
            return kaynak;
        }

        private static AudioSource BosKanal()
        {
            for (int i = 0; i < KanalSayisi; i++)
            {
                var kanal = _kanallar[(_siradaki + i) % KanalSayisi];
                if (!kanal.isPlaying)
                {
                    _siradaki = (_siradaki + i + 1) % KanalSayisi;
                    return kanal;
                }
            }

            // Hepsi doluysa en eskisi kesilir.
            var eski = _kanallar[_siradaki];
            _siradaki = (_siradaki + 1) % KanalSayisi;
            return eski;
        }
    }
}
