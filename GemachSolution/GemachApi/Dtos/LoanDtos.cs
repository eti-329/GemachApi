// ============================================================================
// ה-DTOs של ההשאלות. ראו הסבר כללי על DTO בקובץ ItemDtos.cs.
// ============================================================================
using System.ComponentModel.DataAnnotations;

namespace GemachApi.Dtos;

// בקשה ליצירת השאלה: POST /api/loans
public class CreateLoanDto
{
    public int MemberId { get; set; }

    // ב-JSON שולחים בפורמט "2026-12-20"
    public DateOnly DueDate { get; set; }

    [Required]
    public List<LoanLineDto> Items { get; set; } = [];
}

// שורה אחת בבקשה: איזה פריט וכמה יחידות
public class LoanLineDto
{
    public int ItemId { get; set; }
    public int Quantity { get; set; }
}

// השאלה פעילה: GET /api/loans/active
public class ActiveLoanDto
{
    public int LoanId { get; set; }
    public int MemberId { get; set; }
    public string MemberName { get; set; } = "";
    public DateTime LoanDate { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal DepositPaid { get; set; }
    public bool IsLate { get; set; }
    public List<ActiveLoanItemDto> Items { get; set; } = [];
}

public class ActiveLoanItemDto
{
    public int ItemId { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
}
