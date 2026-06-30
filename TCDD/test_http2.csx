using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System;

var handler = new HttpClientHandler();
var client = new HttpClient(handler);
client.DefaultRequestVersion = new Version(2, 0);
client.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;

var request = new HttpRequestMessage(HttpMethod.Get, "https://ebilet.tcddtasimacilik.gov.tr/");
request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/147.0.0.0 Safari/537.36");

var response = await client.SendAsync(request);
Console.WriteLine($"Status: {response.StatusCode}");
