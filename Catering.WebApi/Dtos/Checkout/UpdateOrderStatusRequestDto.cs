using System.ComponentModel.DataAnnotations;
using Catering.WebApi.Models.Enums;

namespace Catering.WebApi.Dtos.Checkout;

public sealed class UpdateOrderStatusRequestDto
{
    [Required]
    public OrderStatus Status { get; set; }
}
