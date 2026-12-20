// ============================================================================
// Program.cs : נקודת הכניסה של האפליקציה. כאן "מחברים את החוטים" (DI).
//
// זרימה של בקשה אחת:
//     HTTP  ->  Controller  ->  Service  ->  GemachContext  ->  SQL Server
//
// כל שורת Add... למטה אומרת למי שמבקש משהו, איזה מופע לתת לו ולכמה זמן.
// ============================================================================
using GemachApi.Data;
using GemachApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// רישום ה-Context. מחרוזת החיבור נקראת מ-appsettings.json (ConnectionStrings:Gemach).
// AddDbContext רושם אותו כ-Scoped: מופע אחד לכל בקשת HTTP.
builder.Services.AddDbContext<GemachContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Gemach")));

// השירותים תלויים ב-Context, ולכן גם הם Scoped:
// באותה בקשה כולם חולקים את אותו Context (ואותו SaveChanges).
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<ILoanService, LoanService>();

// ---- לשאלה ב2: להחליף זמנית את השורה של LoanService בשורה הזו, להריץ ולראות את השגיאה ----
// builder.Services.AddSingleton<ILoanService, LoanService>();

// המחשבון קטן, בלי מצב ובלי מסד: Transient (מופע חדש בכל פעם).
builder.Services.AddTransient<IDepositCalculator, DepositCalculator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
