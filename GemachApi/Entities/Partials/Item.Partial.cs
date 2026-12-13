// הקובץ הזה שלנו, לא של ה-Scaffold.
// הוא נמצא בתיקייה אחרת (Partials), ולכן Scaffold עם --force לא דורס אותו.
// כדי שזו תהיה אותה מחלקה כמו Item שנוצר: אותו namespace, אותו שם מחלקה, ושניהם partial.
namespace GemachApi.Entities;

public partial class Item
{
    // מאפיין לקריאה בלבד (יש רק get, אין set).
    // EF ממפה לעמודות רק מאפיינים עם get וגם set, ולכן הוא לא מנסה לחפש עמודה כזו במסד.
    public bool IsOutOfStock => AvailableQuantity == 0;
}
