using Auction.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Auction.Api.Data;

public class AuctionDbContext : DbContext
{
    public AuctionDbContext(DbContextOptions<AuctionDbContext> options) : base(options)
    {
    }

    public DbSet<AuctionItem> Auctions => Set<AuctionItem>();
    public DbSet<AuctionBid> Bids => Set<AuctionBid>();
}
