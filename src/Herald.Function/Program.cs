using JetBrains.Annotations;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;

namespace Herald.Function;

[UsedImplicitly]
public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = FunctionsApplication.CreateBuilder(args);

        builder.ConfigureFunctionsWebApplication();
        builder.ConfigureServices();

        await builder.Build().RunAsync();
    }
}
