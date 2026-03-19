using System.Reflection;

namespace DIContainer
{
    public class ServiceContainer
    {
        private readonly Dictionary<Type, ServiceDescriptor> _descriptors = new();
        private readonly Dictionary<Type, object> _singletonCache = new();

        // --- Registration API ---

        public void Register<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Transient)
            where TImplementation : TService
        {
            var descriptor = new ServiceDescriptor(typeof(TService), typeof(TImplementation), lifetime);
            _descriptors[typeof(TService)] = descriptor;
        }

        public void RegisterSingleton<TService, TImplementation>()
            where TImplementation : TService
            => Register<TService, TImplementation>(ServiceLifetime.Singleton);

        public void RegisterTransient<TService, TImplementation>()
            where TImplementation : TService
            => Register<TService, TImplementation>(ServiceLifetime.Transient);

        // --- Resolution API ---

        public T Resolve<T>() => (T)Resolve(typeof(T));

        private object Resolve(Type serviceType)
        {
            if (!_descriptors.TryGetValue(serviceType, out var descriptor))
                throw new InvalidOperationException($"No registration found for '{serviceType.Name}'. Did you forget to register it?");

            if (descriptor.Lifetime == ServiceLifetime.Singleton)
            {
                if (!_singletonCache.TryGetValue(serviceType, out var cached))
                {
                    cached = CreateInstance(descriptor.ImplementationType);
                    _singletonCache[serviceType] = cached;
                }
                return cached;
            }

            // Transient — always create a new one
            return CreateInstance(descriptor.ImplementationType);
        }

        private object CreateInstance(Type type)
        {
            // Pick the constructor with the most parameters (greedy strategy)
            var constructor = type
                .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .OrderByDescending(c => c.GetParameters().Length)
                .FirstOrDefault()
                ?? throw new InvalidOperationException($"No public constructor found on '{type.Name}'.");

            // Recursively resolve each constructor parameter
            var parameters = constructor
                .GetParameters()
                .Select(p => Resolve(p.ParameterType))
                .ToArray();

            return constructor.Invoke(parameters);
        }
    }
}
