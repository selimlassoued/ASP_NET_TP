namespace AspCoreFirstApp.Repositories;

// Deux bases, donc deux sauvegardes : aucune transaction ne couvre les deux.
public interface IUnitOfWork
{
    Task<int> SaveCatalogAsync();
    Task<int> SaveRentalAsync();
}
