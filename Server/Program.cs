// Server/Program.cs
// ТОЧКА ВХОДА - отсюда начинается работа серверного приложения

using System.Net;
using Server;

Console.WriteLine("=== TCP СЕРВЕР ===");
Console.WriteLine("Запуск сервера...");

var ipEndPoint = new IPEndPoint(IPAddress.Loopback, 8888);
var server = new TcpServer(ipEndPoint, 10);
await server.RunAsync();

Console.WriteLine("Сервер остановлен");