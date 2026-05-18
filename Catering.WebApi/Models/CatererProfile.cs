namespace Catering.WebApi.Models;

public class CatererProfile
{
    public int Id { get; set; }
    public int AppUserId { get; set; }
    public string BusinessName { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string AddressLine { get; set; } = null!;
    public string City { get; set; } = null!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Phone { get; set; }

    public AppUser AppUser { get; set; } = null!;
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
