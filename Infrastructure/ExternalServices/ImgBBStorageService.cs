using Application.Interfaces;
using System.Net.Http.Json;

namespace Infrastructure.ExternalServices
{
    public class ImgBBStorageService : IStorageService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        // 👈 Recibimos la ApiKey directamente como un string común y corriente
        public ImgBBStorageService(HttpClient httpClient, string apiKey)
        {
            _httpClient = httpClient;
            _apiKey = apiKey;
        }

        public async Task<string> UploadFileAsync(string base64Image, string fileName)
        {
            if (base64Image.Contains(","))
            {
                base64Image = base64Image.Split(',')[1];
            }

            var content = new MultipartFormDataContent();
            content.Add(new StringContent(base64Image), "image");
            content.Add(new StringContent(fileName), "name");

            var response = await _httpClient.PostAsync($"https://api.imgbb.com/1/upload?key={_apiKey}", content);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("Error al subir la imagen a los servidores de ImgBB.");
            }

            var result = await response.Content.ReadFromJsonAsync<ImgBBResponse>();
            return result?.Data?.Url ?? string.Empty;
        }
    }

    public class ImgBBResponse { public ImgBBData? Data { get; set; } }
    public class ImgBBData { public string Url { get; set; } = string.Empty; }
}