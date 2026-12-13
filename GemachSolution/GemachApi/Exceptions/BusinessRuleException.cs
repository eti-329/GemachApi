namespace GemachApi.Exceptions;

// חריגה עסקית: כלל של הגמ"ח נכשל (חבר חסום, אין מספיק מלאי וכו').
// ה-Controller תופס אותה ומחזיר 400 עם ההודעה.
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
