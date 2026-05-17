using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using MultiAgent.Agents;
using MultiAgent.Agents;
using MultiAgent.Memory;
using MultiAgent.Memory;
using MultiAgent.Plugins;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();



builder.Services.AddSingleton<Kernel>(serviceProvider =>
{
    IKernelBuilder kernelBuilder = Kernel.CreateBuilder();
    kernelBuilder.AddOpenAIChatCompletion(builder.Configuration["OpenAI:ModelId"], builder.Configuration["OpenAI:ApiKey"]);

    Kernel builtKernel = kernelBuilder.Build();

    builtKernel.Plugins.AddFromObject(new RepairSystemPlugin(builtKernel), "RepairSystemPlugin");

    return builtKernel;
});

builder.Services.AddSingleton<SessionStore>();
builder.Services.AddScoped<RepairOrchestratorService>();

WebApplication app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();