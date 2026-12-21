using Microsoft.AspNetCore.SignalR;

namespace Auction.Api.Hubs;

public class AuctionHub : Hub
{
    public async Task JoinAuction(int auctionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"auction_{auctionId}");
        await Clients.Caller.SendAsync("JoinedAuction", auctionId);
    }

    public async Task LeaveAuction(int auctionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"auction_{auctionId}");
        await Clients.Caller.SendAsync("LeftAuction", auctionId);
    }
}
