namespace Application.Interfaces
{
    public interface IStorageService
    {
        // Recibe la imagen en Base64 desde Angular, el nombre deseado, y retorna la URL pública final
        Task<string> UploadFileAsync(string base64Image, string fileName);
    }
}