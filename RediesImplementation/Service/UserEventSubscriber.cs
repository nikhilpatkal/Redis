using StackExchange.Redis;

namespace RediesImplementation.Service
{
  public class UserEventSubscriber : BackgroundService
  {
    private readonly IConnectionMultiplexer _redis;

    public UserEventSubscriber(IConnectionMultiplexer redis)
    {
      _redis = redis;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
      var subscriber = _redis.GetSubscriber();

      await subscriber.SubscribeAsync("user-events", (channel, message) =>
      {
        Console.WriteLine($"[EVENT RECEIVED] {message}");
      });
    }
  }
}
