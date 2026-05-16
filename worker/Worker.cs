using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Azure.Security.KeyVault.Secrets;

namespace worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IConfiguration _configuration;

    public Worker(
        ILogger<Worker> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        string vaultUrl =
            _configuration["KeyVault:VaultUrl"];

        string queueName =
            _configuration["ServiceBus:QueueName"];

        SecretClient secretClient =
            new SecretClient(
                new Uri(vaultUrl),
                new DefaultAzureCredential()
            );

        KeyVaultSecret secret =
            await secretClient.GetSecretAsync("ServiceBusConnection");

        string connectionString =
            secret.Value;

        _logger.LogInformation("Worker started listening using Key Vault...");

        await using var client =
            new ServiceBusClient(connectionString);

        ServiceBusProcessor processor =
            client.CreateProcessor(queueName);

        processor.ProcessMessageAsync += MessageHandler;

        processor.ProcessErrorAsync += ErrorHandler;

        await processor.StartProcessingAsync();

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task MessageHandler(
        ProcessMessageEventArgs args)
    {
        string body =
            args.Message.Body.ToString();

        _logger.LogInformation($"Message received: {body}");

        await args.CompleteMessageAsync(args.Message);
    }

    private Task ErrorHandler(
        ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception.ToString());

        return Task.CompletedTask;
    }
}
