// Core/Book.cs
// Этот класс описывает КНИГУ — основной объект, который мы передаем между клиентом и сервером

using System;  // Базовые типы (int, string и т.д.)

namespace Core;  // Пространство имен — как "фамилия" для классов. 
                 // Все классы в Core будут в этом пространстве

/// <summary>
/// Класс Book представляет книгу с Id, названием, автором и описанием
/// </summary>
public class Book
{
    /// <summary>
    /// Уникальный идентификатор книги. Автоматически генерируется на сервере
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название книги. Обязательное поле (required значит, что без него объект нельзя создать)
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Автор книги. Обязательное поле
    /// </summary>
    public required string Author { get; set; }

    /// <summary>
    /// Описание книги. Обязательное поле
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Переопределяем метод ToString() для удобного вывода книги в консоль
    /// </summary>
    /// <returns>Строку вида "Id: 1, Name Война и мир, Author: Толстой, Description: Роман"</returns>
    public override string ToString()
    {
        return $"Id: {Id}, Name: {Name}, Author: {Author}, Description: {Description}";
    }
}
