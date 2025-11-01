namespace Nukebox.Games.API.Core.Interfaces
{
    public interface ISerializer
    {
        string Serialize<T>(T obj);
        T Deserialize<T>(string json);
    }
}
