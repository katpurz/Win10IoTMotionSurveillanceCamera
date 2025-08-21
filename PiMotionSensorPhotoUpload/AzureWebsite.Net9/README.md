# AzureWebsite.Net9

This project is the ASP.NET Core (.NET 9) migration of the legacy AzureWebsite (ASP.NET MVC 5).

Configuration
- appsettings.json -> Storage:ConnectionString and Storage:Container
- For production, use Azure App Service settings or user-secrets locally.

Run
- dotnet run --project AzureWebsite.Net9/AzureWebsite.Net9.csproj
