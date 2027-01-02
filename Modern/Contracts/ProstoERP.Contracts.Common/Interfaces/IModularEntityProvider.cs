using Microsoft.EntityFrameworkCore;

namespace ProstoERP.Contracts.Common.Interfaces;

public interface IModularEntityProvider
{
    void Configure(ModelBuilder modelBuilder);
}
