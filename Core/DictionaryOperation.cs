// Core/DictionaryOperation.cs
// Перечисление (enum) возможных операций, которые клиент может запросить у сервера

namespace Core;

/// <summary>
/// Перечисление типов операций с коллекцией книг
/// </summary>
public enum DictionaryOperation
{
    Create,   // 0 - Добавить новую книгу
    Read,     // 1 - Получить список всех книг
    Update,   // 2 - Обновить существующую книгу
    Delete    // 3 - Удалить книгу
}
