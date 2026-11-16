using Demo.PaymentApi.Chaos;
using Demo.PaymentApi.Payments;

namespace Demo.PaymentApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            // Chaos: current mode (shared by all requests) + the filter that applies it.
            builder.Services.AddSingleton<IChaosState, ChaosState>();
            builder.Services.AddScoped<ChaosActionFilter>();

            // Payments are kept in memory, only for the demo.
            builder.Services.AddSingleton<IPaymentStore, InMemoryPaymentStore>();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            // No HTTPS redirect and no auth: this is a local fake service called over plain http.
            app.MapControllers();

            app.Run();
        }
    }
}
