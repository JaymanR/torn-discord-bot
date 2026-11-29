using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TornDiscordBot.Clients;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Extensions.Startup;

/// <summary>Setup for Torn API access.</summary>
public static class TornExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>Registers the <see cref="ITornClient"/> and its HTTP client.</summary>
        public void AddTornClient()
        {
            builder.Services.AddHttpClient<ITornClient, TornClient>(client =>
            {
                client.BaseAddress = new Uri(TornUrls.ApiBase);
                client.Timeout = TimeSpan.FromSeconds(15);
            });
        }
    }
}
