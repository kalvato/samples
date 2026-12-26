using Microsoft.EntityFrameworkCore;

namespace OrderDesk.Data;

public static class Totals
{
    /// <summary>Adds up the lines of an order again. Returns false when the customer has paid more than the new total.</summary>
    public static async Task<bool> UpdateAsync(OrderDeskDb db, int orderId, int withoutLine = 0)
    {
        var lines = db.OrderLines.Where(l => l.OrderId == orderId && l.Id != withoutLine);
        var subtotal = await lines.SumAsync(l => l.Quantity * l.UnitPrice);
        await db.Orders.Where(o => o.Id == orderId).ExecuteUpdateAsync(set => set
            .SetProperty(o => o.Subtotal, subtotal)
            .SetProperty(o => o.Total, o => subtotal + o.ShippingCost));
        return !await db.Orders.AnyAsync(o => o.Id == orderId && o.PaidAmount > o.Total);
    }
}
