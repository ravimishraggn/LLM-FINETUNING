using FineTuning.Application.Services;
using FineTuning.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IDatasetService,   DatasetService>();
builder.Services.AddScoped<IJobService,       JobService>();
builder.Services.AddScoped<IBenchmarkService, BenchmarkService>();

builder.Services.AddControllers();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new() { Title = "LLM Fine-Tuning API", Version = "v1" }));
builder.Services.AddCors(o =>
    o.AddPolicy("AllowAll", p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.MigrateDb();
app.UseCors("AllowAll");
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Fine-Tuning API v1");
    c.RoutePrefix = string.Empty;
});
app.MapControllers();
app.Run();
