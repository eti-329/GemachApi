// ============================================================================
// הממשק שה-ItemsController מכיר. הוא לא יודע מי מממש אותו ואיך.
// בזכות זה אפשר להחליף מימוש (או לזייף אותו בבדיקה) בלי לגעת ב-Controller.
// ============================================================================
using GemachApi.Dtos;

namespace GemachApi.Services;

public interface IItemService
{
    List<ItemDto> GetAll();
    ItemDetailsDto? GetById(int id);
    ItemDetailsDto Update(int id, UpdateItemDto dto);
}
