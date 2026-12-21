using System.Runtime.Serialization;
using System.ServiceModel;
using ProtoBuf.Grpc;

namespace Auction.Contracts;

[DataContract]
public class ValidateBidRequest
{
    [DataMember(Order = 1)] public int AuctionId { get; set; }
    [DataMember(Order = 2)] public string BidderName { get; set; } = "";
    [DataMember(Order = 3)] public decimal Amount { get; set; }
    [DataMember(Order = 4)] public decimal CurrentPrice { get; set; }
    [DataMember(Order = 5)] public DateTime StartTime { get; set; }
    [DataMember(Order = 6)] public DateTime EndTime { get; set; }
    [DataMember(Order = 7)] public bool IsClosed { get; set; }
}

[DataContract]
public class ValidateBidReply
{
    [DataMember(Order = 1)] public bool IsValid { get; set; }
    [DataMember(Order = 2)] public string Message { get; set; } = "";
    [DataMember(Order = 3)] public decimal MinimumAmount { get; set; }
}

[ServiceContract]
public interface IBidValidationService
{
    [OperationContract]
    ValueTask<ValidateBidReply> ValidateAsync(ValidateBidRequest request, CallContext context = default);
}
