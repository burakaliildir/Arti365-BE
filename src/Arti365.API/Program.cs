using Arti365.API.Application.Behaviors;
using Arti365.API.Application.Common.Interfaces.Messaging;
using Arti365.API.Application.Common.Interfaces.Notifications;
using Arti365.API.Consts;
using Arti365.API.Domain.Repositories;
using Arti365.API.Infrastructure.Auth;
using Arti365.API.Infrastructure.Messaging;
using Arti365.API.Infrastructure.Realtime;
using Arti365.API.Infrastructure.Repositories;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();
builder.Services.AddAuthentication();


# region CORS 

const string FrontendCorsPolicy = "FrontendCorsPolicy";

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:5173", "https://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

# endregion


builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", limiterOptions =>
    {
        limiterOptions.Window = TimeSpan.FromSeconds(1);
        limiterOptions.PermitLimit = 10;
        limiterOptions.QueueLimit = 5;
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

// In-Memory Repositories
builder.Services.AddSingleton<IJobRepository, InMemoryJobRepository>();


# region Queue and Notifications

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IJobQueuePublisher, RabbitMqJobQueuePublisher>();
builder.Services.AddSingleton<IJobStatusNotifier, JobStatusNotifier>();
builder.Services.AddHostedService<JobQueueBackgroundService>();

# endregion


# region Authorization

builder.Services.AddSingleton<IAuthorizationHandler, ApiKeyAuthorizationHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicyNames.ApiKey, policy =>
    {
        policy.Requirements.Add(new ApiKeyRequirement());
    });
});

# endregion


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors(FrontendCorsPolicy);
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHub<JobsHub>("/hubs/jobs").RequireAuthorization(AuthorizationPolicyNames.ApiKey);

app.Run();
