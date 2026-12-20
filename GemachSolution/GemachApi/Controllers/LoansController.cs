// ============================================================================
// LoansController : שכבת ה-HTTP של ההשאלות.
//
// כמו ItemsController - רק תרגום בין HTTP לשירות, בלי לוגיקה.
// שימי לב לשלושת ה-catch בכל פעולה, כי הם מגדירים את חוזה ה-API:
//     BusinessRuleException        -> 400  (כלל של הגמ"ח נכשל)
//     KeyNotFoundException         -> 404  (לא נמצא)
//     DbUpdateConcurrencyException -> 409  (מישהו הקדים אותנו)
// ============================================================================
using GemachApi.Dtos;
using GemachApi.Exceptions;
using GemachApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Controllers;

[ApiController]
[Route("api/loans")]
public class LoansController : ControllerBase
{
    private readonly ILoanService _service;

    public LoansController(ILoanService service)
    {
        _service = service;
    }

    // GET /api/loans/active : השאלות פעילות, כולל IsLate
    [HttpGet("active")]
    public ActionResult<List<ActiveLoanDto>> GetActive()
    {
        return Ok(_service.GetActive());
    }

    // POST /api/loans : יצירת השאלה
    [HttpPost]
    public IActionResult Create(CreateLoanDto dto)
    {
        try
        {
            int loanId = _service.Create(dto);
            return Ok(new { loanId, message = "ההשאלה נוצרה בהצלחה" });
        }
        catch (BusinessRuleException ex)
        {
            // כלל כלשהו נכשל: שום דבר לא נשמר
            return BadRequest(new { error = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            // "המיחם האחרון": מתנדב אחר השאיל את אותו ציוד בין הקריאה לשמירה
            return Conflict(new { error = "הציוד נתפס בינתיים על ידי השאלה אחרת. נסו שוב." });
        }
    }

    // POST /api/loans/{id}/return : החזרת השאלה
    [HttpPost("{id}/return")]
    public IActionResult Return(int id)
    {
        try
        {
            _service.Return(id);
            return Ok(new { message = $"השאלה {id} הוחזרה" });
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
            // שני מתנדבים לחצו "החזרה" על אותה השאלה: רק אחד מצליח
            return Conflict(new { error = "ההשאלה עודכנה בינתיים על ידי מתנדב אחר" });
        }
    }
}
