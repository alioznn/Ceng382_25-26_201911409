namespace Catering.WebApi.Models.Enums;

public enum OrderStatus
{
    PendingPayment = 0,
    Paid = 1,
    Preparing = 2,
    Ready = 3,
    Completed = 4,
    Cancelled = 5,

    /// <summary>
    /// Restaurant acknowledged a paid/simulated-paid order before prep.
    /// </summary>
    Confirmed = 6
}
