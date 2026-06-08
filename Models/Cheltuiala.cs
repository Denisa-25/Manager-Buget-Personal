using System;

namespace Manager_buget_personal.Models
{
    public class Cheltuiala
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Descriere { get; set; } = string.Empty;
        public double Suma { get; set; }
        public string Categorie { get; set; } = "Generale";
        public DateTime Data { get; set; } = DateTime.Now;
    }
}