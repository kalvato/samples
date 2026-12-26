namespace OrderDesk.Data;

public static class ShippingCosts
{
    public static decimal Of(ShippingMethod method) => method switch
    {
        ShippingMethod.Express => 14.90m,
        ShippingMethod.Standard => 5.90m,
        _ => 0,
    };
}
