using System.ComponentModel.DataAnnotations;

namespace Demo.PaymentApi.Payments;

public sealed record CreatePaymentRequest(
    [Required] Guid? OrderId,
    [Range(0.01, 1_000_000)] decimal Amount);
