# Tarz denemeleri

Her prompt aynı içeriği üretir: ana karakter (üç poz), mini oyundan bir kedi jetonu ve üç taş. Böylece tarzlar
yan yana adil karşılaştırılır. Her birini Gemini'de **yeni bir sohbette** üret. Beğendiğin tarzın "Stil" bloğu
`stil.md` dosyasına geçer.

Ortak içerik (her prompt'un sonunda aynı):

```
Content of the image (character concept sheet for a mobile puzzle game, light neutral grey background):
- Top row, three poses of the same main character: a young ginger tabby cat princess with big green eyes,
  a small golden crown slightly tilted, and a short red cape. Pose 1: standing and waving. Pose 2: cheering
  with both paws up. Pose 3: sad, ears down.
- Bottom row, four game pieces side by side: a round token with a sleepy kitten inside, a red ball of yarn,
  a blue fish, a purple paw print.
- No text, no logos, no watermarks of other brands. Original character design.
```

---

## 1. Şeker çizgi film (denendi, beğenilmedi)

```
Art style: bright, saturated casual mobile game style; soft cel shading with one highlight and one shadow tone;
rounded chunky shapes; thick dark-brown outlines; light from the top-left; clean vector-like rendering, no texture.
```

## 2. Yumuşak 3D oyuncak — önceden seçildi, sonra bırakıldı (19.12.2026, `stil.md` buna göre)

```
Art style: soft 3D render like collectible vinyl toys; smooth rounded forms, gentle subsurface glow, soft studio
lighting from the top-left, subtle ambient occlusion, pastel-but-vivid colors, no outlines, slightly glossy materials,
chibi proportions with a big head and small body.
```

## 3. Kil ve keçe el yapımı

```
Art style: handmade stop-motion look; characters and objects made of modeling clay and felt, visible soft fingerprints
and fabric fibers, warm cozy lighting, slightly imperfect handmade shapes, rich warm colors, miniature diorama feel.
```

## 4. Düz vektör, minimal

```
Art style: flat vector illustration; bold simple geometric shapes, no gradients, no outlines, at most two shades per
color, limited harmonious palette of 6 colors plus cream and dark navy, generous negative space, modern and clean.
```

## 5. Masal kitabı suluboya

```
Art style: children's storybook illustration; soft watercolor washes with light ink linework, gentle paper texture,
warm golden-hour palette, slightly loose brush edges but clearly readable shapes, whimsical and cozy.
```

## 6. Parlak "mücevher" fantazi

```
Art style: polished fantasy mobile game art; glossy gem-like materials with sparkling specular highlights, rich jewel
tones (ruby, sapphire, emerald, amethyst, gold), strong rim light, soft magical glow particles, crisp thin dark outlines,
royal and luxurious feel.
```

---

## Değerlendirirken bak

- **Küçükken okunuyor mu?** Taşlar oyunda yaklaşık 1 cm. Görseli ekranda iyice küçültüp bak.
- **Silüetler ayrışıyor mu?** Görseli siyah-beyaza çevirince yumak, balık ve pati yine birbirinden ayrılıyor mu?
- **Tutarlı tekrar üretilir mi?** Aynı prompt'u bir kez daha ürettir; karakter benzer çıkıyor mu?
- **Arka plan temiz silinir mi?** Net kenarlı tarzlar (1, 4, 6) hatta en sorunsuz gider; 3 ve 5 zorlaşır.

## Güncel stil: kral kedi referansı — SEÇİLDİ (20.12.2026)

Kullanıcının kendi kral kedi görseli (`referans/kral_kedi.jpg`) stil referansı oldu. Prompt metni `stil.md`'de.
Flow'da her sayfada bu görsel istem'e eklenir (Flow eki her gönderimde sıfırlar). Işık efektleri
(`efekt/*` parlama/kıvılcım) stilden bağımsız olduğu için yeniden üretilmedi.
