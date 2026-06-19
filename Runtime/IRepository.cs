using System.Collections.Generic;

namespace LRT.Smith.Database
{
    public interface IReadOnlyRepository<out T> where T : Data
    {
        T GetById(string id);
        IReadOnlyList <T> GetAll();
        bool Exists(string id);
    }

    public interface IRepository<T> : IReadOnlyRepository<T> where T : Data
    {
        List<T> GetByIds(params string[] ids);
        T Create(T entry);
        T UpdateOne(T updated);
        T Upsert(T entry);
        bool Delete(string id);
    }
}
