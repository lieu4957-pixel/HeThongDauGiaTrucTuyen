using Auction.Contracts;
using ProtoBuf.Grpc;

namespace Auction.Grpc;

public class BidValidationService : IBidValidationService
{
    public ValueTask<ValidateBidReply> ValidateAsync(ValidateBidRequest request, CallContext context = default)
    {
        var now = DateTime.Now;

        ValidateBidReply Fail(string message) => new()
        {
            IsValid = false,
            Message = message,
            MinimumAmount = request.CurrentPrice
        };

        if (string.IsNullOrWhiteSpace(request.BidderName))
            return ValueTask.FromResult(Fail("Tên người đặt giá không được để trống."));

        if (request.IsClosed || now >= request.EndTime)
            return ValueTask.FromResult(Fail("Phiên đấu giá đã kết thúc."));

        if (now < request.StartTime)
            return ValueTask.FromResult(Fail("Phiên đấu giá chưa bắt đầu."));

        if (request.Amount <= request.CurrentPrice)
            return ValueTask.FromResult(Fail("Giá đặt phải cao hơn giá hiện tại."));

        return ValueTask.FromResult(new ValidateBidReply
        {
            IsValid = true,
            Message = "OK",
            MinimumAmount = request.CurrentPrice
        });
    }
}
