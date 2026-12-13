// קובץ partial ל-Loan: אותו namespace ואותו שם מחלקה כמו הקובץ שה-Scaffold יצר.
namespace GemachApi.Entities;

public partial class Loan
{
    // השאלה באיחור = היא עדיין פעילה, ותאריך ההחזרה כבר עבר.
    // DueDate הוא DateOnly (כי בעמודה ב-SQL יש רק תאריך, בלי שעה), ולכן משווים להיום כ-DateOnly.
    public bool IsLate =>
        Status == "Active" && DueDate < DateOnly.FromDateTime(DateTime.Today);
}
