using AspCoreFirstApp.Data;

namespace AspCoreFirstApp.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public UnitOfWork(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public Task<int> SaveCatalogAsync() => _catalog.SaveChangesAsync();
    public Task<int> SaveRentalAsync() => _rental.SaveChangesAsync();
}
