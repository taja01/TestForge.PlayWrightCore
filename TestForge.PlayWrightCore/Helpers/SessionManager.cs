using System.Text.Json;
using Microsoft.Playwright;

namespace TestForge.PlayWrightCore.Helpers
{
    public class SessionManager
    {
        private readonly IPage _page;
        private readonly string _sessionStorageDir;

        public SessionManager(IPage page, string? sessionStorageDir = null)
        {
            _page = page;
            _sessionStorageDir = sessionStorageDir
                ?? Path.Combine(Directory.GetCurrentDirectory(), "sessions");
            Directory.CreateDirectory(_sessionStorageDir);
        }

        public async Task SaveSessionAsync(string sessionName)
        {
            var storageState = await _page.Context.StorageStateAsync();
            var sessionPath = Path.Combine(_sessionStorageDir, $"{sessionName}.json");
            await File.WriteAllTextAsync(sessionPath, storageState);
        }

        public async Task<bool> LoadSessionAsync(string sessionName)
        {
            var sessionPath = Path.Combine(_sessionStorageDir, $"{sessionName}.json");

            if (!File.Exists(sessionPath))
                return false;

            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(sessionPath));
            var root = document.RootElement;

            var cookies = new List<Cookie>();
            if (root.TryGetProperty("cookies", out var cookieArray))
            {
                foreach (var cookieElement in cookieArray.EnumerateArray())
                {
                    var cookie = new Cookie
                    {
                        Name = cookieElement.GetProperty("name").GetString()!,
                        Value = cookieElement.GetProperty("value").GetString()!,
                        Domain = cookieElement.GetProperty("domain").GetString()!,
                        Path = cookieElement.GetProperty("path").GetString()!
                    };

                    if (cookieElement.TryGetProperty("expires", out var expires) && expires.ValueKind == JsonValueKind.Number)
                        cookie.Expires = (float)expires.GetDouble();
                    if (cookieElement.TryGetProperty("httpOnly", out var httpOnly))
                        cookie.HttpOnly = httpOnly.GetBoolean();
                    if (cookieElement.TryGetProperty("secure", out var secure))
                        cookie.Secure = secure.GetBoolean();
                    if (cookieElement.TryGetProperty("sameSite", out var sameSite) &&
                        Enum.TryParse<SameSiteAttribute>(sameSite.GetString(), ignoreCase: true, out var sameSiteAttribute))
                    {
                        cookie.SameSite = sameSiteAttribute;
                    }

                    cookies.Add(cookie);
                }
            }

            if (cookies.Count > 0)
                await _page.Context.AddCookiesAsync(cookies);

            var localStorageByOrigin = new Dictionary<string, Dictionary<string, string>>();
            if (root.TryGetProperty("origins", out var origins))
            {
                foreach (var origin in origins.EnumerateArray())
                {
                    var entries = new Dictionary<string, string>();
                    if (origin.TryGetProperty("localStorage", out var localStorage))
                    {
                        foreach (var entry in localStorage.EnumerateArray())
                        {
                            entries[entry.GetProperty("name").GetString()!] = entry.GetProperty("value").GetString()!;
                        }
                    }

                    localStorageByOrigin[origin.GetProperty("origin").GetString()!] = entries;
                }
            }

            var storageJson = JsonSerializer.Serialize(localStorageByOrigin);
            var initScript = "(() => { const stores = " + storageJson + "; const values = stores[window.location.origin]; if (values) { for (const [key, value] of Object.entries(values)) window.localStorage.setItem(key, value); } })();";
            await _page.Context.AddInitScriptAsync(initScript);

            if (Uri.TryCreate(_page.Url, UriKind.Absolute, out var currentUri) &&
                currentUri.Scheme is "http" or "https" &&
                localStorageByOrigin.TryGetValue(currentUri.GetLeftPart(UriPartial.Authority), out var currentOriginStorage))
            {
                await _page.EvaluateAsync("values => { for (const [key, value] of Object.entries(values)) window.localStorage.setItem(key, value); }", currentOriginStorage);
            }

            return true;
        }

        public async Task SetLocalStorageAsync(string key, string value)
        {
            await _page.EvaluateAsync("([key, value]) => window.localStorage.setItem(key, value)", new[] { key, value });
        }

        public async Task<string?> GetLocalStorageAsync(string key)
        {
            return await _page.EvaluateAsync<string?>("key => window.localStorage.getItem(key)", key);
        }

        public async Task ClearLocalStorageAsync()
        {
            await _page.EvaluateAsync("window.localStorage.clear();");
        }

        public async Task SetCookieAsync(string name, string value, string? domain = null)
        {
            await _page.Context.AddCookiesAsync(
            [
                new Cookie
                {
                    Name = name,
                    Value = value,
                    Domain = domain ?? new Uri(_page.Url).Host,
                    Path = "/"
                }
            ]);
        }

        public async Task<string?> GetCookieAsync(string name)
        {
            var cookies = await _page.Context.CookiesAsync();
            return cookies.FirstOrDefault(c => c.Name == name)?.Value;
        }

        public async Task ClearCookiesAsync()
        {
            await _page.Context.ClearCookiesAsync();
        }

        public async Task ClearAllSessionDataAsync()
        {
            await ClearCookiesAsync();
            await ClearLocalStorageAsync();
        }

        public async Task SetSessionStorageAsync(string key, string value)
        {
            await _page.EvaluateAsync("([key, value]) => window.sessionStorage.setItem(key, value)", new[] { key, value });
        }
    }
}
