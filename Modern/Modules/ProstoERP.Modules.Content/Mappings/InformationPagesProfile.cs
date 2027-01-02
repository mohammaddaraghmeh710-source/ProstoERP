using ProstoERP.Contracts.Common.Mobile;
using ProstoERP.Contracts.Content.InformationPages;
using ProstoERP.Modules.Content.Core;
using MappingProfile = AutoMapper.Profile;

namespace ProstoERP.Modules.Content.Mappings;

public sealed class InformationPagesProfile : MappingProfile
{
    public InformationPagesProfile()
    {
        CreateMap<EmployeeSession, InformationPagesRequest>()
            .ConvertUsing(session => new InformationPagesRequest { UserID = session.UserID });
        CreateMap<InformationPage, InformationPageResponse>();
    }
}
