using Microsoft.AspNetCore.Routing;

namespace ProstoERP.Contracts.Common.Interfaces;

public interface IModularEndpoint
{
    void ConfigureEndpoint(IEndpointRouteBuilder routes);
}
