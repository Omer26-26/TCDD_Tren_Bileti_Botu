# TCDD Tren Bileti Botu

TCDD e-Bilet üzerinde seçilen rota ve tarih için boş ekonomi koltuğu takibi yapan .NET 8 konsol uygulaması. Uygulama, Playwright ile e-Bilet sitesini açar, kullanıcının yaptığı sefer aramasındaki gerekli istek bilgilerini yakalar ve belirlenen aralıklarla koltuk durumunu kontrol eder. Boş koltuk bulunduğunda isteğe bağlı olarak Telegram bildirimi gönderebilir.

## Özellikler

- TCDD e-Bilet sitesini Playwright/Chromium ile açma
- Sefer aramasından rota, tarih, token, header ve cookie bilgilerini yakalama
- Belirli tarih için boş koltuk kontrolü
- İsteğe bağlı saat filtresi: örn. sadece 18:xx seferleri
- Sadece ekonomi sınıfındaki uygun koltukları bildirme
- Telegram bot entegrasyonu ile anlık bildirim gönderme
- Token süresi dolduğunda açık tarayıcı üzerinden tekrar arama bekleme
- Opsiyonel heartbeat URL ping desteği

## Teknolojiler

- C# / .NET 8
- Microsoft Playwright
- Microsoft.Extensions.Configuration
- Telegram Bot API

## Proje Yapısı

```text
TCDD_Tren_Bileti_Botu/
├── TCDD.sln
├── TCDD/
│   ├── Program.cs
│   ├── TCDDService.cs
│   ├── TelegramService.cs
│   ├── TCDDRequest.cs
│   ├── stations.json
│   ├── appsettings.example.json
│   ├── TCDDBiletBot.csproj
│   └── Models/
│       ├── AppSettings.cs
│       └── SeferModels.cs
└── .gitignore
```

## Kurulum

1. Repoyu klonlayın:

```bash
git clone https://github.com/Omer26-26/TCDD_Tren_Bileti_Botu.git
cd TCDD_Tren_Bileti_Botu
```

2. Bağımlılıkları yükleyin:

```bash
dotnet restore
```

3. Playwright Chromium tarayıcısını kurun:

```bash
dotnet build
pwsh TCDD/bin/Debug/net8.0/playwright.ps1 install chromium
```

Windows PowerShell kullanıyorsanız `pwsh` yerine `powershell` komutunu kullanabilirsiniz.

4. Örnek ayar dosyasını gerçek ayar dosyasına kopyalayın:

```bash
copy TCDD\appsettings.example.json TCDD\appsettings.json
```

macOS/Linux için:

```bash
cp TCDD/appsettings.example.json TCDD/appsettings.json
```

5. `TCDD/appsettings.json` içindeki değerleri kendi bilgilerinizle doldurun.

## Yapılandırma

`appsettings.json` dosyası bilinçli olarak repoya eklenmez. Telegram bot tokenı, chat id, TCDD bearer tokenı ve heartbeat URL gibi hassas bilgiler bu dosyada tutulmalıdır.

```json
{
  "Telegram": {
    "BotToken": "TELEGRAM_BOT_TOKENINIZ",
    "ChatId": "TELEGRAM_CHAT_ID"
  },
  "TCDD": {
    "BinisIstasyonAdi": "ESKİŞEHİR",
    "InisIstasyonAdi": "SELÇUKLU YHT (KONYA)",
    "Tarihler": ["2026-05-30"],
    "KontrolAraligi": 60,
    "BelirliSaat": false,
    "Saat": "",
    "BearerToken": "",
    "HeartbeatUrl": ""
  }
}
```

## Kullanım

```bash
dotnet run --project TCDD/TCDDBiletBot.csproj
```

Uygulama açıldığında Chromium üzerinde TCDD e-Bilet sitesi açılır. Sitede biniş istasyonu, iniş istasyonu ve tarih seçip sefer araması yapın. Program ilgili API isteğini yakalar, ardından takip edilecek tarihi ve isteğe bağlı saat filtresini konsoldan sorar.

Bot çalışırken `Ctrl+C` ile güvenli şekilde durdurabilirsiniz.

## Güvenlik Notları

- `appsettings.json` dosyasını commit etmeyin.
- Telegram bot tokenınızı ve chat id bilginizi paylaşmayın.
- TCDD bearer tokenı oturum bazlıdır; süresi dolduğunda uygulama yeniden arama yapmanızı ister.
- Yanlışlıkla token paylaştıysanız Telegram BotFather üzerinden tokenı yenileyin.

## Lisans

Bu proje eğitim ve kişisel kullanım amacıyla hazırlanmıştır.
