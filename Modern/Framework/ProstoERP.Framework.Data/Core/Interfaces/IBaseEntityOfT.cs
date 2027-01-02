namespace ProstoERP.Framework.Data.Core.Interfaces;

public interface IBaseEntity<T> : IBaseEntity
{
    T Id { get; set; }
}
