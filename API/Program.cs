using API;
using API.BackgroundTasks;
using Lending.Core.Domain.Models.Request;
using System.Threading.Channels;

var builder = WebApplication.CreateBuilder(args);
builder.Services.RegisterAllServices(builder.Configuration, builder.Environment);

builder.Services.AddControllers()
    .AddXmlDataContractSerializerFormatters();

builder.Services.AddSingleton(sp =>
{
    var options = new BoundedChannelOptions(capacity: 1000) // Tune based on load
    {
        FullMode = BoundedChannelFullMode.Wait
    };
    return Channel.CreateBounded<QueuedLoanRequest>(options);
});
builder.Services.AddHostedService<LoanRequestProcessor>();


var app = builder.Build();

// Configure the HTTP request pipeline.
app.ConfigurePipeline();
await app.RunAsync();
