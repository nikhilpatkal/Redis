  using StackExchange.Redis;

namespace RediesImplementation.Service
{
  public class Redies_Service
  {
    private readonly IDatabase _redis;
    public Redies_Service(IConnectionMultiplexer redis)
    {
      _redis = redis.GetDatabase();
    }

    public async Task<bool> setOtp(string otp,string userId)
    {
      //hear we set the otp with expiration time of 2 min
      await _redis.StringSetAsync($"otp:{userId}", otp, TimeSpan.FromSeconds(120));
      //this for the attempt the user has tried the otp login
      await _redis.StringSetAsync($"otp:attempts:{userId}", 0, TimeSpan.FromSeconds(120));
      return true;
    }
    //to get the otp
    public async Task<string> getOtp(string userId)
    {
      var value = await _redis.StringGetAsync($"otp:{userId}");
      return value.HasValue ? value.ToString() : null;
    }
    //to increase the cout of attempts
    public async Task<int> incrementOtpAttempts(string userId)
    {
      return (int)await _redis.StringIncrementAsync($"otp:attempts:{userId}");
    }
    public async Task<string> VerifyOtpAtomicAsync(string userId, string userOtp)
    {
      var script = @"
local otpKey = KEYS[1]   
local attemptsKey = KEYS[2]   
local userOtp = ARGV[1]
local maxAttempts = tonumber(ARGV[2])

local storedOtp = redis.call('GET', otpKey)
if not storedOtp then
  return 'EXPIRED'
end

local attempts = redis.call('INCR', attemptsKey)
if attempts > maxAttempts then
  redis.call('DEL', otpKey)
  redis.call('DEL', attemptsKey)
  return 'LOCKED'
end

if storedOtp ~= userOtp then
  return 'INVALID'
end

redis.call('DEL', otpKey)
redis.call('DEL', attemptsKey)
return 'SUCCESS'
";

      var result = await _redis.ScriptEvaluateAsync(
          script,
          //this are the key we send to redise to get the data by redies when script run
          new RedisKey[] {
            $"otp:{userId}",
            $"otp:attempts:{userId}"
          },
           // this are the value we send to redise to get the data by redies when script run
           new RedisValue[]{
            userOtp,
            3
          }
      );

      return result.ToString();//return the result of the script execution
    }
    public async Task<string> CreateSessionAsync(string userId)
    {
      var sessionId = Guid.NewGuid().ToString();
      await _redis.StringSetAsync($"session:{sessionId}", userId, TimeSpan.FromHours(1));
      return sessionId;
    }
    public async Task<string?> GetSessionUserAsync(string sessionId)
    {
      var value = await _redis.StringGetAsync($"session:{sessionId}");
      return value.HasValue ? value.ToString() : null;
    }
    public async Task<bool> IsRateLimitedAsync(
    string key,
    int limit,
    TimeSpan window)
    {
      var redisKey = $"rate:{key}";

      var count = await _redis.StringIncrementAsync(redisKey);

      if (count == 1)
      {
        await _redis.KeyExpireAsync(redisKey, window);
      }

      return count > limit;
    }
    public async Task PublishUserLoginAsync(string userId)
    {
      var subscriber = _redis.Multiplexer.GetSubscriber();
      await subscriber.PublishAsync("user-events", $"USER_LOGIN:{userId}");
    }


  }
}
