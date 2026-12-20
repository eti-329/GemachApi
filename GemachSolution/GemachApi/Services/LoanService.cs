// ============================================================================
// LoanService : הלב של המערכת. שלוש פעולות, וכל אחת מדגימה רעיון אחר:
//
//   GetActive - קריאה בלבד. Include כדי להימנע מבעיית N+1.
//   Create    - SaveChanges אחד בלבד, ולכן EF עוטף אותו בטרנזקציה לבד (חלק ג).
//               ה-RowVersion של Items הוא זה שמגן על "המיחם האחרון" (חלק ד).
//   Return    - כאן טרנזקציה מפורשת היא חובה, כי ExecuteUpdate נשלח למסד
//               בנפרד מ-SaveChanges (חלק ג).
// ============================================================================
using GemachApi.Data;
using GemachApi.Dtos;
using GemachApi.Entities;
using GemachApi.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Services;

public class LoanService : ILoanService
{
    private readonly GemachContext _db;
    private readonly IDepositCalculator _calculator;

    public LoanService(GemachContext db, IDepositCalculator calculator)
    {
        _db = db;
        _calculator = calculator;
    }

    // ===================== השאלות פעילות =====================
    public List<ActiveLoanDto> GetActive()
    {
        // Include טוען את החבר ואת הפריטים בשאילתה אחת (בלי בעיית N+1)
        var loans = _db.Loans
            .AsNoTracking()
            .Include(l => l.Member)
            .Include(l => l.LoanItems).ThenInclude(li => li.Item)
            .Where(l => l.Status == "Active")
            .OrderBy(l => l.DueDate)
            .ToList();

        // המרה ל-DTO בזיכרון, כדי להשתמש ב-IsLate מה-partial
        return loans.Select(l => new ActiveLoanDto
        {
            LoanId = l.LoanId,
            MemberId = l.MemberId,
            MemberName = l.Member.FullName,
            LoanDate = l.LoanDate,
            DueDate = l.DueDate,
            DepositPaid = l.DepositPaid,
            IsLate = l.IsLate,
            Items = l.LoanItems.Select(li => new ActiveLoanItemDto
            {
                ItemId = li.ItemId,
                Name = li.Item.Name,
                Quantity = li.Quantity
            }).ToList()
        }).ToList();
    }

    // ===================== יצירת השאלה =====================
    // יש כאן SaveChanges אחד בלבד, והוא כבר טרנזקציה בפני עצמו:
    // או שהכול נשמר (Loan, LoanItems, ActivityLog והורדת המלאי), או ששום דבר לא נשמר.
    // לכן אין צורך בטרנזקציה מפורשת.
    public int Create(CreateLoanDto dto)
    {
        // --- בדיקות בסיסיות על הבקשה ---
        if (dto.Items == null || dto.Items.Count == 0)
            throw new BusinessRuleException("ההשאלה חייבת לכלול לפחות פריט אחד");
        if (dto.Items.Any(l => l.Quantity <= 0))
            throw new BusinessRuleException("הכמות של כל פריט חייבת להיות גדולה מ-0");
        if (dto.Items.Select(l => l.ItemId).Distinct().Count() != dto.Items.Count)
            throw new BusinessRuleException("אותו פריט מופיע פעמיים בבקשה. יש לאחד לשורה אחת");

        // --- כלל 1: החבר קיים ולא חסום ---
        var member = _db.Members.Find(dto.MemberId)
            ?? throw new BusinessRuleException($"חבר {dto.MemberId} לא קיים");
        if (member.IsBlocked)
            throw new BusinessRuleException($"החבר {member.FullName} חסום ולא יכול לשאול ציוד");

        // --- כלל 2: תאריך ההחזרה בין מחר לבין 14 ימים מהיום ---
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (dto.DueDate < today.AddDays(1) || dto.DueDate > today.AddDays(14))
            throw new BusinessRuleException(
                $"תאריך ההחזרה חייב להיות בין {today.AddDays(1):dd/MM/yyyy} ל-{today.AddDays(14):dd/MM/yyyy}");

        // --- כלל 3: יש מספיק יחידות, והכמות הזמינה יורדת ---
        // טוענים את הפריטים עם מעקב (בלי AsNoTracking), כי אנחנו משנים אותם.
        var ids = dto.Items.Select(l => l.ItemId).ToList();
        var items = _db.Items.Where(i => ids.Contains(i.ItemId)).ToList();

        // (נקודה טובה ל-Breakpoint בהדמיית "המיחם האחרון": אחרי קריאת הפריטים ולפני SaveChanges)

        var depositLines = new List<DepositLine>();
        foreach (var line in dto.Items)
        {
            var item = items.FirstOrDefault(i => i.ItemId == line.ItemId)
                ?? throw new BusinessRuleException($"פריט {line.ItemId} לא קיים");

            if (item.AvailableQuantity < line.Quantity)
                throw new BusinessRuleException(
                    $"אין מספיק '{item.Name}': ביקשת {line.Quantity}, זמינות {item.AvailableQuantity}");

            // משנים בזיכרון בלבד. זה יישלח למסד רק ב-SaveChanges.
            // אם כלל אחר ייכשל אחר כך, לא נקרא ל-SaveChanges, ושום שינוי לא יישמר.
            item.AvailableQuantity -= line.Quantity;

            depositLines.Add(new DepositLine(line.Quantity, item.DepositPerUnit));
        }

        // --- כלל 4: הפיקדון מחושב על ידי המחשבון ---
        decimal deposit = _calculator.Calculate(member.JoinedAt, depositLines);

        // --- כלל 5: יוצרים Loan, שורות LoanItems ושורת ActivityLog ---
        var loan = new Loan
        {
            MemberId = member.MemberId,
            LoanDate = DateTime.Now,
            DueDate = dto.DueDate,
            DepositPaid = deposit,
            Status = "Active"
        };

        foreach (var line in dto.Items)
            loan.LoanItems.Add(new LoanItem { ItemId = line.ItemId, Quantity = line.Quantity });

        _db.Loans.Add(loan);

        // ה-LoanId עוד לא קיים (המסד יוצר אותו רק ב-INSERT).
        // לכן מקשרים את היומן דרך ה-navigation: Loan = loan.
        // EF מכניס קודם את ה-Loan, מקבל את ה-Id החדש, וממלא אותו ב-LoanId של היומן.
        // כך אין צורך ב-SaveChanges נוסף.
        _db.ActivityLogs.Add(new ActivityLog
        {
            Loan = loan,
            EventType = "LoanCreated",
            Details = string.Join(", ", dto.Items.Select(l =>
                $"{l.Quantity} × {items.First(i => i.ItemId == l.ItemId).Name}")),
            CreatedAt = DateTime.Now
        });

        // שמירה אחת. ל-Items יש RowVersion, ולכן EF מוסיף לכל UPDATE של פריט תנאי
        // "AND RowVersion = החותמת שקראנו". אם מתנדב אחר השאיל את הפריט בינתיים,
        // נזרקת DbUpdateConcurrencyException, שום דבר לא נשמר, וה-Controller מחזיר 409.
        _db.SaveChanges();

        return loan.LoanId;
    }

    // ===================== החזרת השאלה =====================
    // כאן טרנזקציה מפורשת היא חובה:
    // ExecuteUpdate נשלח למסד מיד ובנפרד, לא דרך SaveChanges.
    // בלי טרנזקציה, אם משהו נכשל אחרי ה-ExecuteUpdate, המלאי כבר עלה וההשאלה נשארת Active.
    public void Return(int loanId)
    {
        // ---- לניסוי "בלי טרנזקציה": להפוך את השורה הבאה להערה, ואת tx.Commit() למטה ----
        using var tx = _db.Database.BeginTransaction();

        var loan = _db.Loans
            .Include(l => l.LoanItems)
            .FirstOrDefault(l => l.LoanId == loanId)
            ?? throw new KeyNotFoundException($"השאלה {loanId} לא נמצאה");

        // כלל 1: רק השאלה פעילה אפשר להחזיר
        if (loan.Status != "Active")
            throw new BusinessRuleException($"השאלה {loanId} כבר הוחזרה");

        // כלל 3: מחזירים את הכמויות למלאי, עם חישוב בתוך המסד:
        // UPDATE Items SET AvailableQuantity = AvailableQuantity + @qty WHERE ItemId = @id
        // המסד מחשב על הערך העדכני ביותר, ולכן לא נדרס שינוי של מתנדב אחר.
        foreach (var li in loan.LoanItems)
        {
            int qty = li.Quantity;
            _db.Items
                .Where(i => i.ItemId == li.ItemId)
                .ExecuteUpdate(s => s.SetProperty(
                    i => i.AvailableQuantity,
                    i => i.AvailableQuantity + qty));
        }

        // ---- לניסוי: להוריד את ההערה מהשורה הבאה, להריץ, ולבדוק את Items ואת Loans במסד ----
        // throw new Exception("ניסוי: כשל אחרי ExecuteUpdate ולפני SaveChanges");

        // כלל 2: הסטטוס משתנה ל-Returned ונרשם ReturnedAt
        loan.Status = "Returned";
        loan.ReturnedAt = DateTime.Now;

        // כלל 4: שורה ביומן
        _db.ActivityLogs.Add(new ActivityLog
        {
            LoanId = loan.LoanId,
            EventType = "LoanReturned",
            CreatedAt = DateTime.Now
        });

        // ל-Loans יש RowVersion: אם מתנדב אחר החזיר את אותה השאלה בדיוק עכשיו,
        // כאן תיזרק DbUpdateConcurrencyException, הטרנזקציה לא תאושר,
        // וגם ה-ExecuteUpdate של המלאי יבוטל (Rollback).
        _db.SaveChanges();

        // אישור הטרנזקציה. בלי Commit, ביציאה מהמתודה (Dispose) הכול מתבטל.
        tx.Commit();
    }
}
