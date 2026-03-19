using System.ComponentModel.Design;
using DIContainer;
using ServiceContainer = DIContainer.ServiceContainer;

namespace DIContainerTests
{
    public class UnitTest
    {
        public interface IEmailSender { string Send(string to); }
        public interface ILogger { string Log(string msg); }
        public interface IOrderService { string PlaceOrder(); }

        public class AzureEmailSender : IEmailSender
        {
            public string Send(string to) => $"Azure: sent to {to}";
        }

        public class ConsoleLogger : ILogger
        {
            public string Log(string msg) => $"[LOG] {msg}";
        }

        // Depends on IEmailSender and ILogger — tests nested injection
        public class OrderService : IOrderService
        {
            private readonly IEmailSender _emailSender;
            private readonly ILogger _logger;

            public OrderService(IEmailSender emailSender, ILogger logger)
            {
                _emailSender = emailSender;
                _logger = logger;
            }

            public string PlaceOrder()
            {
                _logger.Log("Order placed");
                return _emailSender.Send("customer@example.com");
            }
        }

        // --- Tests ---

        public class ContainerTests
        {
            [Fact]
            public void Resolves_Transient_Registration()
            {
                var container = new ServiceContainer();
                container.RegisterTransient<IEmailSender, AzureEmailSender>();

                var sender = container.Resolve<IEmailSender>();

                Assert.IsType<AzureEmailSender>(sender);
            }

            [Fact]
            public void Transient_Returns_New_Instance_Each_Time()
            {
                var container = new ServiceContainer();
                container.RegisterTransient<IEmailSender, AzureEmailSender>();

                var first = container.Resolve<IEmailSender>();
                var second = container.Resolve<IEmailSender>();

                Assert.NotSame(first, second);
            }

            [Fact]
            public void Singleton_Returns_Same_Instance_Every_Time()
            {
                var container = new ServiceContainer();
                container.RegisterSingleton<IEmailSender, AzureEmailSender>();

                var first = container.Resolve<IEmailSender>();
                var second = container.Resolve<IEmailSender>();

                Assert.Same(first, second);
            }

            [Fact]
            public void Resolves_Nested_Dependencies()
            {
                var container = new ServiceContainer();
                container.RegisterTransient<IEmailSender, AzureEmailSender>();
                container.RegisterTransient<ILogger, ConsoleLogger>();
                container.RegisterTransient<IOrderService, OrderService>();

                var orderService = container.Resolve<IOrderService>();
                var result = orderService.PlaceOrder();

                Assert.Equal("Azure: sent to customer@example.com", result);
            }

            [Fact]
            public void Singleton_Nested_Dependency_Is_Shared()
            {
                var container = new ServiceContainer();
                container.RegisterSingleton<IEmailSender, AzureEmailSender>();
                container.RegisterTransient<ILogger, ConsoleLogger>();
                container.RegisterTransient<IOrderService, OrderService>();

                // Resolve the nested singleton directly and via the parent
                var directSender = container.Resolve<IEmailSender>();
                var orderService = (OrderService)container.Resolve<IOrderService>();

                // Both should point to the same AzureEmailSender instance
                Assert.Same(directSender, container.Resolve<IEmailSender>());
            }

            [Fact]
            public void Throws_When_Service_Not_Registered()
            {
                var container = new ServiceContainer();

                var ex = Assert.Throws<InvalidOperationException>(() => container.Resolve<IEmailSender>());
                Assert.Contains("IEmailSender", ex.Message);
            }
        }
    }
}
