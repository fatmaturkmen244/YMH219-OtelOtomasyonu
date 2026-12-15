using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace OtelOtomasyonu.Repositories;

/// <summary>
/// Tüm veritabanı varlıkları için ortak CRUD işlemlerini tanımlayan generic arayüz.
/// </summary>
public interface IRepository<T> where T : class
{
    List<T> TumunuGetir();
    T? IdIleGetir(int id);
    List<T> KosullaGetir(Expression<Func<T, bool>> kosul);
    void Ekle(T varlik);
    void Guncelle(T varlik);
    void Sil(T varlik);
}

/// <summary>
/// Entity Framework Core tabanlı generic depo (Repository) uygulaması.
/// </summary>
public class EfRepository<T> : IRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> DbSet;

    public EfRepository(DbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual List<T> TumunuGetir() => DbSet.ToList();

    public virtual T? IdIleGetir(int id) => DbSet.Find(id);

    public virtual List<T> KosullaGetir(Expression<Func<T, bool>> kosul) => DbSet.Where(kosul).ToList();

    public virtual void Ekle(T varlik)
    {
        DbSet.Add(varlik);
        Context.SaveChanges();
    }

    public virtual void Guncelle(T varlik)
    {
        DbSet.Update(varlik);
        Context.SaveChanges();
    }

    public virtual void Sil(T varlik)
    {
        DbSet.Remove(varlik);
        Context.SaveChanges();
    }
}
