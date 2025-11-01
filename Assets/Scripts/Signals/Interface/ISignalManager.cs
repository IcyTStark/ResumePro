using System;

namespace Utils.Signals
{
    public interface ISignalManager
    {
        void AddListener<T>(Action<T> listener);
        void AddListener<T>(Action listener);
        void RemoveListener<T>(Action<T> listener);
        void RemoveListener<T>(Action listener);
        void SendSignal<T>(T data);
        void SendSignal<T>();
    }
}