using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Manager_buget_personal.Models;

namespace Manager_buget_personal.Services
{
    public static class StocareInfo
    {
        private static readonly string CaleFisier = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ManagerBuget", "cheltuieli.json");

       public static void Salveaza(List<Cheltuiala> cheltuieli, double bugetMaxim, double venitTotal)
{
    Directory.CreateDirectory(Path.GetDirectoryName(CaleFisier)!);

    var date = new DateSalvate
    {
        Cheltuieli = cheltuieli,
        BugetMaxim = bugetMaxim,
        VenitTotal = venitTotal
    };

    File.WriteAllText(
        CaleFisier,
        JsonSerializer.Serialize(date, new JsonSerializerOptions { WriteIndented = true })
    );
}


        public static DateSalvate Incarca()
        {
            if (!File.Exists(CaleFisier)) return new DateSalvate();
            try
            {
                return JsonSerializer.Deserialize<DateSalvate>(File.ReadAllText(CaleFisier)) ?? new DateSalvate();
            }
            catch { return new DateSalvate(); }
        }
    }

    public class DateSalvate
{
    public List<Cheltuiala> Cheltuieli { get; set; } = new();
    public double BugetMaxim { get; set; } = 1000;
    public double VenitTotal { get; set; } = 0;
}

}