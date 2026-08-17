using ContractCompanionFileApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Contract Companion File API", Version = "v1" });
});

// Register custom services (order matters due to dependencies)
// ContractService has no dependencies
builder.Services.AddSingleton<IContractService, ContractService>();
// AgreementService has no dependencies
builder.Services.AddSingleton<IAgreementService, AgreementService>();
// CompanyService depends on IContractService
builder.Services.AddSingleton<ICompanyService, CompanyService>();
// FileStorageService depends on IContractService
builder.Services.AddSingleton<IFileStorageService, FileStorageService>();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();
