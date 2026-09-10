using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;
using TCDDBiletBot.Models;
using TCDDBiletBot.Services;

class Program
{
    static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        Console.WriteLine("╔══════════════════════════════════════════╗");
        Console.WriteLine("║   🚄 TCDD Bilet Botu v1.0.0             ║");
        Console.WriteLine("║   Boş koltuk takip sistemi               ║");
        Console.WriteLine("╚══════════════════════════════════════════╝");
        Console.WriteLine();

        // === Konfigürasyon yükle ===
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var settings = new AppSettings();
        config.Bind(settings);

        // ══════════════════════════════════════════
        // TARAYICI İLE SEFER BİLGİSİ YAKALAMA
        // ══════════════════════════════════════════

        Console.WriteLine("🌐 TCDD ebilet sitesi açılıyor...");
        Console.WriteLine("   Lütfen sitede sefer arayın. Program bilgileri otomatik yakalayacak.");
        Console.WriteLine();

        string? capturedToken = null;
        string? capturedUrl = null;
        string? binisIstasyonAdi = null;
        string? inisIstasyonAdi = null;
        long binisId = 0;
        long inisId = 0;
        string? capturedTarih = null;
        string? rawTarih = null;
        Dictionary<string, string>? capturedHeaders = null;
        List<System.Net.Cookie>? capturedCookies = null;

        try
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = false,  // Tarayıcıyı görünür aç
                Args = new[] { "--start-maximized" }
            });

            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                ViewportSize = ViewportSize.NoViewport,
                Locale = "tr-TR"
            });

            var page = await context.NewPageAsync();

            // train-availability isteğini dinle
            page.Request += (_, request) =>
            {
                if (request.Url.Contains("train-availability") && request.Method == "POST")
                {
                    capturedUrl = request.Url;
                    // Tüm header'ları yakala
                    var headers = request.Headers;
                    capturedHeaders = new Dictionary<string, string>(headers);

                    // Authorization header'ından token'ı çıkar
                    if (headers.TryGetValue("authorization", out var authHeader))
                    {
                        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                        {
                            capturedToken = authHeader[7..];
                        }
                        else
                        {
                            capturedToken = authHeader;
                        }
                    }

                    // Request body'den sefer bilgilerini yakala
                    var postData = request.PostData;
                    if (!string.IsNullOrEmpty(postData))
                    {
                        try
                        {
                            using var doc = JsonDocument.Parse(postData);
                            var root = doc.RootElement;

                            if (root.TryGetProperty("searchRoutes", out var routes) &&
                                routes.GetArrayLength() > 0)
                            {
                                var route = routes[0];

                                if (route.TryGetProperty("departureStationId", out var depId))
                                    binisId = depId.GetInt64();
                                if (route.TryGetProperty("departureStationName", out var depName))
                                    binisIstasyonAdi = depName.GetString();
                                if (route.TryGetProperty("arrivalStationId", out var arrId))
                                    inisId = arrId.GetInt64();
                                if (route.TryGetProperty("arrivalStationName", out var arrName))
                                    inisIstasyonAdi = arrName.GetString();
                                if (route.TryGetProperty("departureDate", out var depDate))
                                {
                                    var dateStr = depDate.GetString();
                                    rawTarih = dateStr;
                                    if (!string.IsNullOrEmpty(dateStr))
                                    {
                                        if (dateStr.Contains("T"))
                                        {
                                            // Format: "2026-05-30T00:00:00"
                                            capturedTarih = dateStr.Split('T')[0];
                                        }
                                        else
                                        {
                                            // Format: "30-05-2026 00:00:00"
                                            var parts = dateStr.Split(' ')[0].Split('-');
                                            if (parts.Length == 3)
                                            {
                                                if (parts[0].Length == 4) // "2026-05-30"
                                                {
                                                    capturedTarih = $"{parts[0]}-{parts[1]}-{parts[2]}";
                                                }
                                                else // "30-05-2026"
                                                {
                                                    capturedTarih = $"{parts[2]}-{parts[1]}-{parts[0]}";
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"  ⚠️ Request body parse hatası: {ex.Message}");
                        }
                    }
                }
            };

            // TCDD ebilet sayfasına git
            try
            {
                await page.GotoAsync("https://ebilet.tcddtasimacilik.gov.tr/", new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.Commit,
                    Timeout = 120000
                });
            }
            catch (TimeoutException)
            {
                Console.WriteLine("  ⚠️ Sayfa yavaş yüklendi ama devam ediliyor...");
            }

            Console.WriteLine("✅ TCDD sitesi açıldı!");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("📋 Yapmanız gerekenler:");
            Console.WriteLine("   1. Biniş istasyonunu seçin");
            Console.WriteLine("   2. İniş istasyonunu seçin");
            Console.WriteLine("   3. Tarihi seçin");
            Console.WriteLine("   4. 'Sefer Ara' butonuna basın");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            Console.WriteLine("⏳ Sefer aramanız bekleniyor...");
            Console.WriteLine();

            // Kullanıcı sefer arayıncaya kadar bekle (token yakalanana kadar)
            var timeout = TimeSpan.FromMinutes(5);
            var startTime = DateTime.Now;

            while (capturedToken == null && (DateTime.Now - startTime) < timeout)
            {
                await Task.Delay(500);
            }

            if (capturedToken == null)
            {
                Console.WriteLine("❌ 5 dakika içinde sefer araması yapılmadı. Çıkılıyor.");
                return;
            }

            // Tarayıcıdan cookie'leri yakala
            var browserCookies = await context.CookiesAsync();
            capturedCookies = new List<System.Net.Cookie>();
            foreach (var bc in browserCookies)
            {
                var cookie = new System.Net.Cookie(bc.Name, bc.Value, bc.Path, bc.Domain);
                cookie.Secure = bc.Secure;
                cookie.HttpOnly = bc.HttpOnly;
                capturedCookies.Add(cookie);
            }

            Console.WriteLine();
            Console.WriteLine("🎉 Sefer bilgileri yakalandı!");
            Console.WriteLine($"  🔗 URL: {capturedUrl}");
            Console.WriteLine($"  📍 Rota: {binisIstasyonAdi} → {inisIstasyonAdi}");
            Console.WriteLine($"  📅 Tarih: {capturedTarih}");
            Console.WriteLine($"  🔑 Token: {capturedToken[..20]}...");
            Console.WriteLine($"  🍪 Cookie: {capturedCookies.Count} adet yakalandı");
            Console.WriteLine($"  📨 Header: {capturedHeaders?.Count ?? 0} adet yakalandı");
            Console.WriteLine();

            // Kullanıcıya sonuçları görmesi için kısa bir süre ver
            await Task.Delay(2000);
            // === Yakalanan bilgileri doğrula ===
        if (string.IsNullOrEmpty(capturedUrl) || string.IsNullOrEmpty(capturedToken) || string.IsNullOrEmpty(binisIstasyonAdi) ||
            string.IsNullOrEmpty(inisIstasyonAdi) || string.IsNullOrEmpty(capturedTarih))
        {
            Console.WriteLine("❌ Sefer bilgileri eksik yakalandı. Lütfen tekrar deneyin.");
            return;
        }

        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine("📅 TARİH DOĞRULAMA");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine($"  Yakalanan orijinal tarih: {rawTarih}");
        Console.WriteLine($"  Sistemin anladığı tarih: {capturedTarih}");
        Console.Write("\nFarklı bir tarih takip etmek istiyorsanız YYYY-AA-GG formatında girin (değiştirmek istemiyorsanız boş bırakın): ");
        var customDate = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(customDate) && customDate.Length >= 10)
        {
            capturedTarih = customDate;
            Console.WriteLine($"  ✅ Tarih güncellendi: {capturedTarih}");
        }
        Console.WriteLine();

        var tarihler = new List<string> { capturedTarih };
        int kontrolAraligi = settings.TCDD.KontrolAraligi > 0 ? settings.TCDD.KontrolAraligi : 60;

        // Saat filtresini sor
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine("🕐 SAAT FİLTRESİ (isteğe bağlı)");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine("  Belirli bir saat aralığını takip etmek için saat girin.");
        Console.WriteLine("  Örnek: 18 (sadece 18:xx seferlerini takip eder)");
        Console.WriteLine("  Boş bırakırsanız tüm seferler takip edilir.");
        Console.Write("\nSaat filtresi (boş = tümü): ");

        bool belirliSaat = false;
        string saat = "";
        var saatInput = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(saatInput) && int.TryParse(saatInput, out int saatVal) && saatVal >= 0 && saatVal <= 23)
        {
            belirliSaat = true;
            saat = saatVal.ToString();
            Console.WriteLine($"  ✅ Sadece {saat}:xx seferleri takip edilecek.");
        }
        else
        {
            Console.WriteLine("  ℹ️ Tüm seferler takip edilecek.");
        }
        Console.WriteLine();

        // ══════════════════════════════════════════
        // TAKİP ÖZETİ
        // ══════════════════════════════════════════
        Console.WriteLine("╔══════════════════════════════════════════╗");
        Console.WriteLine("║            TAKİP ÖZETİ                  ║");
        Console.WriteLine("╚══════════════════════════════════════════╝");
        Console.WriteLine($"  📍 Rota: {binisIstasyonAdi} → {inisIstasyonAdi}");
        Console.WriteLine($"  📅 Tarih: {capturedTarih}");
        if (belirliSaat)
            Console.WriteLine($"  🕐 Saat filtresi: {saat}:xx");
        else
            Console.WriteLine($"  🕐 Saat filtresi: Tüm seferler");
        Console.WriteLine($"  ⏱️ Kontrol aralığı: {kontrolAraligi} saniye");
        Console.WriteLine($"  🎫 Sadece EKONOMİ sınıfı takip ediliyor.");
        Console.WriteLine();

        // === Servisleri oluştur ===
        var tcdd = new TCDDService(capturedUrl!, capturedToken, capturedHeaders, page);
        
        TelegramService? telegram = null;
        if (!string.IsNullOrEmpty(settings.Telegram.BotToken) &&
            !string.IsNullOrEmpty(settings.Telegram.ChatId))
        {
            telegram = new TelegramService(settings.Telegram.BotToken, settings.Telegram.ChatId);
            Console.WriteLine("📱 Telegram bildirimleri aktif.");
        }
        else
        {
            Console.WriteLine("⚠️ Telegram ayarları eksik, bildirim gönderilmeyecek.");
        }

        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine("🚀 Takip başlıyor! Ctrl+C ile durdurun.");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine();

        // === Graceful shutdown ===
        var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (s, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
            Console.WriteLine("\n🛑 Bot durduruluyor...");
        };

        // === Ana döngü ===
        int kontrolSayisi = 0;
        bool tokenExpired = false;

        while (!cts.Token.IsCancellationRequested)
        {
            kontrolSayisi++;
            Console.WriteLine($"🔄 Kontrol #{kontrolSayisi} — {DateTime.Now:HH:mm:ss dd.MM.yyyy}");

            foreach (var tarih in tarihler)
            {
                if (cts.Token.IsCancellationRequested) break;

                var request = new TCDDRequest
                {
                    BinisIstasyonAdi = binisIstasyonAdi,
                    InisIstasyonAdi = inisIstasyonAdi,
                    BinisIstasyonId = binisId,
                    InisIstasyonId = inisId,
                    Tarih = tarih
                };

                try
                {
                    var bosKoltuklar = await tcdd.BiletKontrol(
                        request,
                        belirliSaat,
                        saat);

                    if (bosKoltuklar.Count > 0)
                    {
                        Console.WriteLine($"\n  🎉 {bosKoltuklar.Count} EKONOMİ koltuk bulundu!");
                        
                        if (telegram != null)
                        {
                            await telegram.BiletBildirimGonder(
                                bosKoltuklar,
                                binisIstasyonAdi,
                                inisIstasyonAdi);
                        }
                    }
                    else
                    {
                        Console.WriteLine("  📭 Ekonomi sınıfında boş koltuk yok.");
                    }

                    // === Heartbeat Ping ===
                    if (!string.IsNullOrEmpty(settings.TCDD.HeartbeatUrl))
                    {
                        try
                        {
                            using var client = new HttpClient();
                            await client.GetAsync(settings.TCDD.HeartbeatUrl);
                        }
                        catch (Exception pingEx)
                        {
                            Console.WriteLine($"  ⚠️ Heartbeat ping hatası: {pingEx.Message}");
                        }
                    }
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"  ❌ Bağlantı hatası: {ex.Message}");
                    if (ex.Message.Contains("403") || ex.Message.Contains("401"))
                    {
                        tokenExpired = true;
                    }
                }
                catch (TaskCanceledException)
                {
                    Console.WriteLine("  ⏳ İstek zaman aşımına uğradı.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ❌ Beklenmeyen hata: {ex.Message}");
                }
            }

            if (tokenExpired)
            {
                Console.WriteLine("\n  🔑 Token süresi dolmuş. Yeni token için tarayıcı tekrar açılacak...");
                
                // Token yenilemek için aynı tarayıcıyı kullan
                try
                {
                    capturedToken = null;
                    Console.WriteLine("  🌐 Lütfen açık olan tarayıcı sekmesinden tekrar sefer arayın...");

                    var refreshStart = DateTime.Now;
                    while (capturedToken == null && (DateTime.Now - refreshStart) < TimeSpan.FromMinutes(3))
                    {
                        await Task.Delay(500);
                    }

                    if (!string.IsNullOrEmpty(capturedToken))
                    {
                        tcdd.UpdateToken(capturedToken);
                        tokenExpired = false;
                        Console.WriteLine("  ✅ Token güncellendi, devam ediliyor...");
                        continue;
                    }
                    else
                    {
                        Console.WriteLine("  ❌ Token yenilenemedi. Çıkılıyor.");
                        break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  ❌ Tarayıcı hatası: {ex.Message}");
                    break;
                }
            }

            Console.WriteLine($"\n  ⏳ {kontrolAraligi} saniye bekleniyor...\n");

            try
            {
                await Task.Delay(kontrolAraligi * 1000, cts.Token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        } // End of try block
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Tarayıcı hatası: {ex.Message}");
            Console.WriteLine("   Playwright tarayıcısı kurulu mu? Şu komutu çalıştırın:");
            Console.WriteLine("   dotnet tool install --global Microsoft.Playwright.CLI && playwright install chromium");
            return;
        }

        Console.WriteLine("👋 Bot kapatıldı. İyi yolculuklar!");
    }
}
