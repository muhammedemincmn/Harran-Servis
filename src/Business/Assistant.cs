using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Servis.Business
{
    public interface IServiceAssistant
    {
        Task<string> AskAsync(string question, DateTime month, CancellationToken cancellation);
    }

    public sealed class HttpServiceAssistant : IServiceAssistant
    {
        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        private readonly Operations operations;
        private readonly string settingsFile;

        public HttpServiceAssistant(Operations operations)
            : this(operations, FindSettingsFile()) { }

        public HttpServiceAssistant(Operations operations, string settingsFile)
        {
            this.operations = operations;
            this.settingsFile = settingsFile;
        }

        private static string FindSettingsFile()
        {
            var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            var localFile = Path.Combine(directory.FullName, ".env");
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "OgrenciServis.sln")))
                    return Path.Combine(directory.FullName, ".env");
                directory = directory.Parent;
            }
            return localFile;
        }

        private Dictionary<string, string> ReadSettings()
        {
            var settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(settingsFile))
            {
                foreach (var name in new[] { "SERVIS_AI_ENDPOINT", "SERVIS_AI_MODEL", "SERVIS_AI_KEY" })
                    settings[name] = Environment.GetEnvironmentVariable(name);
                return settings;
            }

            try
            {
                foreach (var line in File.ReadLines(settingsFile, Encoding.UTF8))
                {
                    var entry = line.Trim();
                    if (entry.Length == 0 || entry.StartsWith("#")) continue;
                    int separator = entry.IndexOf('=');
                    if (separator < 1) continue;
                    string name = entry.Substring(0, separator).Trim();
                    if (!name.StartsWith("SERVIS_AI_", StringComparison.OrdinalIgnoreCase)) continue;
                    string value = entry.Substring(separator + 1).Trim();
                    if (value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[0] == value[value.Length - 1])
                        value = value.Substring(1, value.Length - 2);
                    settings[name] = value;
                }
                return settings;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                throw new ValidationException(".env dosyası okunamadı. Dosya erişimini kontrol edin.");
            }
        }

        public async Task<string> AskAsync(string question, DateTime month, CancellationToken cancellation)
        {
            var settings = ReadSettings();
            settings.TryGetValue("SERVIS_AI_ENDPOINT", out string endpoint);
            settings.TryGetValue("SERVIS_AI_MODEL", out string model);
            settings.TryGetValue("SERVIS_AI_KEY", out string key);

            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out Uri uri) || string.IsNullOrWhiteSpace(model) ||
                (uri.Scheme != Uri.UriSchemeHttps && !(uri.IsLoopback && uri.Scheme == Uri.UriSchemeHttp)))
                throw new ValidationException(".env dosyasında SERVIS_AI_ENDPOINT ve SERVIS_AI_MODEL değerlerini kontrol edin.");
            if (uri.Host == "api.openai.com" && string.IsNullOrWhiteSpace(key))
                throw new ValidationException("Proje klasöründeki .env dosyasına SERVIS_AI_KEY değerini girin ve kaydedin.");

            var summary = operations.Summary(month);
            var debts = operations.Debts().Where(x => x.Period.Year == month.Year && x.Period.Month == month.Month).ToList();
            var context = new
            {
                Donem = month.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                AktifOgrenci = summary.Students,
                Tahsilat = summary.Income,
                Gider = summary.Expense,
                Net = summary.Income - summary.Expense,
                DonemTahakkuk = debts.Sum(x => x.Amount),
                DonemBorclarinaIslenenOdeme = debts.Sum(x => x.Paid),
                KalanBorc = debts.Sum(x => x.Remaining),
                AcikBorcAdedi = debts.Count(x => x.Remaining > 0),
                Araclar = summary.Vehicles.Select((vehicle, index) => new
                {
                    Sira = index + 1, vehicle.Capacity, vehicle.Occupied
                })
            };

            var payload = new
            {
                model,
                messages = new[]
                {
                    new { role = "system", content = "Türkçe bir servis yönetim asistanısın. Yalnızca verilen toplamları kullan. "
                        + "Hesaplanmamış sonuç veya kişi bilgisi üretme. Bilgi eksikse açıkça belirt. "
                        + "Hatırlatma taslağında kişi ve tutar için yer tutucu kullan. Para tutarları TL. "
                        + "Bağlam: " + JsonConvert.SerializeObject(context) },
                    new { role = "user", content = question }
                }
            };

            using (var request = new HttpRequestMessage(HttpMethod.Post, uri))
            {
                if (!string.IsNullOrWhiteSpace(key)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
                request.Content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                using (var response = await Client.SendAsync(request, cancellation))
                {
                    if (!response.IsSuccessStatusCode)
                        throw new ValidationException("Yapay zekâ servisi " + (int)response.StatusCode +
                            " kodunu döndürdü. Adres, model ve erişim ayarlarını kontrol edin.");

                    try
                    {
                        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
                        var answer = json.SelectToken("choices[0].message.content")?.Value<string>();
                        if (!string.IsNullOrWhiteSpace(answer)) return answer;
                    }
                    catch (JsonException)
                    {
                        throw new ValidationException("Yapay zekâ servisinden geçerli bir JSON yanıtı alınamadı.");
                    }
                    throw new ValidationException("Yapay zekâ servisinden metin yanıtı alınamadı.");
                }
            }
        }
    }
}
