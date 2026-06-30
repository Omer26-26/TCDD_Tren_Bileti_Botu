using System.Net;
using System.Text;

// Cookie-based session test
var handler = new HttpClientHandler
{
    CookieContainer = new CookieContainer(),
    AllowAutoRedirect = true,
    UseCookies = true
};
var client = new HttpClient(handler);
client.Timeout = TimeSpan.FromSeconds(30);

// Step 1: Landing page to get cookies
client.DefaultRequestHeaders.Add("User-Agent",
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/134.0.0.0 Safari/537.36");
client.DefaultRequestHeaders.Add("Accept",
    "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");

Console.WriteLine("=== Step 1: Landing page ===");
var landing = await client.GetAsync("https://ebilet.tcddtasimacilik.gov.tr/");
Console.WriteLine($"  Status: {landing.StatusCode}");
var cookies = handler.CookieContainer.GetCookies(new Uri("https://ebilet.tcddtasimacilik.gov.tr/"));
foreach (Cookie c in cookies)
    Console.WriteLine($"  Cookie: {c.Name}={c.Value[..Math.Min(40, c.Value.Length)]}...");

// Also check for cookies set on API domain
var apiCookies = handler.CookieContainer.GetCookies(new Uri("https://web-api-prod-ytp.tcddtasimacilik.gov.tr/"));
Console.WriteLine($"  API domain cookies: {apiCookies.Count}");
foreach (Cookie c in apiCookies)
    Console.WriteLine($"  Cookie: {c.Name}={c.Value[..Math.Min(40, c.Value.Length)]}...");

// Step 2: Try API call with cookies (no Bearer)
Console.WriteLine("\n=== Step 2: API call (no Bearer, with cookies) ===");
client.DefaultRequestHeaders.Remove("Accept");
client.DefaultRequestHeaders.Add("Accept", "application/json, text/plain, */*");
client.DefaultRequestHeaders.Add("Origin", "https://ebilet.tcddtasimacilik.gov.tr");
client.DefaultRequestHeaders.Add("Referer", "https://ebilet.tcddtasimacilik.gov.tr/");
client.DefaultRequestHeaders.Add("unit-id", "3895");

var body = """
{"searchRoutes":[{"departureStationId":93,"departureStationName":"ESKİŞEHİR","arrivalStationId":1336,"arrivalStationName":"SELÇUKLU YHT (KONYA)","departureDate":"29-05-2026 21:00:00"}],"passengerTypeCounts":[{"id":0,"count":1}],"searchReservation":false}
""";

var content = new StringContent(body, Encoding.UTF8, "application/json");
var apiResponse = await client.PostAsync(
    "https://web-api-prod-ytp.tcddtasimacilik.gov.tr/tms/train/train-availability?environment=dev&userId=1", 
    content);
Console.WriteLine($"  Status: {apiResponse.StatusCode}");
var apiBody = await apiResponse.Content.ReadAsStringAsync();
Console.WriteLine($"  Body: {apiBody[..Math.Min(500, apiBody.Length)]}");

// Step 3: Try with sefer-listesi page first (might set additional cookies)
Console.WriteLine("\n=== Step 3: Visit sefer-listesi ===");
var client2 = new HttpClient(handler);
client2.DefaultRequestHeaders.Add("User-Agent",
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/134.0.0.0 Safari/537.36");
var seferPage = await client2.GetAsync("https://ebilet.tcddtasimacilik.gov.tr/sefer-listesi");
Console.WriteLine($"  Status: {seferPage.StatusCode}");

// Check all cookies now
cookies = handler.CookieContainer.GetCookies(new Uri("https://ebilet.tcddtasimacilik.gov.tr/"));
Console.WriteLine($"  Total cookies: {cookies.Count}");
foreach (Cookie c in cookies)
    Console.WriteLine($"  Cookie: {c.Name}");

// Step 4: Try API again
Console.WriteLine("\n=== Step 4: API retry ===");
content = new StringContent(body, Encoding.UTF8, "application/json");
apiResponse = await client.PostAsync(
    "https://web-api-prod-ytp.tcddtasimacilik.gov.tr/tms/train/train-availability?environment=dev&userId=1", 
    content);
Console.WriteLine($"  Status: {apiResponse.StatusCode}");
apiBody = await apiResponse.Content.ReadAsStringAsync();
Console.WriteLine($"  Body: {apiBody[..Math.Min(500, apiBody.Length)]}");
