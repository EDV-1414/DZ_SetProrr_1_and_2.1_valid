// Core/ResponseDto.cs
// Data Transfer Object (DTO) для ОТВЕТА от сервера к клиенту

using System.Text.Json;  // Для JsonSerializer, на случай если понадобится (пока не используем)

namespace Core;

/// <summary>
/// Конверт для ответа от сервера клиенту
/// </summary>
public class ResponseDto
{
    /// <summary>
    /// Статус выполнения операции (OK, BadRequest, NotFoundResource)
    /// </summary>
    public required DictionaryResponce Responce { get; set; }

    /// <summary>
    /// Текстовое сообщение для пользователя (успех или описание ошибки)
    /// </summary>
    public required string Message { get; set; }

    /// <summary>
    /// Тело ответа. Содержит JSON строку с данными.
    /// - Для Create/Update/Delete: может быть пустым или содержать подтверждение
    /// - Для Read: содержит JSON список всех книг
    /// 
    /// string? означает, что свойство может быть null (если данные не нужны)
    /// </summary>
    public string? Body { get; set; }
}