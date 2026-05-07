using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using cursova.logik; 

namespace cursova;

public partial class MainWindow : Window
{
    private int[,]? _graph;
    private GraphManager _graphManager;
    private TSPSolver? _solver;

    public MainWindow()
    {
        InitializeComponent();
        _graphManager = new GraphManager();
    }

    private void Log(string text)
    {
        OutputText.Text += $"{text}\n";
        MainScrollViewer.ScrollToEnd();
    }

    private void ClearUI()
    {
        OutputText.Text = "";
        GraphCanvas.Children.Clear();
    }

    private void BtnClear_Click(object? sender, RoutedEventArgs e) => ClearUI();

    private async void BtnSave_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;

            var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Зберегти результати курсової роботи",
                DefaultExtension = ".txt",
                FileTypeChoices = new[] { new FilePickerFileType("Текстові файли") { Patterns = new[] { "*.txt" } } },
                SuggestedFileName = "Результати_Комівояжер"
            });

            if (file != null)
            {
                string contentToSave = string.IsNullOrWhiteSpace(OutputText.Text) ? "Результати відсутні." : OutputText.Text;
                await using var stream = await file.OpenWriteAsync();
                await using var streamWriter = new StreamWriter(stream);
                await streamWriter.WriteAsync(contentToSave);
                Log($"\n✅ Файл успішно збережено!");
            }
        }
        catch (Exception ex) { Log($"\n❌ Помилка при збереженні: {ex.Message}"); }
    }

    // --- ВІЗУАЛІЗАЦІЯ ГРАФА ---
    private void DrawGraph(List<int>? route = null, IBrush? routeColor = null)
    {
        GraphCanvas.Children.Clear();
        if (_graph == null) return;
        int n = _graph.GetLength(0);
        
        if (n > 100)
        {
            Log("⚠️ Візуалізацію пропущено для великого графа (>100 міст).");
            return;
        }

        routeColor ??= Brushes.Red;

        double width = GraphCanvas.Bounds.Width == 0 ? 500 : GraphCanvas.Bounds.Width;
        double height = GraphCanvas.Bounds.Height == 0 ? 400 : GraphCanvas.Bounds.Height;
        double centerX = width / 2;
        double centerY = height / 2;
        double radius = Math.Min(width, height) / 2 - 30;

        Point[] positions = new Point[n];
        for (int i = 0; i < n; i++)
        {
            double angle = i * 2 * Math.PI / n - Math.PI / 2;
            positions[i] = new Point(centerX + radius * Math.Cos(angle), centerY + radius * Math.Sin(angle));
        }

        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                if (_graph[i, j] > 0)
                    GraphCanvas.Children.Add(new Line { StartPoint = positions[i], EndPoint = positions[j], Stroke = Brushes.LightGray, StrokeThickness = 1 });

        if (route != null)
        {
            for (int i = 0; i < route.Count - 1; i++)
                GraphCanvas.Children.Add(new Line { StartPoint = positions[route[i]], EndPoint = positions[route[i+1]], Stroke = routeColor, StrokeThickness = 3 });
            GraphCanvas.Children.Add(new Line { StartPoint = positions[route[^1]], EndPoint = positions[route[0]], Stroke = routeColor, StrokeThickness = 3 });
        }

        for (int i = 0; i < n; i++)
        {
            var ellipse = new Ellipse { Width = 26, Height = 26, Fill = Brushes.LightBlue, Stroke = Brushes.DarkBlue, StrokeThickness = 1.5 };
            Canvas.SetLeft(ellipse, positions[i].X - 13);
            Canvas.SetTop(ellipse, positions[i].Y - 13);
            GraphCanvas.Children.Add(ellipse);
            var txt = new TextBlock { Text = i.ToString(), FontSize = 10, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var brd = new Border { Width = 26, Height = 26, Child = txt };
            Canvas.SetLeft(brd, positions[i].X - 13);
            Canvas.SetTop(brd, positions[i].Y - 13);
            GraphCanvas.Children.Add(brd);
        }
    }

    // --- БЛОК 1: ВИПАДКОВА ГЕНЕРАЦІЯ (Оновлені перевірки) ---
    private void BtnGenerate_Click(object? sender, RoutedEventArgs e)
    {
        ClearUI();
        
        // Перевірка кількості міст
        if (!int.TryParse(InputNodes.Text, out int n)) 
        { Log("❌ Помилка: У поле 'Кількість міст' введено літери або спецсимволи! Вводьте лише цифри."); return; }
        if (n < 3 || n > 1000) 
        { Log("❌ Помилка: Кількість міст має бути від 3 до 1000."); return; }
        
        // Перевірка мінімальної відстані
        if (!int.TryParse(InputMinDist.Text, out int min)) 
        { Log("❌ Помилка: У поле 'Мін. відстань' введено не цифру!"); return; }
        if (min < 0 || min > 1000) 
        { Log("❌ Помилка: Мінімальна відстань має бути від 0 до 1000."); return; }
        
        // Перевірка максимальної відстані
        if (!int.TryParse(InputMaxDist.Text, out int max)) 
        { Log("❌ Помилка: У поле 'Макс. відстань' введено не цифру!"); return; }
        if (max <= min || max > 1000) 
        { Log("❌ Помилка: Максимальна відстань має бути від 0 до 1000 та більшою за мінімальну."); return; }

        Log($"> Генерація графа для {n} міст...");
        _graph = _graphManager.GenerateRandomGraph(n, min, max);
        _solver = new TSPSolver(_graph);
        Log("✅ Граф згенеровано.");
        PrintMatrix(_graph, n);
        DrawGraph(); 
    }

    // --- БЛОК 2: РУЧНЕ ВВЕДЕННЯ (Оновлені перевірки) ---
    private void BtnManual_Click(object? sender, RoutedEventArgs e)
    {
        ClearUI();
        string text = InputMatrix.Text ?? "";
        if (string.IsNullOrWhiteSpace(text)) { Log("❌ Помилка: Введіть матрицю."); return; }

        try
        {
            string[] rows = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int n = rows.Length;
            if (n < 3 || n > 1000) { Log("❌ Помилка: міст має бути від 3 до 1000."); return; }

            int[,] temp = new int[n, n];
            for (int i = 0; i < n; i++)
            {
                string[] cols = rows[i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (cols.Length != n) { Log($"❌ Помилка: Рядок {i+1} містить не {n} значень."); return; }
                for (int j = 0; j < n; j++)
                {
                    // Детальна перевірка кожного значення в матриці
                    if (!int.TryParse(cols[j], out int v)) 
                    { Log($"❌ Помилка: Значення '{cols[j]}' не є цифрою! Приберіть букви з матриці."); return; }
                    if (v < 0 || v > 1000) 
                    { Log($"❌ Помилка: Значення '{cols[j]}' має бути від 0 до 1000."); return; }
                    if (i == j && v != 0) 
                    { Log($"❌ Помилка: Діагональ ({i+1},{j+1}) має бути 0."); return; }
                    
                    temp[i, j] = v;
                }
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (temp[i,j] != temp[j,i]) { Log("❌ Помилка: Матриця несиметрична."); return; }

            _graph = temp;
            _solver = new TSPSolver(_graph);
            Log($"✅ Матриця {n}x{n} зчитана.");
            PrintMatrix(_graph, n);
            DrawGraph(); 
        }
        catch (Exception ex) { Log($"❌ Помилка: {ex.Message}"); }
    }

    // --- ЗАПУСК АЛГОРИТМІВ ---
    private async void RunAlgorithm(string name, Func<List<int>> algo, IBrush algoColor)
    {
        if (_graph == null || _solver == null) { Log("⚠️ Спочатку згенеруйте граф."); return; }

        DrawGraph(null);
        await Task.Delay(150);

        Stopwatch sw = Stopwatch.StartNew();
        var route = algo();
        sw.Stop();
        int dist = _solver.CalculateDistance(route);

        Log($"\n--- {name} ---");
        string rStr = route.Count <= 20 
            ? string.Join(" -> ", route) + $" -> {route[0]}"
            : string.Join(" -> ", route.Take(20)) + $" -> ... -> {route[0]}";
            
        Log($"Маршрут: {rStr}\nДовжина: {dist}\nЧас: {sw.ElapsedMilliseconds} мс");
        DrawGraph(route, algoColor);
    }

    private void BtnNearest_Click(object? sender, RoutedEventArgs e) 
    { if (_solver != null) RunAlgorithm("НАЙБЛИЖЧИЙ СУСІД", () => _solver.SolveNearestNeighbor(0), Brushes.Red); }
    
    private void BtnGreedy_Click(object? sender, RoutedEventArgs e) 
    { if (_solver != null) RunAlgorithm("ЖАДІБНИЙ АЛГОРИТМ", () => _solver.SolveGreedy(), Brushes.DarkOrange); }
    
    private void BtnAnnealing_Click(object? sender, RoutedEventArgs e) 
    { if (_solver != null) RunAlgorithm("ІМІТАЦІЯ ВІДПАЛУ", () => _solver.SolveSimulatedAnnealing(1000, 0.99), Brushes.Magenta); }

    private void PrintMatrix(int[,] m, int size)
    {
        Log("\nМатриця суміжності (фрагмент 10x10):");
        int lim = Math.Min(size, 10);
        for (int i = 0; i < lim; i++)
        {
            string row = "";
            for (int j = 0; j < lim; j++) row += m[i, j].ToString().PadLeft(5) + " ";
            if (size > 10) row += "  ...";
            Log(row);
        }
        if (size > 10) Log("  ...  ...  ...  ...  ...");
    }
}