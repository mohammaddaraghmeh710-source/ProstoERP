namespace ProstoERP.Framework.Data.Core.Interfaces;

public interface IDeleteLocalization
{
    bool IsDeleted { get; set; }
    public string Locale { set; get; }
}
