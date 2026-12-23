using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public interface IRepository<T> where T : class
{
    IQueryable<T> Query();
    void Add(T entity);
}

public class Repository<T>(ShopContext context) : IRepository<T> where T : class
{
    public IQueryable<T> Query() => context.Set<T>();
    public void Add(T entity) => context.Set<T>().Add(entity);
}
