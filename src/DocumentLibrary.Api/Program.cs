using DocumentLibrary.Core;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDocumentLibrary();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DocumentLibrary API",
        Version = "v1",
        Description =
            "Zero-dependency REST API for creating Word (.docx), Excel (.xlsx), and CSV documents from scratch, " +
            "and removing AES-256 password protection from them. " +
            "All document generation uses only .NET BCL (System.IO.Compression + System.Xml). " +
            "Password protection uses AES-256-CBC with PBKDF2 key derivation."
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "DocumentLibrary API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
