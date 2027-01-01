namespace Catalog.Application.DTOs.Reservations;

public sealed record ReservationResult(
    bool Succeeded,
    bool AlreadyProcessed,
    IReadOnlyList<Guid> UnavailableProductIds)
{
    public static ReservationResult Success() => new(true, false, []);

    public static ReservationResult Failed(IReadOnlyList<Guid> unavailableProductIds) =>
        new(false, false, unavailableProductIds);

    public static ReservationResult Duplicate(bool succeeded) =>
        new(succeeded, true, []);
}