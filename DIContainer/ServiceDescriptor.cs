namespace DIContainer
{
    public class ServiceDescriptor
    {
        public Type ServiceType { get; }           // e.g. IEmailSender
        public Type ImplementationType { get; }    // e.g. AzureEmailSender
        public ServiceLifetime Lifetime { get; }

        public ServiceDescriptor(Type serviceType, Type implementationType, ServiceLifetime lifetime)
        {
            ServiceType = serviceType;
            ImplementationType = implementationType;
            Lifetime = lifetime;
        }
    }
}
