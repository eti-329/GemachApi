using GemachApi.Services;
using Microsoft.Extensions.Configuration;

namespace GemachApi.Tests;

// בדיקות יחידה למחשבון הפיקדון: בלי מסד ובלי ספריית Mock.
public class DepositCalculatorTests
{
    // בונים IConfiguration "אמיתי" בזיכרון, עם אחוז הנחה של 10
    private static DepositCalculator CreateCalculator()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemach:VeteranDiscountPercent"] = "10"
            })
            .Build();

        return new DepositCalculator(config);
    }

    // 30 כיסאות × 5 + 5 שולחנות × 40 = 350
    private static readonly List<DepositLine> Lines =
    [
        new DepositLine(30, 5.00m),
        new DepositLine(5, 40.00m)
    ];

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public void NewMember_PaysFullDeposit()
    {
        var calc = CreateCalculator();

        // חבר שהצטרף לפני חודש
        decimal deposit = calc.Calculate(Today.AddMonths(-1), Lines);

        Assert.Equal(350.00m, deposit);
    }

    [Fact]
    public void VeteranMember_GetsDiscount()
    {
        var calc = CreateCalculator();

        // חבר שהצטרף לפני 3 שנים: 350 פחות 10% = 315
        decimal deposit = calc.Calculate(Today.AddYears(-3), Lines);

        Assert.Equal(315.00m, deposit);
    }

    [Fact]
    public void MemberJoined364DaysAgo_IsNotVeteranYet()
    {
        var calc = CreateCalculator();

        // עוד לא עברה שנה שלמה, ולכן אין הנחה
        decimal deposit = calc.Calculate(Today.AddDays(-364), Lines);

        Assert.Equal(350.00m, deposit);
    }
}
