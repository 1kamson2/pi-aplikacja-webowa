using Core.Algorithm;
using Core.Histogram;
using Core.History;
using Core.Image.Processing;
using Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace App.Services;

public static class ApplicationServices
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<AlgorithmSingleton>();
        services.AddSingleton<HistogramSingleton>();
        services.AddSingleton<HistorySingleton>();
        services.AddSingleton<ImageProcessor>();
        services.AddSingleton<ImageStateService>();
        services.AddScoped<NotificationsService>();
    }
}
