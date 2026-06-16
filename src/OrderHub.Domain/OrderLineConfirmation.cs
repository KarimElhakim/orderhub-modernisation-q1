namespace OrderHub.Domain;

public class OrderLineConfirmation
{
    public string ProductSku { get; }
    public int Quantity { get; }
    public decimal LineTotal { get; }

    public OrderLineConfirmation(string productSku, int quantity, decimal lineTotal)
    {
        ProductSku = productSku;
        Quantity = quantity;
        LineTotal = lineTotal;
    }
}
