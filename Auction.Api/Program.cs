using Auction.Api.Data;
using Auction.Api.Hubs;
using Auction.Api.Models;
using Auction.Contracts;
using Grpc.Net.Client;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ProtoBuf.Grpc.Client;

try
{
    SQLitePCL.Batteries_V2.Init();

    var builder = WebApplication.CreateBuilder(args);
    var dbPath = Path.Combine(builder.Environment.ContentRootPath, "auction_v2.db");

    builder.Services.AddSignalR();
    builder.Services.AddOpenApi();
    builder.Services.AddDbContext<AuctionDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

    var grpcUrl = builder.Configuration["BidValidation:Url"] ?? "http://127.0.0.1:5033";
    var grpcChannel = GrpcChannel.ForAddress(grpcUrl);
    builder.Services.AddSingleton(grpcChannel.CreateGrpcService<IBidValidationService>());

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        scope.ServiceProvider.GetRequiredService<AuctionDbContext>().Database.EnsureCreated();
    }

    app.MapOpenApi();

    var bidLock = new SemaphoreSlim(1, 1);

    app.MapGet("/", () => Results.Ok(new { service = "Auction.Api", status = "running" }));

    app.MapGet("/auctions", async (AuctionDbContext db) =>
        Results.Ok(await db.Auctions.AsNoTracking().ToListAsync()));

    app.MapGet("/auctions/{id:int}", async (int id, AuctionDbContext db) =>
    {
        var auction = await db.Auctions.AsNoTracking()
            .Include(a => a.BidHistory)
            .FirstOrDefaultAsync(a => a.Id == id);

        return auction is null
            ? Results.NotFound(new { message = "Không tìm thấy phiên đấu giá." })
            : Results.Ok(auction);
    });

    app.MapPost("/auctions", async (CreateAuctionRequest request, AuctionDbContext db) =>
    {
        if (string.IsNullOrWhiteSpace(request.ProductName))
            return Results.BadRequest(new { message = "Tên sản phẩm không được để trống." });

        if (request.StartPrice <= 0)
            return Results.BadRequest(new { message = "Giá khởi điểm phải lớn hơn 0." });

        if (request.EndTime <= request.StartTime)
            return Results.BadRequest(new { message = "Thời gian kết thúc phải sau thời gian bắt đầu." });

        var auction = new AuctionItem
        {
            ProductName = request.ProductName.Trim(),
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            StartPrice = request.StartPrice,
            CurrentPrice = request.StartPrice
        };

        db.Auctions.Add(auction);
        await db.SaveChangesAsync();

        return Results.Created($"/auctions/{auction.Id}", auction);
    });

    app.MapPost("/auctions/{id:int}/bids", async (
        int id,
        PlaceBidRequest request,
        AuctionDbContext db,
        IBidValidationService validator,
        IHubContext<AuctionHub> hub) =>
    {
        if (string.IsNullOrWhiteSpace(request.BidderName))
            return Results.BadRequest(new { message = "Tên người đặt giá không được để trống." });

        await bidLock.WaitAsync();
        try
        {
            var auction = await db.Auctions.FirstOrDefaultAsync(a => a.Id == id);

            if (auction is null)
                return Results.NotFound(new { message = "Không tìm thấy phiên đấu giá." });

            var now = DateTime.Now;

            if (!auction.IsClosed && now >= auction.EndTime)
            {
                auction.IsClosed = true;
                await db.SaveChangesAsync();
            }

            ValidateBidReply reply;
            try
            {
                reply = await validator.ValidateAsync(new ValidateBidRequest
                {
                    AuctionId = id,
                    BidderName = request.BidderName.Trim(),
                    Amount = request.Amount,
                    CurrentPrice = auction.CurrentPrice,
                    StartTime = auction.StartTime,
                    EndTime = auction.EndTime,
                    IsClosed = auction.IsClosed
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("LOI GRPC: " + ex.Message);
                return Results.Json(
                    new { message = "Dịch vụ kiểm tra giá (gRPC) không khả dụng." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            if (!reply.IsValid)
                return Results.BadRequest(new { message = reply.Message });

            var bid = new AuctionBid
            {
                AuctionItemId = id,
                BidderName = request.BidderName.Trim(),
                Amount = request.Amount,
                BidTime = now
            };

            db.Bids.Add(bid);
            auction.CurrentPrice = request.Amount;
            await db.SaveChangesAsync();

            await hub.Clients.Group($"auction_{id}").SendAsync("BidAccepted", new
            {
                auctionId = id,
                bidderName = bid.BidderName,
                amount = bid.Amount,
                bidTime = bid.BidTime,
                currentPrice = auction.CurrentPrice
            });

            return Results.Created($"/auctions/{id}/bids", new
            {
                bid.Id,
                bid.BidderName,
                bid.Amount,
                bid.BidTime
            });
        }
        finally
        {
            bidLock.Release();
        }
    });

    app.MapGet("/auctions/{id:int}/bids", async (int id, AuctionDbContext db) =>
    {
        if (!await db.Auctions.AnyAsync(a => a.Id == id))
            return Results.NotFound(new { message = "Không tìm thấy phiên đấu giá." });

        var bids = await db.Bids.AsNoTracking().Where(b => b.AuctionItemId == id).ToListAsync();

        return Results.Ok(bids.OrderByDescending(b => b.BidTime));
    });

    app.MapGet("/auctions/{id:int}/winner", async (int id, AuctionDbContext db) =>
    {
        var auction = await db.Auctions.AsNoTracking()
            .Include(a => a.BidHistory)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (auction is null)
            return Results.NotFound(new { message = "Không tìm thấy phiên đấu giá." });

        if (DateTime.Now < auction.EndTime && !auction.IsClosed)
            return Results.BadRequest(new { message = "Phiên đấu giá chưa đóng." });

        var winner = auction.BidHistory.OrderByDescending(b => b.Amount).FirstOrDefault();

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
}
catch (Exception ex)
{
    Console.Error.WriteLine("LOI KHOI DONG:");
    Console.Error.WriteLine(ex);
    Environment.ExitCode = 1;
}
