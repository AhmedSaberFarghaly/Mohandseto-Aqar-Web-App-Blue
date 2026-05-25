using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;

namespace Mohandseto.Models
{
    public class WhatsAppService
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _httpClient;

        public WhatsAppService(IConfiguration config, IHttpClientFactory httpClientFactory)
        {
            _config = config;
            _httpClient = httpClientFactory.CreateClient();
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _config["WhatsApp:AccessToken"]);
        }

        //public async Task SendTemplateMessage(string toNumber, string templateName, object templateVariables)
        //{
        //    var requestBody = new
        //    {
        //        messaging_product = "whatsapp",
        //        to = toNumber,
        //        type = "template",
        //        template = new
        //        {
        //            name = templateName,
        //            language = new { code = "en_US" },
        //            components = new[]
        //            {
        //            new
        //            {
        //                type = "body",
        //                parameters = templateVariables
        //            }
        //        }
        //        }
        //    };

        //    var response = await _httpClient.PostAsync(
        //        $"https://graph.facebook.com/{_config["WhatsApp:ApiVersion"]}/{_config["WhatsApp:PhoneNumberId"]}/messages",
        //        new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json")
        //    );

        //    if (!response.IsSuccessStatusCode)
        //    {
        //        throw new Exception($"Failed to send message: {await response.Content.ReadAsStringAsync()}");
        //    }
        //}
        public async Task SendStaticTemplateMessage(string toNumber, string templateName)
        {
            var requestBody = new
            {
                messaging_product = "whatsapp",
                to = toNumber,
                type = "template",
                template = new
                {
                    name = templateName,
                    language = new { code = "en_US" } // Match your template's language
                }
            };

            var response = await _httpClient.PostAsync(
                $"https://graph.facebook.com/{_config["WhatsApp:ApiVersion"]}/{_config["WhatsApp:PhoneNumberId"]}/messages",
                new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Failed to send message: {await response.Content.ReadAsStringAsync()}");
            }
        }

    }
}
