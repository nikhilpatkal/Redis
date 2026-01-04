using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RediesImplementation.Service;
using System.Security.Claims;
namespace RediesImplementation.Controllers
{
  [ApiController]
  [Route("api/auth")]
  public class AuthController : ControllerBase
  {

    private readonly Redies_Service redies_Service;
    public AuthController(Redies_Service redis) {
      redies_Service = redis;
    }
    [HttpPost("set-otp")]
    public async Task<IActionResult> SetOtp([FromBody] string userId)
    {
      var isLimited = await redies_Service.IsRateLimitedAsync(
       $"otp:send:{userId}",
       limit: 3,
       window: TimeSpan.FromMinutes(1)
   );
      if (isLimited)
        return BadRequest("Too many OTP requests. Try later.");
      //generate a random otp
      var otp = new Random().Next(100000, 999999).ToString();
      await redies_Service.setOtp(otp, userId);//calling service to set otp
      return Ok(new { otp });
    }
    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest data)
    {
      string userId = data.UserId;
      string otp = data.Otp;
      var storedOtp = await redies_Service.getOtp(userId);//geting seted otp from redis
      if (storedOtp == null)
      {
        return BadRequest("OTP expired or not found.");
      }
      if (storedOtp != otp)
      {
        //if otp is wrong increment the attempt count
        var attempts = await redies_Service.incrementOtpAttempts(userId);
        if (attempts >= 3)
        {
          return BadRequest("Maximum OTP attempts exceeded.");//limiting excide to 3 attempts
        }
        return BadRequest("Invalid OTP.");
      }
      var sessionId = await redies_Service.CreateSessionAsync(userId);
      await redies_Service.PublishUserLoginAsync(userId);

      return Ok(new
      {
        message = "Login successful",
        sessionId = sessionId
      });
      //return Ok("OTP verified successfully.");
    }
    //hear we use atomic verification method by the lua script in redies
    [HttpPost("verify-otp-atomic")]
    public async Task<IActionResult> VerifyOtpAtomic([FromBody] VerifyOtpRequest data)
    {
      string userId = data.UserId;
      string otp = data.Otp;
      var result = await redies_Service.VerifyOtpAtomicAsync(userId, otp);//calling atomic verification method
      switch (result)
      {
        case "SUCCESS":
          var sessionId = await redies_Service.CreateSessionAsync(userId);
          await redies_Service.PublishUserLoginAsync(userId);

          return Ok(new
          {
            message = "Login successful",
            sessionId = sessionId
          });

          //return Ok("OTP verified successfully.");
        case "EXPIRED":
          return BadRequest("OTP expired or not found.");
        case "LOCKED":
          return BadRequest("Maximum OTP attempts exceeded.");
        case "INVALID":
          return BadRequest("Invalid OTP.");
        default:
          return StatusCode(500, "An unexpected error occurred.");
      }
    }
    [Authorize]
    [HttpGet("profile")]
    public IActionResult GetProfile()
    {
      var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

      return Ok(new
      {
        userId,
        message = "You are authenticated"
      });
    }

  }

}

public class VerifyOtpRequest
{
  public string UserId { get; set; }
  public string Otp { get; set; }
}
