using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Manager_buget_personal.Models;
using Manager_buget_personal.Services;
using SkiaSharp;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace Manager_buget_personal.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        // -------------------------
        // PROPRIETĂȚI
        // -------------------------

        [ObservableProperty] private string _descriere = string.Empty;
        [ObservableProperty] private double _suma = 0;
        [ObservableProperty] private double _bugetMaxim = 1000;
        [ObservableProperty] private double _venitTotal = 0;

        [ObservableProperty] private string _alertaMesaj = string.Empty;
        [ObservableProperty] private bool _alertaVizibila = false;
        [ObservableProperty] private string _alertaFundal = "#7F1D1D";

        [ObservableProperty] private string _categorieSelectata = "Generale";
        [ObservableProperty] private string _categorieFiltru = "Toate";

        // -------------------------
        // LISTE
        // -------------------------

        public ObservableCollection<Cheltuiala> ToateCheltuielile { get; } = new();
        public ObservableCollection<Cheltuiala> CheltuieliAfisate { get; } = new();
        public ObservableCollection<ISeries> SeriiGrafic { get; } = new();

        public List<string> Categorii { get; } = new()
        {
            "Generale", "Mâncare", "Facturi", "Transport",
            "Casă", "Divertisment", "Sănătate", "Îmbrăcăminte", "Altele"
        };

        public List<string> CategoriiFiltru { get; } = new()
        {
            "Toate", "Generale", "Mâncare", "Facturi", "Transport",
            "Casă", "Divertisment", "Sănătate", "Îmbrăcăminte", "Altele"
        };

        // -------------------------
        // PROPRIETĂȚI CALCULATE
        // -------------------------

        public double TotalCheltuit => ToateCheltuielile.Sum(c => c.Suma);
        public double Sold => VenitTotal - TotalCheltuit;

        public string StatusBugetMesaj
        {
            get
            {
                if (Sold < 0)
                    return $"🚨 Depășit cu {-Sold:F0} RON!";

                if (Sold < VenitTotal * 0.1)
                    return $"⚠ Aproape de limită – sold rămas {Sold:F0} RON";

                return "✅ Buget OK";
            }
        }

        public string StatusBugetCuloare
        {
            get
            {
                if (Sold < 0)
                    return "#EF4444";
                if (Sold < VenitTotal * 0.1)
                    return "#F59E0B";
                return "#22C55E";
            }
        }

        // -------------------------
        // CONSTRUCTOR
        // -------------------------

        public MainWindowViewModel()
        {
            var date = StocareInfo.Incarca();

            BugetMaxim = date.BugetMaxim;
            VenitTotal = date.VenitTotal;

            foreach (var c in date.Cheltuieli)
                ToateCheltuielile.Add(c);

            ActualizeazaTot();
        }

        // -------------------------
        // COMENZI
        // -------------------------

        [RelayCommand]
        private void Adauga()
        {
            if (string.IsNullOrWhiteSpace(Descriere)) return;
            if (Suma <= 0) return;

            ToateCheltuielile.Add(new Cheltuiala
            {
                Descriere = Descriere,
                Suma = Suma,
                Categorie = CategorieSelectata,
                Data = DateTime.Now
            });

            Descriere = string.Empty;
            Suma = 0;

            ActualizeazaTot();
            Salveaza();
        }

        [RelayCommand]
        private void Sterge(Cheltuiala? cheltuiala)
        {
            if (cheltuiala == null) return;

            ToateCheltuielile.Remove(cheltuiala);

            ActualizeazaTot();
            Salveaza();
        }

        [RelayCommand]
        private async Task ExportCsv()
        {
            var lifetime = Application.Current.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
            var window = lifetime?.MainWindow;
            if (window is null)
                return;

            var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Salvează ca CSV",
                SuggestedFileName = "cheltuieli.csv",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("CSV File")
                    {
                        Patterns = new[] { "*.csv" }
                    }
                }
            });

            if (file == null)
                return;

            var linii = new List<string>
            {
                "Descriere,Suma,Categorie,Data"
            };

            foreach (var c in ToateCheltuielile)
            {
                linii.Add($"{c.Descriere},{c.Suma},{c.Categorie},{c.Data:yyyy-MM-dd HH:mm}");
            }

            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream);

            foreach (var linie in linii)
                await writer.WriteLineAsync(linie);
        }

        // -------------------------
        // ALERTĂ
        // -------------------------

        private void VerificaAlerta()
        {
            if (Sold < 0)
            {
                AlertaMesaj = $"🔴 Ai depășit venitul cu {-Sold:F0} RON!";
                AlertaFundal = "#7F1D1D";
                AlertaVizibila = true;
            }
            else if (Sold < VenitTotal * 0.1)
            {
                AlertaMesaj = $"🟠 Atenție! Îți mai rămân doar {Sold:F0} RON din venit.";
                AlertaFundal = "#78350F";
                AlertaVizibila = true;
            }
            else
            {
                AlertaMesaj = $"🟢 Totul este în regulă. Ai {Sold:F0} RON disponibili.";
                AlertaFundal = "#14532D";
                AlertaVizibila = true;
            }
        }

        // -------------------------
        // GRAFIC
        // -------------------------

        private void ActualizeazaGrafic()
        {
            SeriiGrafic.Clear();
            if (!CheltuieliAfisate.Any()) return;

            var culori = new[]
            {
                SKColor.Parse("#3B82F6"), SKColor.Parse("#EF4444"),
                SKColor.Parse("#22C55E"), SKColor.Parse("#F59E0B"),
                SKColor.Parse("#A855F7"), SKColor.Parse("#EC4899"),
            };

            var grupe = CheltuieliAfisate
                .GroupBy(c => c.Categorie)
                .Select((g, i) => new PieSeries<double>
                {
                    Values = new[] { g.Sum(x => x.Suma) },
                    Name = g.Key,
                    Fill = new SolidColorPaint(culori[i % culori.Length]),
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsSize = 12,
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Outer,
                });

            foreach (var s in grupe)
                SeriiGrafic.Add(s);
        }

        // -------------------------
        // ACTUALIZĂRI
        // -------------------------

        private void ActualizeazaTot()
        {
            CheltuieliAfisate.Clear();

            var lista = ToateCheltuielile.AsEnumerable();

            if (CategorieFiltru != "Toate")
                lista = lista.Where(c => c.Categorie == CategorieFiltru);

            foreach (var c in lista)
                CheltuieliAfisate.Add(c);

            ActualizeazaGrafic();
            VerificaAlerta();
            ActualizeazaProprietati();
        }

        private void ActualizeazaProprietati()
        {
            OnPropertyChanged(nameof(TotalCheltuit));
            OnPropertyChanged(nameof(Sold));
            OnPropertyChanged(nameof(StatusBugetMesaj));
            OnPropertyChanged(nameof(StatusBugetCuloare));
        }

        // -------------------------
        // REACȚII LA SCHIMBĂRI (partial methods)
        // -------------------------

        partial void OnCategorieFiltruChanged(string value)
        {
            ActualizeazaTot();
        }

        partial void OnVenitTotalChanged(double value)
        {
            ActualizeazaTot();
            Salveaza();
        }

        partial void OnBugetMaximChanged(double value)
        {
            ActualizeazaTot();
            Salveaza();
        }

        // -------------------------
        // SALVARE
        // -------------------------

        private void Salveaza() =>
            StocareInfo.Salveaza(new List<Cheltuiala>(ToateCheltuielile), BugetMaxim, VenitTotal);
    }
}
