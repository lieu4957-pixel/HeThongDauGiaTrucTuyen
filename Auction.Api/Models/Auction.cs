namespace Auction.Api.Models;

public class AuctionItem
{
    public int Id { get; set; }
    public string ProductName { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal StartPrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsClosed { get; set; }
    public List<AuctionBid> BidHistory { get; set; } = new();
}

public class AuctionBid
{
    public int Id { get; set; }
    public int AuctionItemId { get; set; }
    public string BidderName { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime BidTime { get; set; }
}

public record CreateAuctionRequest(string ProductName, DateTime StartTime, DateTime EndTime, decimal StartPrice);

public record PlaceBidRequest(string BidderName, decimal Amount);
