// ============================================================================
// ItemService : כל הלוגיקה והגישה למסד של הפריטים.
//
// הלב של הקובץ הוא Update, שמממש נעילה אופטימית (חלק ד): הוא מכריח את EF
// לשלוח UPDATE עם תנאי "ורק אם ה-RowVersion עדיין זה שהמנהל ראה".
// ============================================================================
using GemachApi.Data;
using GemachApi.Dtos;
using GemachApi.Entities;
using GemachApi.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Services;

public class ItemService : IItemService
{
    private readonly GemachContext _db;

    // ה-Context מוזרק ב-constructor (DI). השירות לא יוצר אותו בעצמו.
    public ItemService(GemachContext db)
    {
        _db = db;
    }

    public List<ItemDto> GetAll()
    {
        // קריאה בלבד, ולכן AsNoTracking: חוסך את המעקב של EF.
        // ToList קודם, ורק אז המרה ל-DTO, כדי להשתמש ב-IsOutOfStock מקובץ ה-partial
        // (EF לא מכיר אותו, כי הוא לא עמודה במסד).
        return _db.Items
            .AsNoTracking()
            .OrderBy(i => i.ItemId)
            .ToList()
            .Select(ToDto)
            .ToList();
    }

    public ItemDetailsDto? GetById(int id)
    {
        // AsNoTracking מבטיח שתמיד נקבל את הערכים העדכניים מהמסד
        // (חשוב כשמחזירים את הערכים העדכניים אחרי 409).
        var item = _db.Items.AsNoTracking().FirstOrDefault(i => i.ItemId == id);
        return item is null ? null : ToDetailsDto(item);
    }

    public ItemDetailsDto Update(int id, UpdateItemDto dto)
    {
        var item = _db.Items.Find(id)
            ?? throw new KeyNotFoundException($"פריט {id} לא נמצא");

        // Find טען את החותמת העדכנית מהמסד.
        // מחליפים את הערך ה"מקורי" בחותמת שהמנהל קיבל ב-GET.
        // כך EF ישלח: UPDATE ... WHERE ItemId = @id AND RowVersion = @החותמת_של_המנהל
        // אם מישהו שינה בינתיים, 0 שורות יתעדכנו ו-EF יזרוק DbUpdateConcurrencyException.
        _db.Entry(item).Property(i => i.RowVersion).OriginalValue = dto.RowVersion;

        // כמה יחידות מושאלות עכשיו
        int onLoan = item.TotalQuantity - item.AvailableQuantity;
        if (dto.TotalQuantity < onLoan)
            throw new BusinessRuleException(
                $"אי אפשר להוריד את הכמות הכוללת ל-{dto.TotalQuantity}: כרגע מושאלות {onLoan} יחידות");

        // הכמות הזמינה משתנה באותו הפרש כמו הכמות הכוללת
        int diff = dto.TotalQuantity - item.TotalQuantity;
        item.TotalQuantity = dto.TotalQuantity;
        item.AvailableQuantity += diff;
        item.Name = dto.Name;
        item.DepositPerUnit = dto.DepositPerUnit;

        _db.SaveChanges(); // עלול לזרוק DbUpdateConcurrencyException, וה-Controller יחזיר 409

        // אחרי השמירה EF מעדכן ב-item את החותמת החדשה שהמסד יצר
        return ToDetailsDto(item);
    }

    private static ItemDto ToDto(Item i) => new()
    {
        ItemId = i.ItemId,
        Name = i.Name,
        Category = i.Category,
        TotalQuantity = i.TotalQuantity,
        AvailableQuantity = i.AvailableQuantity,
        DepositPerUnit = i.DepositPerUnit,
        IsOutOfStock = i.IsOutOfStock   // מה-partial
    };

    private static ItemDetailsDto ToDetailsDto(Item i) => new()
    {
        ItemId = i.ItemId,
        Name = i.Name,
        Category = i.Category,
        TotalQuantity = i.TotalQuantity,
        AvailableQuantity = i.AvailableQuantity,
        DepositPerUnit = i.DepositPerUnit,
        IsOutOfStock = i.IsOutOfStock,
        RowVersion = i.RowVersion
    };
}
