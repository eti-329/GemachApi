// ============================================================================
// DepositCalculator : חישוב הפיקדון, ותו לא.
//
// הוא לא מקבל GemachContext ולא נוגע במסד בכלל - רק תאריך הצטרפות ורשימת
// שורות. בזכות זה אפשר לבדוק אותו בבדיקות יחידה בלי מסד ובלי Mock (שאלה ב4).
// ============================================================================
namespace GemachApi.Services;

public class DepositCalculator : IDepositCalculator
{
    private readonly decimal _veteranDiscountPercent;

    // IConfiguration מוזרק אוטומטית ב-ASP.NET Core.
    // קוראים את אחוז ההנחה מ-appsettings.json, מהמפתח Gemach:VeteranDiscountPercent.
    public DepositCalculator(IConfiguration config)
    {
        _veteranDiscountPercent = config.GetValue<decimal>("Gemach:VeteranDiscountPercent");
    }

    public decimal Calculate(DateOnly joinedAt, IEnumerable<DepositLine> lines)
    {
        // פיקדון = סכום של (כמות × פיקדון ליחידה) על כל השורות
        decimal total = lines.Sum(l => l.Quantity * l.DepositPerUnit);

        // חבר ותיק = הצטרף לפני יותר משנה.
        // אם שנה אחרי ההצטרפות עדיין לא עברה (למשל 364 ימים), אין הנחה.
        var today = DateOnly.FromDateTime(DateTime.Today);
        bool isVeteran = joinedAt.AddYears(1) < today;

        if (isVeteran)
            total -= total * _veteranDiscountPercent / 100;

        return Math.Round(total, 2);
    }
}
