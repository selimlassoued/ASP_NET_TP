using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbSet<T> Set;

    public GenericRepository(IEnumerable<DbContext> contexts)
        : this(contexts.FirstOrDefault(c => c.Model.FindEntityType(typeof(T)) != null)
               ?? throw new InvalidOperationException(
                   $"Aucun DbContext ne contient l'entité {typeof(T).Name}."))
    {
    }

    protected GenericRepository(DbContext context) => Set = context.Set<T>();

    public IQueryable<T> Query() => Set.AsNoTracking();

    public Task<List<T>> GetAllAsync() => Query().ToListAsync();

    // Entité suivie (tracked) : on peut la modifier puis sauvegarder.
    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        Query().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await Set.AddAsync(entity);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);
}
