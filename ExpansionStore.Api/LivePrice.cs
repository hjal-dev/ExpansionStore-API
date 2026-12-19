namespace ExpansionStore.Api;

public class LivePrice
{
    public LivePrice(int price, int oldPrice)
    {
        Price = price;
        OldPrice = oldPrice;
    }

    public int Price { get; }

    public int OldPrice { get; }
}
