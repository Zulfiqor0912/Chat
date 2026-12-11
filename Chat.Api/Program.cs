using System.Security.Claims;
using Chat.Api.Constants;
using Chat.Api.Context;
using Chat.Api.Entities;
using Chat.Api.Helpers;
using Chat.Api.Hubs;
using Chat.Api.Managers;
using Chat.Api.Repositories;
using Chat.Api.Repositories.Interfaces;
using Chat.Api.Utility.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorApp", policy =>
    {
        policy.WithOrigins(
                "https://localhost:7133"
                ) // Blazor manzili
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme()
    {
        Description = "JWT Bearer. : \"Authorization: Bearer { token } \"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });

    c.AddSecurityRequirement(document =>
    new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});


var jwtParam = builder.Configuration.GetSection("JwtParameters").Get<JwtParameters>();
var key = System.Text.Encoding.UTF32.GetBytes(jwtParam.Key);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters()
    {
        ValidIssuer = jwtParam.Issuer,
        ValidateIssuer = true,
        ValidAudience = jwtParam.Audience,
        ValidateAudience = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuerSigningKey = true,
        ValidateLifetime = false,
        RoleClaimType = ClaimTypes.Role
    };
});

builder.Services.AddMemoryCache();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IChatRepository, ChatRepository>();
builder.Services.AddScoped<IUserChatRepository, UserChatRepository>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();

builder.Services.AddScoped<UserManager>();
builder.Services.AddScoped<ChatManager>();
builder.Services.AddScoped<JwtManager>();
builder.Services.AddScoped<MessageManager>();
builder.Services.AddScoped<UserHelper>();
builder.Services.AddScoped<MemoryCacheManager>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();
builder.Services.AddDbContext<ChatDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
        )
    .UseSeeding((context, _) =>
    {
        var user = context.Set<User>().FirstOrDefault(u => u.Username == "admin-admin");
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                FirsName = "Admin",
                LastName = "Admin",
                Username = "admin",
                Role = UserConstants.Admin.ToLower(),
                Gender = UserConstants.Male
            };
            var passwordHash = new PasswordHasher<User>().HashPassword(user, "admin"); //login and password: admin
            user.PasswrodHash = passwordHash;

            context.Set<User>().Add(user);
            context.SaveChanges();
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
app.UseCors("AllowBlazorApp");

app.UseStaticFiles();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ChatHub>("/chat-hub");
app.MapControllers();

app.Run();
