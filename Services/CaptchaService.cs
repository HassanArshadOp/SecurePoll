using Newtonsoft.Json;

namespace SecurePoll.Services
{
    public class CaptchaService
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public CaptchaService(IConfiguration configuration, HttpClient httpClient)
        {
            _configuration = configuration;
            _httpClient = httpClient;
        }

        public async Task<bool> VerifyAsync(string token, string ipAddress)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;

            var secretKey = _configuration["ReCaptcha:SecretKey"];
            if (string.IsNullOrWhiteSpace(secretKey)) return true; // Skip if not configured

            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("secret", secretKey),
                new KeyValuePair<string, string>("response", token),
                new KeyValuePair<string, string>("remoteip", ipAddress)
            });

            try
            {
                var response = await _httpClient.PostAsync(
                    "https://www.google.com/recaptcha/api/siteverify", content);
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<CaptchaResponse>(json);
                return result?.Success == true && result.Score >= 0.5;
            }
            catch
            {
                return false;
            }
        }

        private class CaptchaResponse
        {
            [JsonProperty("success")]
            public bool Success { get; set; }

            [JsonProperty("score")]
            public double Score { get; set; }

            [JsonProperty("action")]
            public string? Action { get; set; }
        }
    }
}
