namespace MaskAL.Domain.Market.Domain.OrderBook.Entities;

/// <summary>
/// Emir defterindeki belirli bir fiyat seviyesindeki miktar bilgisini temsil eden varlık (Entity).
/// </summary>
public class OrderBookEntry
{
    public decimal Price { get; private set; }
    public decimal Amount { get; private set; }

    public OrderBookEntry(decimal price, decimal amount)
    {
        Price = price;
        Amount = amount;
    }

    // Miktarı güncellemek için domain metodu
    public void UpdateAmount(decimal newAmount)
    {
        Amount = newAmount;
    }
}