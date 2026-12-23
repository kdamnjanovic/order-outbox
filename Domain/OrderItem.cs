namespace Domain;

public class OrderItem
{
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    // A price change tomorrow must not change today's receipt.
    public decimal UnitPrice { get; set; }
}
