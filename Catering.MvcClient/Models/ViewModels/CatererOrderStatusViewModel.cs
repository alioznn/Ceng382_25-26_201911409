using Catering.MvcClient.Models.Enums;

namespace Catering.MvcClient.Models.ViewModels;

public sealed class CatererOrderStatusViewModel
{
    public int OrderId { get; set; }
    public OrderStatus Status { get; set; }
}
