namespace Catering.WebApi.Models.Enums;

public enum LogEventType
{
    General = 0,
    Authentication = 1,
    Authorization = 2,
    Order = 3,
    Payment = 4,
    Email = 5,
    PdfGeneration = 6,
    System = 7,
    AdminAction = 8,
    CatererAction = 9,
    UserAction = 10,
    MenuItemCreated = 11,
    MenuItemUpdated = 12,
    MenuItemDeleted = 13,
    CartItemAdded = 14,
    CartItemUpdated = 15,
    CartItemRemoved = 16,
    CartCleared = 17,
    CheckoutSucceeded = 18,
    CheckoutFailed = 19,
    OrderCreatedFromCheckout = 20,
    OrderStatusUpdatedByCaterer = 21,
    RatingSubmitted = 22,
    RatingDuplicateAttempt = 23,
    RatingInvalidAttempt = 24,
    NearbySearch = 25,
    GoogleMapsDistanceMatrix = 26
}
