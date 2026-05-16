using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Azure.Security.KeyVault.Secrets;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WorkController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public WorkController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult GetWork()
        {
            return Ok(new
            {
                message = "GET endpoint working"
            });
        }

        [HttpPost]
        public async Task<IActionResult> PostWork([FromBody] WorkRequest request)
        {
            string vaultUrl = _configuration["KeyVault:VaultUrl"];
            string queueName = _configuration["ServiceBus:QueueName"];

            SecretClient secretClient = new SecretClient(
                new Uri(vaultUrl),
                new DefaultAzureCredential()
            );

            KeyVaultSecret secret =
                await secretClient.GetSecretAsync("ServiceBusConnection");

            string connectionString = secret.Value;

            await using var client =
                new ServiceBusClient(connectionString);

            ServiceBusSender sender =
                client.CreateSender(queueName);

            ServiceBusMessage message =
                new ServiceBusMessage(request.Message);

            await sender.SendMessageAsync(message);

            return Ok(new
            {
                message = "Message sent to Azure Service Bus using Key Vault"
            });
        }
    }

    public class WorkRequest
    {
        public string Message { get; set; }
    }
}
