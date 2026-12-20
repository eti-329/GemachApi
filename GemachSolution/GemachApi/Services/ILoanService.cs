// ============================================================================
// הממשק שה-LoansController מכיר. ראו הסבר ב-IItemService.
// ============================================================================
using GemachApi.Dtos;

namespace GemachApi.Services;

public interface ILoanService
{
    List<ActiveLoanDto> GetActive();
    int Create(CreateLoanDto dto);   // מחזיר את מספר ההשאלה החדשה
    void Return(int loanId);
}
