using AutoMapper;

namespace ProstoERP.Contracts.Common.Interfaces;

public interface IMapTo<TSource>
{
    void Mapping(Profile profile)
    {
        profile.CreateMap(typeof(TSource), GetType()).ReverseMap();
    }
}
