using AutoMapper;
using ProstoERP.Framework.Common.Extensions;

namespace ProstoERP.Modules.SystemManagement.Core.Mapping;

public sealed class MappingProfile : Profile
{
    public MappingProfile() => this.ApplyMappingsFromAssembly(typeof(MappingProfile).Assembly);
}
