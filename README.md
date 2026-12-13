# GemachApi : מערכת גמ"ח להשאלת ציוד

Web API ב-.NET 10 עם EF Core בגישת Database First.

## הרצה
1. להריץ את `GemachDb.sql` על SQL Server.
2. לעדכן את מחרוזת החיבור `Gemach` ב-`GemachApi/appsettings.json`.
3. `cd GemachApi` ואז `dotnet run`.
4. בדיקות: `dotnet test` מתיקיית הפתרון.

## Endpoints
| פעולה | נתיב |
|---|---|
| רשימת פריטים | `GET /api/items` |
| פריט אחד עם rowVersion | `GET /api/items/{id}` |
| עריכת פריט | `PUT /api/items/{id}` |
| השאלות פעילות | `GET /api/loans/active` |
| יצירת השאלה | `POST /api/loans` |
| החזרת השאלה | `POST /api/loans/{id}/return` |

---

## חלק א: Scaffold ו-partial
**א1.** 

**א2.** 

**א3.** 

**א4.** 

**א5 (החלטה).** 

## חלק ב: שכבות ו-DI
**ב1 (החלטה).** 

**ב2.** 

**ב3.** 

**ב4 (החלטה).** 

## חלק ג: טרנזקציות
**ג1 (החלטה).** 

**ג2.** 

**ג3.** 

**ג4.** 

## חלק ד: Concurrency
**ד1.** 

**ד2.** 

**ד3 (החלטה).** 

**ד4.** 

### הדמיית המיחם האחרון: מה קרה
