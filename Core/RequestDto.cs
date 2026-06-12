// Core/RequestDto.cs
// Data Transfer Object (DTO) для ЗАПРОСА от клиента к серверу
// DTO - простой контейнер для данных, не содержащий логики

namespace Core;

/// <summary>
/// Конверт для запроса от клиента к серверу
/// </summary>
public class RequestDto
{
    /// <summary>
    /// Что нужно сделать? (Create, Read, Update, Delete)
    /// required - это поле обязательно должно быть заполнено при создании
    /// init - свойство можно установить только при создании, потом изменить нельзя
    /// </summary>
    public required DictionaryOperation Operation { get; init; }

    /// <summary>
    /// Тело запроса. Содержит JSON строку с данными.
    /// - Для Create: JSON книги
    /// - Для Read: пустая строка (не используется)
    /// - Для Update: JSON книги с новыми данными
    /// - Для Delete: JSON с Id книги ("123")
    /// </summary>
    public required string Body { get; init; }
}