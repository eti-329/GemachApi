namespace GemachApi.Services;

// שורה לחישוב פיקדון: כמה יחידות, וכמה פיקדון ליחידה.
// המחשבון מקבל רק נתונים פשוטים, ולא ישויות מהמסד.
public record DepositLine(int Quantity, decimal DepositPerUnit);

public interface IDepositCalculator
{
    decimal Calculate(DateOnly joinedAt, IEnumerable<DepositLine> lines);
}
