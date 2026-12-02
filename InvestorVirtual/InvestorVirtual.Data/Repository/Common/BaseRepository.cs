namespace InvestorVirtual.Data.Repository.Common;

using Microsoft.EntityFrameworkCore;

using InvestorVirtual.Data.Repository.Contracts.Common;
using Microsoft.EntityFrameworkCore.Storage;

public abstract class BaseRepository<TEntity>(ApplicationDbContext context) : IRepository<TEntity>, IDisposable
    where TEntity : class
{
    protected ApplicationDbContext DbContext { get; } = context;
    protected DbSet<TEntity> DbSet { get; } = context.Set<TEntity>();

    public IQueryable<TEntity> All()
    {
        return DbSet.AsQueryable();
    }

    public IQueryable<TEntity> AllAsNoTracking()
    {
        return DbSet
            .AsNoTracking()
            .AsQueryable();
    }

    public void Add(TEntity entity)
    {
        DbSet.Add(entity);
    }

    public async Task AddAsync(TEntity entity)
    {
        await DbSet.AddAsync(entity);
    }

    public void AddRange(IEnumerable<TEntity> entityCollection)
    {
        DbSet.AddRange(entityCollection);
    }

    public async Task AddRangeAsync(IEnumerable<TEntity> entityCollection)
    {
        await DbSet.AddRangeAsync(entityCollection);
    }

    public void Update(TEntity entity)
    {
        DbSet.Update(entity);
    }

    public void UpdateRange(IEnumerable<TEntity> entityCollection)
    {
        DbSet.UpdateRange(entityCollection);
    }

    public void Remove(TEntity entity)
    {
        DbSet.Remove(entity);
    }

    public void RemoveRange(IEnumerable<TEntity> entityCollection)
    {
        DbSet.RemoveRange(entityCollection);
    }

    public int SaveChanges()
    {
        return DbContext.SaveChanges();
    }

    public async Task<int> SaveChangesAsync()
    {
        return await DbContext.SaveChangesAsync();
    }

    public void Dispose()
    {
        DbContext.Dispose();
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await DbContext.Database.BeginTransactionAsync();
    }
}
