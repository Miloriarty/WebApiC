using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WebApi.Models;

namespace WebApi.Repositories;

public interface IRepository<T> where T : class, IHasId
{
    
    Task<List<T>> GetPageAsync(
        int page, int pageSize, CancellationToken ct, Expression<Func<T, bool>>? filter = null);
    Task<int> CountAsync(CancellationToken ct, Expression<Func<T, bool>>? filter = null);
    Task<T?> GetByIdAsync(int id, CancellationToken ct);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken ct);

    Task<TOther?> FindAsync<TOther>(int id, CancellationToken ct) where TOther : class;

    void Add(T entity);
    void Remove(T entity);
    Task SaveChangesAsync();
}

public class Repository<T>(AppDbContext context) : IRepository<T> where T : class, IHasId
{
    protected readonly AppDbContext Context = context;

    protected virtual IQueryable<T> Query => Context.Set<T>();

    public Task<List<T>> GetPageAsync(
        int page, int pageSize, CancellationToken ct, Expression<Func<T, bool>>? filter = null) =>
        Filtered(Query, filter).OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

    public Task<int> CountAsync(CancellationToken ct, Expression<Func<T, bool>>? filter = null) =>
        Filtered(Context.Set<T>(), filter).CountAsync(ct);

    public Task<T?> GetByIdAsync(int id, CancellationToken ct) =>
        Query.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken ct) =>
        Query.OrderBy(x => x.Id).FirstOrDefaultAsync(predicate, ct);

    public async Task<TOther?> FindAsync<TOther>(int id, CancellationToken ct) where TOther : class =>
        await Context.Set<TOther>().FindAsync([id], ct);

    private static IQueryable<T> Filtered(IQueryable<T> query, Expression<Func<T, bool>>? filter) =>
        filter is null ? query : query.Where(filter);

    public void Add(T entity) => Context.Set<T>().Add(entity);

    public void Remove(T entity) => Context.Set<T>().Remove(entity);

    public Task SaveChangesAsync() => Context.SaveChangesAsync();
}
