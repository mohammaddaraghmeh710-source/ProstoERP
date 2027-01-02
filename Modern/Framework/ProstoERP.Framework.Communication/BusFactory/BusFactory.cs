using Microsoft.AspNetCore.Builder;

namespace ProstoERP.Framework.Communication.BusFactory;

public class BusFactory
{
    private readonly WebApplicationBuilder _builder;

    private BusFactory(WebApplicationBuilder builder)
    {
        _builder = builder;
    }

    public static BusFactory CreateHostBuilder(WebApplicationBuilder builder)
    {
        return new BusFactory(builder);
    }

    /// <summary>
    /// The bus clients are deliberately not resolved here: doing so would build a throwaway service provider
    /// off the still-unbuilt service collection. <see cref="BusBuilder" /> resolves them from the application's
    /// own provider once <see cref="BusBuilder.Build" /> has run.
    /// </summary>
    public BusBuilder CreateBusBuilder()
    {
        return new BusBuilder(_builder);
    }
}
