// ============================================================================
// ItemsController : שכבת ה-HTTP של הפריטים.
//
// תפקידו היחיד: לקבל בקשה, לקרוא לשירות, ולתרגם את התוצאה לקוד סטטוס.
// אין כאן שום לוגיקה עסקית ואין שום היכרות עם GemachContext - זו הדרישה
// המרכזית של חלק ב. כל חריגה מתורגמת כאן לקוד המתאים: 404 / 400 / 409.
// ============================================================================
using GemachApi.Dtos;
using GemachApi.Exceptions;
using GemachApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Controllers;

[ApiController]
[Route("api/items")]
public class ItemsController : ControllerBase
{
    // ה-Controller מכיר רק את הממשק, לא את GemachContext
    private readonly IItemService _service;

    public ItemsController(IItemService service)
    {
        _service = service;
    }

    // GET /api/items : רשימת פריטים, כולל IsOutOfStock
    [HttpGet]
    public ActionResult<List<ItemDto>> GetAll()
    {
        return Ok(_service.GetAll());
    }

    // GET /api/items/{id} : פריט אחד, כולל rowVersion (מחרוזת Base64)
    [HttpGet("{id}")]
    public ActionResult<ItemDetailsDto> GetById(int id)
    {
        var item = _service.GetById(id);
        if (item is null)
            return NotFound(new { error = $"פריט {id} לא נמצא" });
        return Ok(item);
    }

    // PUT /api/items/{id} : עריכת שם, כמות כוללת ופיקדון ליחידה
    [HttpPut("{id}")]
    public ActionResult<ItemDetailsDto> Update(int id, UpdateItemDto dto)
    {
        try
        {
            return Ok(_service.Update(id, dto));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (BusinessRuleException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            // מישהו שינה את הפריט בינתיים: 409, ובגוף התשובה הערכים העדכניים מהמסד
            // (כולל החותמת החדשה, כדי שהמנהל יוכל לנסות שוב)
            return Conflict(new
            {
                error = "הפריט שונה על ידי מישהו אחר בינתיים. אלה הערכים העדכניים.",
                current = _service.GetById(id)
            });
        }
    }
}
