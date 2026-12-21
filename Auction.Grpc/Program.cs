using System.Net;
using Auction.Grpc;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using ProtoBuf.Grpc.Server;

try
{
    var builder = WebApplication.CreateBuilder(args);

    var port = int.TryParse(builder.Configuration["GRPC_PORT"], out var p) ? p : 5033;

    builder.WebHost.ConfigureKestrel(o =>
    {
        o.Listen(IPAddress.Loopback, port, l => l.Protocols = HttpProtocols.Http2);
    });

    builder.Services.AddCodeFirstGrpc();

    var app = builder.Build();

    app.MapGrpcService<BidValidationService>();

    app.Run();
}
catch (Exception ex)
{
    Console.Error.WriteLine("LOI KHOI DONG GRPC:");
    Console.Error.WriteLine(ex);
    Environment.ExitCode = 1;
}
