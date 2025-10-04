using System.Net.Http.Headers;
using System.Text.Json;
using System.Text;

namespace ServiceA.Services
{
    public class ClientCredentialsAuthHandler : DelegatingHandler
    {
        private readonly IHttpClientFactory _factory;
        public ClientCredentialsAuthHandler(IHttpClientFactory factory)
        {
            _factory = factory;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var client = _factory.CreateClient();
            var content = new StringContent("{\"client_id\":\"serviceA\",\"client_secret\":\"secret\"}", Encoding.UTF8, "application/json");
            var resp = await client.PostAsync("http://authserver:5000/connect/token", content);
            var tokenObj = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var token = tokenObj.RootElement.GetProperty("access_token").GetString();

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
