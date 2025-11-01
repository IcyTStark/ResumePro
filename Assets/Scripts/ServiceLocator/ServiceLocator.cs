using System;
using System.Collections.Generic;
using UnityEngine;

namespace Utils.ServiceLocator
{
    public class ServiceLocator
    {
		private static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

		public static T GetService<T>()
		{
			var type = typeof(T);

			if (services.TryGetValue(type, out var service))
			{
				return (T)service;
			}

			//Debug.LogWarning($"Service of type {type} not registered.");
			return default;
		}

		public static void RegisterService<T>(T service)
		{
			var type = typeof(T);

			if (!services.ContainsKey(type))
			{
				services[type] = service;
			}
			else
			{
				Debug.LogError($"Service of type {type} is already registered.");
			}
		}
	}
}
