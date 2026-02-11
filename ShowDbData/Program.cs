using System;
using System.IO;
using Microsoft.Data.Sqlite;

// erp.db proje köküne göre: ERPServer\ERPServer.WebAPI\erp.db
var baseDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
var dbPath = Path.Combine(baseDir, "ERPServer.WebAPI", "erp.db");

if (!File.Exists(dbPath))
{
    Console.WriteLine("erp.db bulunamadı: " + dbPath);
    return 1;
}

var cs = "Data Source=" + dbPath;
using var conn = new SqliteConnection(cs);
conn.Open();

Console.WriteLine("=== erp.db - Customers tablosu ===\n");

using (var cmd = new SqliteCommand("SELECT Id, Name, TaxDepartment, TaxNumber, City, Town, FullAddress FROM Customers", conn))
using (var r = cmd.ExecuteReader())
{
    var headers = new[] { "Id", "Name", "TaxDepartment", "TaxNumber", "City", "Town", "FullAddress" };
    Console.WriteLine(string.Join(" | ", headers));
    Console.WriteLine(new string('-', 100));

    while (r.Read())
    {
        var id = r.GetString(0);
        var name = r.GetString(1);
        var taxDep = r.GetString(2);
        var taxNo = r.GetString(3);
        var city = r.GetString(4);
        var town = r.GetString(5);
        var addr = r.GetString(6);
        Console.WriteLine($"{id} | {name} | {taxDep} | {taxNo} | {city} | {town} | {addr}");
    }
}

Console.WriteLine("\n=== Bitti ===");
return 0;
