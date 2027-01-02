namespace ProstoERP.Framework.Data.Core.Interfaces;

public interface IBaseEntity
{
    string? CreatedBy { get; set; }
    DateTimeOffset? CreatedOn { get; set; }
    string? UpdatedBy { get; set; }
    Guid ObjectKey { get; set; }
    DateTimeOffset? UpdatedOn { get; set; }
}
