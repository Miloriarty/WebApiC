using System.Linq.Expressions;
using AutoMapper;
using WebApi.Repositories;

namespace WebApi.Services;

public interface IReadService<TDto> where TDto : class
{
    Task<(List<TDto> Items, int TotalCount)> GetAllAsync(int page, int pageSize, CancellationToken ct);
    Task<TDto?> GetByIdAsync(int id, CancellationToken ct);
}

public interface ICrudService<TDto, TCreate, TUpdate, TPatch> : IReadService<TDto> where TDto : class
{
    Task<TDto> CreateAsync(TCreate dto, CancellationToken ct);
    Task<TDto?> UpdateAsync(int id, TUpdate dto, CancellationToken ct);
    Task<TDto?> PatchAsync(int id, TPatch dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}

public static class Paging
{
    public const int MaxPageSize = 100;

    public static (int Page, int PageSize) Normalize(int page, int pageSize) =>
        (Math.Max(page, 1), Math.Clamp(pageSize, 1, MaxPageSize));
}

public class ReadService<TEntity, TDto>(IRepository<TEntity> repository, IMapper mapper) : IReadService<TDto>
    where TEntity : class, IHasId
    where TDto : class
{
    protected readonly IRepository<TEntity> Repo = repository;
    protected readonly IMapper Mapper = mapper;

    public Task<(List<TDto> Items, int TotalCount)> GetAllAsync(int page, int pageSize, CancellationToken ct) =>
        GetPageAsync(null, page, pageSize, ct);

    protected async Task<(List<TDto> Items, int TotalCount)> GetPageAsync(
        Expression<Func<TEntity, bool>>? filter, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);

        var items = await Repo.GetPageAsync(page, pageSize, ct, filter);
        var total = await Repo.CountAsync(ct, filter);
        return (Mapper.Map<List<TDto>>(items), total);
    }

    public async Task<TDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var entity = await Repo.GetByIdAsync(id, ct);
        return entity is null ? null : Mapper.Map<TDto>(entity);
    }

    protected async Task EnsureExistsAsync<TOther>(int id, string message, CancellationToken ct) where TOther : class
    {
        if (await Repo.FindAsync<TOther>(id, ct) is null)
            throw new InvalidOperationException(message);
    }
}

public class CrudService<TEntity, TDto, TCreate, TUpdate, TPatch>(IRepository<TEntity> repository, IMapper mapper)
    : ReadService<TEntity, TDto>(repository, mapper), ICrudService<TDto, TCreate, TUpdate, TPatch>
    where TEntity : class, IHasId
    where TDto : class
{
    public async Task<TDto> CreateAsync(TCreate dto, CancellationToken ct)
    {
        var entity = Mapper.Map<TEntity>(dto);
        OnMapped(dto!, entity);
        OnCreating(entity);
        await ValidateAsync(entity, ct);

        Repo.Add(entity);
        await Repo.SaveChangesAsync();

        return await GetByIdAsync(entity.Id, ct)
            ?? throw new InvalidOperationException("Failed to load the newly created record.");
    }

    public Task<TDto?> UpdateAsync(int id, TUpdate dto, CancellationToken ct) => ApplyAsync(id, dto, ct);

    public Task<TDto?> PatchAsync(int id, TPatch dto, CancellationToken ct) => ApplyAsync(id, dto, ct);

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var entity = await Repo.GetByIdAsync(id, ct);
        if (entity is null) return false;

        Repo.Remove(entity);
        await Repo.SaveChangesAsync();
        return true;
    }

    protected virtual void OnMapped(object dto, TEntity entity) { }

    protected virtual void OnCreating(TEntity entity) { }

    protected virtual Task ValidateAsync(TEntity entity, CancellationToken ct) => Task.CompletedTask;

    private async Task<TDto?> ApplyAsync<TSource>(int id, TSource dto, CancellationToken ct)
    {
        var entity = await Repo.GetByIdAsync(id, ct);
        if (entity is null) return null;

        Mapper.Map(dto, entity);
        OnMapped(dto!, entity);
        await ValidateAsync(entity, ct);
        await Repo.SaveChangesAsync();

        return await GetByIdAsync(id, ct);
    }
}
