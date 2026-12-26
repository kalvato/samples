namespace StockRoom.Data;

/// <summary>
/// Why the amounts change in this request. The buttons fill it in.
/// Somebody who types a new amount has counted, so that is what it says at the start.
/// </summary>
public class StockReason
{
    public MovementKind Kind { get; set; } = MovementKind.Counted;

    public string? Note { get; set; }
}
