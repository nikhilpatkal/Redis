using Microsoft.AspNetCore.Authentication;
using RediesImplementation.Service;
using StackExchange.Redis;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<Redies_Service>();

// Redis connection
var options = new ConfigurationOptions
{
  EndPoints = { "127.0.0.1:6379" }, // change port if needed
  AbortOnConnectFail = false,
  ConnectTimeout = 10000,
  SyncTimeout = 10000
};
builder.Services.AddSingleton<IConnectionMultiplexer>(
   ConnectionMultiplexer.Connect(options)
);

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

builder.Services
    .AddAuthentication("Session")
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
        "Session", options => { });
builder.Services.AddHostedService<UserEventSubscriber>();

builder.Services.AddAuthorization();
builder.Services.AddSwaggerGen(options =>
{
  options.AddSecurityDefinition("Session", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
  {
    Name = "Authorization",
    Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
    Scheme = "Session",
    In = Microsoft.OpenApi.Models.ParameterLocation.Header,
    Description = "Enter: Session {your-session-id}"
  });

  options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Session"
                }
            },
            new string[] {}
        }
    });
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
  app.UseSwagger();
  app.UseSwaggerUI();
}

//app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
