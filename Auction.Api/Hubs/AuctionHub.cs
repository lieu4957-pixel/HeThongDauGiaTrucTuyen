using Microsoft.AspNetCore.SignalR;

public class AuctionHub : Hub
{
    public async Task JoinAuction(int auctionId)
    {
        string groupName = $"auction_{auctionId}";

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            groupName
        );

        await Clients.Caller.SendAsync(
            "JoinedAuction",
            auctionId
        );
    }

    public async Task LeaveAuction(int auctionId)
    {
        string groupName = $"auction_{auctionId}";

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            groupName
        );

        await Clients.Caller.SendAsync(
            "LeftAuction",
            auctionId
        );
    }
}
