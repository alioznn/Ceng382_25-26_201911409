using Catering.MvcClient.Models.Api;
using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class DashboardViewModel
{
    public UserRole Role { get; set; }
    public AdminDashboardDto? Admin { get; set; }
    public CatererDashboardDto? Caterer { get; set; }
    public UserDashboardDto? User { get; set; }
}
