using Azure.Storage.Blobs;
using Microsoft.Extensions.Options;

namespace AzureWebsite.Net9
{
    public sealed class StorageOptions
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string Container { get; set; } = string.Empty;
    }

    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Bind configuration
            builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));

            // Azure Blob client as singleton
            builder.Services.AddSingleton(sp =>
            {
                var cfg = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
                return new BlobServiceClient(cfg.ConnectionString);
            });

            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
