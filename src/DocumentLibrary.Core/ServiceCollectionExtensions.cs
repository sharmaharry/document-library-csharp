using DocumentLibrary.Core.Documents;
using Microsoft.Extensions.DependencyInjection;

namespace DocumentLibrary.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers all DocumentLibrary core services into the DI container.</summary>
    public static IServiceCollection AddDocumentLibrary(this IServiceCollection services)
    {
        services.AddScoped<IWordDocumentService, WordDocumentService>();
        services.AddScoped<IExcelDocumentService, ExcelDocumentService>();
        services.AddScoped<ICsvDocumentService, CsvDocumentService>();
        return services;
    }
}
