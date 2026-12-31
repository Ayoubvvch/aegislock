using AegisLock.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "AegisLockService";
});
builder.Services.AddHostedService<LockWorker>();

var host = builder.Build();
host.Run();
