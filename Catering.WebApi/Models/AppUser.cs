using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Models;

public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public UserRole Role { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public CatererProfile? CatererProfile { get; set; }
    public Cart? Cart { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Rating> RatingsWritten { get; set; } = new List<Rating>();
    public ICollection<SystemLog> SystemLogs { get; set; } = new List<SystemLog>();
}
