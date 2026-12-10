var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/", () => Results.Redirect("/frontend/"));
app.MapControllers();

app.Run();

// Makes the application available to the API tests.
public partial class Program { }
