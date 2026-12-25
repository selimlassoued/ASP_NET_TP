using System.Linq.Expressions;

namespace AspCoreFirstApp.Repositories;

public interface IGenericRepository<T> where T : class
{
    // Requête de lecture non exécutée : le service la complète (Where, Select, OrderBy...).
    IQueryable<T> Query();

    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);

    // Ces trois méthodes n'écrivent rien en base : voir IUnitOfWork.
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
