using System.ComponentModel.DataAnnotations;

namespace Demo.OrderApi.Orders;

public sealed record CreateOrderRequest(
    [Required] string Item,
    [Range(0.01, 1_000_000)] decimal Amount);
