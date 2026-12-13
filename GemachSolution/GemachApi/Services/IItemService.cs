using GemachApi.Dtos;

namespace GemachApi.Services;

public interface IItemService
{
    List<ItemDto> GetAll();
    ItemDetailsDto? GetById(int id);
    ItemDetailsDto Update(int id, UpdateItemDto dto);
}
