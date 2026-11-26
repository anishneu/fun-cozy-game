namespace CozyGame.Core
{
    public interface ISaveSystem
    {
        bool Exists(string key);
        bool TryLoad<T>(string key, out T data) where T : class;
        void Save<T>(string key, T data) where T : class;
        void Delete(string key);
    }
}
