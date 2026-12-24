using CountryDocumentSubmission.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CountryDocumentSubmission.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISubmissionService, SubmissionService>();
        return services;
    }
}
