using AutoMapper;
using ProstoERP.Contracts.Common.Mobile;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Request;
using ProstoERP.Contracts.Content.Contracts.InformationPage.Response;
using ProstoERP.Framework.Common.Extensions;
using ProstoERP.Modules.Content.Persistence.Legacy;

namespace ProstoERP.Modules.Content.Core.Mapping;

public sealed class MappingProfile : Profile
{
    public MappingProfile()
    {
        this.ApplyMappingsFromAssembly(typeof(MappingProfile).Assembly);

        // Compatibility mappings are one-way. The authenticated session owns the actor ID.
        CreateMap<EmployeeSession, InformationPagesRequest>()
            .ConvertUsing(session => new InformationPagesRequest { UserID = session.UserID });
        CreateMap<InformationPageRow, InformationPageResponse>();
        CreateMap<(IReadOnlyList<InformationPageResponse> Pages, EmployeeSession Session), InformationPagesResponse>()
            .ConvertUsing(source => new InformationPagesResponse(source.Item1, source.Item2));
    }
}
