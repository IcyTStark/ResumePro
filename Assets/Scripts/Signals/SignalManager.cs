using System;
using System.Collections.Generic;

namespace Utils.Signals
{
    public class SignalManager : ISignalManager
    {
        private readonly Dictionary<Type, List<Delegate>> listeners = new Dictionary<Type, List<Delegate>>();

        public void AddListener<T>(Action<T> listener)
        {
            var key = typeof(T);
            AddListenerInternal(key, listener);
        }

        public void AddListener<T>(Action listener)
        {
            var key = typeof(T);
            AddListenerInternal(key, listener);
        }

        private void AddListenerInternal(Type key, Delegate listener)
        {
            if (!listeners.ContainsKey(key))
                listeners[key] = new List<Delegate>();

            if (!listeners[key].Contains(listener))
                listeners[key].Add(listener);
        }

        public void RemoveListener<T>(Action<T> listener)
        {
            var key = typeof(T);
            RemoveListenerInternal(key, listener);
        }

        public void RemoveListener<T>(Action listener)
        {
            var key = typeof(T);
            RemoveListenerInternal(key, listener);
        }

        private void RemoveListenerInternal(Type key, Delegate listener)
        {
            if (!listeners.ContainsKey(key)) return;

            listeners[key].Remove(listener);

            // Remove key if no listeners remain
            if (listeners[key].Count == 0)
                listeners.Remove(key);
        }

        public void SendSignal<T>(T data)
        {
            var key = typeof(T);
            SendSignalInternal(key, data);
        }

        public void SendSignal<T>()
        {
            var key = typeof(T);
            SendSignalInternal(key, null);
        }

        private void SendSignalInternal(Type key, object data)
        {
            if (!listeners.ContainsKey(key))
                return;

            var listenersForKey = new List<Delegate>(listeners[key]); // Copy list to prevent modification during iteration

            for (int i = listenersForKey.Count - 1; i >= 0; i--)
            {
                listenersForKey[i].DynamicInvoke(data);
            }
        }
    }
}