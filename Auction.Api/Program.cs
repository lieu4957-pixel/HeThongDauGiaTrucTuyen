using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var auctions = new List<Auction>();

app.MapGet("/auctions", () =>
{
    return Results.Ok(auctions);
});

app.MapGet("/auctions/{id:int}", (int id) =>
{
    var auction = auctions.FirstOrDefault(a => a.Id == id);

    if (auction == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy phiên đấu giá."
        });
    }

    return Results.Ok(auction);
});

app.MapPost("/auctions", ([FromBody] CreateAuctionRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.ProductName))
    {
        return Results.BadRequest(new
        {
            message = "Tên sản phẩm không được để trống."
        });
    }

    if (request.StartPrice <= 0)
    {
        return Results.BadRequest(new
        {
            message = "Giá khởi điểm phải lớn hơn 0."
        });
    }

    if (request.EndTime <= request.StartTime)
    {
        return Results.BadRequest(new
        {
            message = "Thời gian kết thúc phải sau thời gian bắt đầu."
        });
    }

    var auction = new Auction
    {
        Id = auctions.Count == 0
            ? 1
            : auctions.Max(a => a.Id) + 1,

        ProductName = request.ProductName,
        StartTime = request.StartTime,
        EndTime = request.EndTime,
        StartPrice = request.StartPrice,
        CurrentPrice = request.StartPrice,
        BidHistory = new List<AuctionBid>(),
        IsClosed = false
    };

    auctions.Add(auction);

    return Results.Created(
        $"/auctions/{auction.Id}",
        auction
    );
});

app.MapPost(
    "/auctions/{id:int}/bids",
    async (
        int id,
        [FromBody] PlaceBidRequest request,
        IHubContext<AuctionHub> hub) =>
    {
        var auction = auctions.FirstOrDefault(a => a.Id == id);

        if (auction == null)
        {
            return Results.NotFound(new
            {
                message = "Không tìm thấy phiên đấu giá."
            });
        }

        if (auction.IsClosed)
        {
            return Results.BadRequest(new
            {
                message = "Phiên đấu giá đã đóng."
            });
        }

        if (string.IsNullOrWhiteSpace(request.BidderName))
        {
            return Results.BadRequest(new
            {
                message = "Tên người đặt giá không được để trống."
            });
        }

        if (request.Amount <= auction.CurrentPrice)
        {
            return Results.BadRequest(new
            {
                message = "Giá đặt phải cao hơn giá hiện tại."
            });
        }

        var now = DateTime.Now;

        if (now < auction.StartTime)
        {
            return Results.BadRequest(new
            {
                message = "Phiên đấu giá chưa bắt đầu."
            });
        }

        if (now >= auction.EndTime)
        {
            auction.IsClosed = true;

            return Results.BadRequest(new
            {
                message = "Phiên đấu giá đã kết thúc."
            });
        }

        var bid = new AuctionBid
        {
            Id = auction.BidHistory.Count == 0
                ? 1
                : auction.BidHistory.Max(b => b.Id) + 1,

            BidderName = request.BidderName,
            Amount = request.Amount,
            BidTime = now
        };

        auction.BidHistory.Add(bid);

        auction.CurrentPrice = request.Amount;

        await hub.Clients
            .Group($"auction_{id}")
            .SendAsync(
                "BidReceived",
                new
                {
                    auctionId = id,
                    bidderName = bid.BidderName,
                    amount = bid.Amount,
                    bidTime = bid.BidTime,
                    currentPrice = auction.CurrentPrice
                }
            );

        return Results.Created(
            $"/auctions/{id}/bids",
            bid
        );
    }
);

app.MapGet("/auctions/{id:int}/bids", (int id) =>
{
    var auction = auctions.FirstOrDefault(a => a.Id == id);

    if (auction == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy phiên đấu giá."
        });
    }

    return Results.Ok(
        auction.BidHistory.OrderByDescending(b => b.BidTime)
    );
});

app.MapGet("/auctions/{id:int}/winner", (int id) =>
{
    var auction = auctions.FirstOrDefault(a => a.Id == id);

    if (auction == null)
    {
        return Results.NotFound(new
        {
            message = "Không tìm thấy phiên đấu giá."
        });
    }

    if (DateTime.Now < auction.EndTime && !auction.IsClosed)
    {
        return Results.BadRequest(new
        {
            message = "Phiên đấu giá chưa đóng."
        });
    }

    var winner = auction.BidHistory
        .OrderByDescending(b => b.Amount)
        .FirstOrDefault();

    return Results.Ok(new
    {
        auctionId = auction.Id,
        productName = auction.ProductName,
        winner = winner?.BidderName,
        winningPrice = winner?.Amount
    });
});

app.MapHub<AuctionHub>("/auctionHub");

app.Run();

public class Auction
{
    public int Id { get; set; }

    public string ProductName { get; set; } = "";

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public decimal StartPrice { get; set; }

    public decimal CurrentPrice { get; set; }

    public List<AuctionBid> BidHistory { get; set; }
        = new List<AuctionBid>();

    public bool IsClosed { get; set; } = false;
}

public class AuctionBid
{
    public int Id { get; set; }

    public string BidderName { get; set; } = "";

    public decimal Amount { get; set; }

    public DateTime BidTime { get; set; }
}

public class CreateAuctionRequest
{
    public string ProductName { get; set; } = "";

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public decimal StartPrice { get; set; }
}

public class PlaceBidRequest
{
    public string BidderName { get; set; } = "";

    public decimal Amount { get; set; }
}

