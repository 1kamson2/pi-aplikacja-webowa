using App.Services;
using CommunityToolkit.Maui;
using Core.Algorithm;
using Core.Database;
using Core.Histogram;
using Core.History;
using Core.Image.Processing;
using Core.Services;
using Core.Utility;
using Microsoft.Extensions.Logging;
#if WINDOWS
using Microsoft.AspNetCore.Components.WebView.Maui;
#endif

namespace App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            if (!OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException(
                    "This application is only supported on Windows."
                );
            }
            var builder = MauiApp.CreateBuilder();
            builder.UseMauiApp<App>().UseMauiCommunityToolkit();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
            const string databaseName = "DebugApplicationRespository.db";
#else
            const string databaseName = "ApplicationRespository.db";
#endif
            ApplicationPaths.ApplicationDatabasePath = Path.Combine(
                FileSystem.AppDataDirectory,
                databaseName
            );

            builder.Services.AddMauiBlazorWebView();
            builder.Services.AddSingleton(new AppRepository());
            builder.Services.AddSingleton<AlgorithmSingleton>();
            builder.Services.AddSingleton<HistogramSingleton>();
            builder.Services.AddSingleton<HistorySingleton>();
            builder.Services.AddSingleton<ImageProcessor>();
            builder.Services.AddSingleton<ImageStateService>();
            builder.Services.AddScoped<NotificationsService>();

#if WINDOWS
            BlazorWebViewHandler.BlazorWebViewMapper.AppendToMapping(
                "AllowDrop",
                (handler, view) =>
                {
                    handler.PlatformView.AllowDrop = true;
                }
            );
#endif

            return builder.Build();
        }
    }
}
