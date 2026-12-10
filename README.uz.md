# Kadr

[Русский](README.md) · [English](README.en.md) · **Özbekça** · [Ўзбекча](README.uz-Cyrl.md)

Windows 10 (19041-yiğma va yangiroq) va Windows 11 uçun bepul skrinşot va ekrandan video yoziş dasturi.

Har bir versiyada nima özgargani — [CHANGELOG.md](CHANGELOG.md) faylida.

## Bu qanday körinadi

**Soha skrinşoti va ekran ustidagi muharrir** — `PrtScr`, sohani tanlaş, öq, marker, `Enter`.

![Soha skrinşoti va muharrir](assets/demo/editor.gif)

**Davomiy skrinşot** — oynani tanlaysiz, Kadr özi aylantiradi va kadrlarni bitta uzun rasmga ulaydi.

![Davomiy skrinşot](assets/demo/scrolling.gif)

**Video yoziş** — sohani tanlaş, söng taymerli boşqaruv paneli, pauza va tugatiş.

![Video yoziş](assets/demo/video.gif)

**Tört interfeys tili** — qayta işga tuşirmasdan, darhol almaşadi.

![Tilni almaştiriş](assets/demo/language.gif)

## Imkoniyatlar

- **Skrinşotlar**: soha (`PrtScr`), faol oyna (`Alt+PrtScr`), faol monitor (`Shift+PrtScr`), hamma monitorlar
  (`Ctrl+PrtScr`). Soha tanlaşda surib ötmasdan bosilgan tugma butun ekranni oladi — monitorlar bir neçta bölsa
  qulay.
- **Ekran ustidagi muharrir**: öq, çiziq, qalam, marker, tötburçak, böyalgan tötburçak, oval, matn, raqamli
  belgi, xiralaştiriş, teskarilaştiriş; obyektlarni tanlaş va köçiriş, tutqiçlar bilan ölçamini özgartiriş,
  bekor qiliş va qaytariş, palitra va öz rangi, qalinlik siçqon ğildiragi yoki `+`/`-` tugmalari bilan,
  soyalar. Asbob tugmalari sozlamalarda özgartiriladi, panellarning keraksiz tugmalari yaşiriladi, soha
  atrofidagi xiralik darajasi sozlanadi.
  Amallar: nusxalaş (`Ctrl+C`), saqlaş (`Ctrl+S`), çop etiş (`Ctrl+P`), matnni tanib oliş (Windows OCR),
  tayyor (`Enter`), yopiş (`Esc`).
- **Davomiy skrinşot oliş**: ğildirak bilan özi aylantiradi, kadrlarni siljiş aniqlagiç ulaydi, önaki
  körinişi bor, sahifa tugaganda özi töxtaydi.
- **Video yoziş** (`Ctrl+Shift+PrtScr`, pauza `Shift+Pause`): Windows.Graphics.Capture va Media Foundation
  orqali MP4 H.264 + AAC, tizim tovuşi va mikrofon, 4K gaça sifat tayyorlamalari, körsatkiç va bosişlarni
  yoritiş, kadrda veb-kamera, diskdagi joyni nazorat qiliş, boşqariş paneli, video modul uçun alohida jarayon.
- **Trey**: menyu, tez tanlaş paneli, ovozsiz rejim, avtomatik işga tuşiş, siçqonning ikki tugmasi bilan çaqiriş.
- **Yangilaniş** GitHub Releases'dan: qölda yoki kunda bir marta tekşiriş (xohişga köra), SHA-256 ni tekşirib
  yuklab oliş, bitta tugma bilan örnatiş va qayta işga tuşiriş.
- **Sozlamalar**: `%LocalAppData%\Kadr\settings.json`, fayl nomi şablonlari, papkalar, PNG/JPEG formati, tovuş
  qurilmalari va kamera.
- **Tört interfeys tili**: rus, ingliz, özbek yangi lotin yozuvida (2026-yil alifbosi) va özbek kirill
  yozuvida. Odatda Windows tili olinadi, «Umumiy» varağida qayta işga tuşirmasdan özgartiriladi.

## Tizim talablari

**Skrinşotlar va muharrir**

- Windows 10 2004-versiyasi (19041-yiğma) va yangiroq yoki Windows 11, 64 bit.
- 100 MB xotira, har qanday protsessor, administrator huquqlari kerak emas.
- Matnni tanib oliş uçun: kerakli til bilan Windows til paketi (internet kerak emas).

**Video yoziş**

- Yuqoridagilar va Direct3D 11 ni qöllab-quvvatlaydigan videokarta (har qanday zamonaviy, iç
  videokartalar ham).
- 1080p 60 k/s va 4K uçun: apparat H.264 koderi (Intel Quick Sync, NVIDIA NVENC, AMD VCE/VCN); u bölmasa bu
  rejimlar protsessorni qattiq band qiladi, 720p va 1080p 30 k/s dasturiy koderda ham işlaydi.
- Mikrofon va veb-kamera.

## Loyihaning tuzilişi

- `src/Kadr.Common` — sozlamalar, tezkor tugmalar, fayl nomi şabloni, IPC bayoni.
- `src/Kadr.Capture` — monitorlar, DPI, GDI orqali ekrandan oliş.
- `src/Kadr.Recording` — yoziş kutubxonasi: WGC + Direct3D, WASAPI, MediaStreamSource + MediaTranscoder,
  körsatkiçni yoritiş (Direct2D).
- `src/Kadr.Recorder` — video modul jarayoni `Kadr.Recorder.exe` (named pipe bayoni, `--test` rejimi).
- `src/Kadr.App` — WPF dasturi: trey, tezkor tugmalar, ekran ustidagi qatlam va muharrir, aylantiriş, yoziş,
  sozlamalar.
- `src/Kadr.App/Localization` — interfeys satrlari: `Strings*.resx`, `Loc`, `{loc:Str}` belgilaş kengaytmasi.
- `assets/icons` — belgiçalar va ularning generatori.
- `tools/i18n` — tarjimalar luğati `strings.json`, `.resx` generatori, tekşirişlar va ekransiz oyna suratlari.
- `tests/` — avtomatik tekşiriş skriptlari va aylantiriş uçun sinov sahifasi.
- `publish/` — tayyor yiğma.

## Yiğiş va işga tuşiriş

```bash
dotnet build D:\Work\Kadr\code\Kadr.sln -c Release
```

Işga tuşiriş: `src\Kadr.App\bin\Release\net8.0-windows10.0.22621.0\Kadr.exe`. .NET 8 Desktop Runtime kerak.

Örnatilgan .NET ga boğliq bölmagan tayyor yiğma:

```bash
dotnet publish D:\Work\Kadr\code\src\Kadr.App\Kadr.App.csproj -c Release -r win-x64 --self-contained true -o D:\Work\Kadr\code\publish
```

Argumentlar: `-r` soha skrinşoti, `-w` faol oyna, `-m` faol monitor, `-d` hamma monitorlar, `-v` video yoziş,
`-c` davomiy skrinşot oliş, `-u` işlab turgan nusxani yopiş, `-s` sozlamalar oynasisiz jim işga tuşiş,
`--portable` sozlamalarni exe yonida saqlaş (yoki exe yonida `portable` faylini yaratiş).

Jurnallar: `%LocalAppData%\Kadr\log\main-*.log` (dastur) va `video-*.log` (video modul).

## Örnatuvçi

MSI içiga butun .NET muhiti bilan yiğiladi, foydalanuvçi heç nima qöşimça örnatmaydi.
WiX kerak: `dotnet tool install --global wix --version 5.0.2`, söng kengaytmalar
`wix extension add -g WixToolset.UI.wixext/5.0.2` va `wix extension add -g WixToolset.Util.wixext/5.0.2`.

```bash
powershell -ExecutionPolicy Bypass -File installer\build.ps1 -Version 1.4.1
```

Örnatiş oynasining tilini Windows Installer özi tanlaydi, tizim tiliga köra: paket içiga til transformalari
joylaştirilgan, asos esa ingliz tili — tarjimasi yöq tizimlarga u tegadi. Tilni majburan faqat işga
tuşirişda beriş mumkin: `msiexec /i Kadr-1.4.1-x64.msi TRANSFORMS=":1033"`. Oyna oçilgandan keyin tilni
özgartirişning yöli yöq: Windows Installer interfeys satrlarini oyna körinişidan oldin paketdan öqiydi.

Dasturning öz tili qöşimça vazifalar varağida söraladi va registrga yoziladi, dastur esa uni birinçi işga
tuşişda, öz sozlamalari hali yöq paytda oladi. Odatda u yerda «Windows'da qanday bölsa».

Transformalarni `installer\embed-languages` joylaştiradi — WiX ning tipli API si (DTF) ustidagi alohida
dastur: WiX 5 ning özida bunday qadam yöq, PowerShell'dan Windows Installer avtomatizatsiyasi esa oqim
yozişda kutilmagança işlaydi.

Natija: `dist\Kadr-1.4.1-x64.msi`, taxminan 58 MB. Örnatuvçi dasturni `Program Files\Kadr` ga qöyadi, «Start»
menyusida yorliq va «Dasturlar va komponentlar» da yozuv yaratadi, yangilaşdan oldin işlab turgan dasturni
yopadi va Windows versiyasini tekşiradi. `%LocalAppData%\Kadr` dagi sozlamalar öçirişda saqlanadi.
Har bir MSI yonida `<nom>.msi.sha256` yaratiladi. Uni relizga ilaş şart emas: reliz fayllarining nazorat
summasini GitHub özi beradi va dastur yuklangan yangilanişni şu summa bilan tekşiradi.

ARM64 uçun yiğma (Snapdragon'li Windows) oddiy x64 kompyuterda qilinadi, qöşimça heç nima örnatmaydi:

```bash
powershell -ExecutionPolicy Bypass -File installer\build.ps1 -Version 1.4.1 -Arch arm64
```

Natija: `dist\Kadr-1.4.1-arm64.msi`. Publikatsiya `publish-arm64` ga boradi, `publish` dagi x64 yiğma
tegilmaydi. x64 versiyasi Windows 11 ARM da ham işlaydi — emulyatsiya orqali; nativ yiğma tezroq va
batareyani tejaydi.

## Sinov skriptlari (`tests/`)

- `test-i18n.ps1` — tarjimalar: luğatning tölaligi, kodda qolib ketgan satrlar, yiğmadagi satellitlar.
- `test-record.ps1` — dastursiz `Kadr.Recorder --test` orqali 5 sekundlik yoziş (`-Mic`, `-Sys`, `-Highlight`).
- `test-video.ps1`, `test-scroll.ps1`, `test-pause.ps1`, `test-more.ps1` — dastur orqali avtomatik tekşirişlar
  (siçqon va klaviaturani özi boşqaradi).
- `grab-frame.ps1` — MP4 dan kadrni PNG ga çiqariş.

## Litsenziya

Muallif: Mike Alimov. Kadr kodi [PolyForm Noncommercial 1.0.0](LICENSE) litsenziyasi böyiça tarqatiladi:
dasturdan foydalaniş, uni özgartiriş va uzatiş faqat notijorat maqsadlarda mumkin (şaxsiy foydalaniş,
öqiş, havas, notijorat taşkilotlar). Tijorat maqsadida foydalaniş, sotiş va pulli mahsulotlarga qöşiş
muallifning alohida ruxsatisiz man etiladi.
Nusxalarni uzatganda litsenziya matni va «Required Notice: Copyright Mike Alimov» satri saqlaniş kerak.
Kafolat yöq, dastur «qanday bölsa şundayligida» beriladi.

Boşqalarning kutubxonalari va ularning litsenziyalari [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) da
sanalgan; hammasi ruxsat beruvçi (MIT va BSD-3-Clause) va Kadr litsenziyasiga çeklov qöymaydi. Kodeklar, OCR
va ekrandan oliş Windows ning özidan olinadi va distributivga kirmaydi.

Kadr — mustaqil dastur.
