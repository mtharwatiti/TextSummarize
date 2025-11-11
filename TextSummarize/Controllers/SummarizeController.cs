using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace TextSummarize.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SummarizeController : Controller
    {
        private readonly string _apiKey;

        public SummarizeController(IConfiguration config)
        {
            _apiKey = config["OpenAI:ApiKey"] ?? throw new Exception("Missing API Key");
        }

        [HttpPost]
        public async Task<IActionResult> Summarize([FromBody] SummaryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return BadRequest("Text is required.");

            string prompt = $"Summarize the following text in 2-3 concise sentences:\n\n{request.Text}";

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            var payload = new
            {
                model = "gpt-4.1-nano",
                messages = new[]
                {
                    new { role = "system", content = "You are a helpful assistant that summarizes text clearly and briefly." },
                    new { role = "user", content = prompt }
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://api.openai.com/v1/chat/completions", content);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return StatusCode((int)response.StatusCode, error);
            }

            var resultJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(resultJson);
            var summary = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return Ok(new { summary });
        }

        public class SummaryRequest
        {
            public string Text { get; set; } = string.Empty;
        }
    }
}
