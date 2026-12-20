// ============================================================================
// DTO = Data Transfer Object: המחלקות שנכנסות ויוצאות ב-JSON.
//
// למה לא להחזיר ישר את Item מהמסד? כדי לשלוט בדיוק במה שנחשף החוצה,
// לא לגרור איתו קשרים ו-navigation properties, ולהוסיף שדות משלנו
// כמו IsOutOfStock. ה-DTO הוא החוזה עם הלקוח, והישות היא ענין פנימי.
// ============================================================================
using System.ComponentModel.DataAnnotations;

namespace GemachApi.Dtos;

// פריט ברשימה: GET /api/items
public class ItemDto
{
    public int ItemId { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public decimal DepositPerUnit { get; set; }
    public bool IsOutOfStock { get; set; }
}

// פריט אחד לעריכה: GET /api/items/{id}
// כולל את החותמת. ב-JSON מערך byte[] הופך אוטומטית למחרוזת Base64.
public class ItemDetailsDto : ItemDto
{
    public byte[] RowVersion { get; set; } = [];
}

// מה שהמנהל שולח בעריכה: PUT /api/items/{id}
public class UpdateItemDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Range(0, int.MaxValue)]
    public int TotalQuantity { get; set; }

    [Range(0, double.MaxValue)]
    public decimal DepositPerUnit { get; set; }

    // החותמת שהמנהל קיבל ב-GET. בלעדיה אי אפשר לדעת אם מישהו שינה בינתיים.
    [Required]
    public byte[] RowVersion { get; set; } = [];
}
