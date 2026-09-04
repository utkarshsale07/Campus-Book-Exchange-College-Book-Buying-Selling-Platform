namespace CampusBookExchange.Services
{
    public interface IImageService
    {
        Task<string?> SaveImageAsync(IFormFile? image);
        Task DeleteImageAsync(string? imagePath);
    }
}