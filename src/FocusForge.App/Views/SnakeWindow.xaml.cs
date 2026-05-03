#nullable enable

using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using WpfBrush = System.Windows.Media.Brush;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfCanvas = System.Windows.Controls.Canvas;
using WpfColor = System.Windows.Media.Color;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfPoint = System.Windows.Point;
using WpfRectangle = System.Windows.Shapes.Rectangle;

namespace FocusForge.App.Views;

public partial class SnakeWindow : Window, INotifyPropertyChanged
{
    private const int CellSize = 20;
    private const int Columns = 28;
    private const int Rows = 20;

    private readonly DispatcherTimer _timer;
    private readonly Random _random = new();
    private readonly LinkedList<WpfPoint> _snake = new();
    private WpfPoint _food;
    private Direction _direction = Direction.Right;
    private Direction _pendingDirection = Direction.Right;
    private bool _paused;
    private bool _gameOver;
    private int _score;
    private int _bestScore;
    private string _statusText = "Arrow keys or WASD to move. Space pauses.";

    public SnakeWindow()
    {
        InitializeComponent();
        DataContext = this;
        GameCanvas.Width = Columns * CellSize;
        GameCanvas.Height = Rows * CellSize;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(105) };
        _timer.Tick += (_, _) => Step();

        Loaded += (_, _) =>
        {
            NewGame();
            GameCanvas.Focus();
        };

        Closed += (_, _) => _timer.Stop();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Score
    {
        get => _score;
        private set
        {
            _score = value;
            OnPropertyChanged(nameof(Score));
        }
    }

    public int BestScore
    {
        get => _bestScore;
        private set
        {
            _bestScore = value;
            OnPropertyChanged(nameof(BestScore));
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set
        {
            _statusText = value;
            OnPropertyChanged(nameof(StatusText));
        }
    }

    private void NewGame()
    {
        _snake.Clear();
        _snake.AddLast(new WpfPoint(8, 10));
        _snake.AddLast(new WpfPoint(7, 10));
        _snake.AddLast(new WpfPoint(6, 10));
        _direction = Direction.Right;
        _pendingDirection = Direction.Right;
        _paused = false;
        _gameOver = false;
        Score = 0;
        StatusText = "Arrow keys or WASD to move. Space pauses.";
        PlaceFood();
        Draw();
        _timer.Start();
    }

    private void Step()
    {
        if (_paused || _gameOver)
            return;

        _direction = _pendingDirection;
        var head = _snake.First!.Value;
        var next = _direction switch
        {
            Direction.Up => new WpfPoint(head.X, head.Y - 1),
            Direction.Down => new WpfPoint(head.X, head.Y + 1),
            Direction.Left => new WpfPoint(head.X - 1, head.Y),
            _ => new WpfPoint(head.X + 1, head.Y),
        };

        next = new WpfPoint(
            (next.X + Columns) % Columns,
            (next.Y + Rows) % Rows);

        if (_snake.Contains(next))
        {
            _gameOver = true;
            _timer.Stop();
            BestScore = Math.Max(BestScore, Score);
            StatusText = "Game over. Press Enter to restart.";
            Draw();
            return;
        }

        _snake.AddFirst(next);

        if (next == _food)
        {
            Score += 10;
            BestScore = Math.Max(BestScore, Score);
            PlaceFood();
        }
        else
        {
            _snake.RemoveLast();
        }

        Draw();
    }

    private void PlaceFood()
    {
        WpfPoint candidate;
        do
        {
            candidate = new WpfPoint(_random.Next(Columns), _random.Next(Rows));
        }
        while (_snake.Contains(candidate));

        _food = candidate;
    }

    private void Draw()
    {
        GameCanvas.Children.Clear();

        for (var x = 0; x < Columns; x++)
        {
            for (var y = 0; y < Rows; y++)
            {
                var tile = new WpfRectangle
                {
                    Width = CellSize - 1,
                    Height = CellSize - 1,
                    RadiusX = 3,
                    RadiusY = 3,
                    Fill = ((x + y) % 2 == 0)
                        ? new SolidColorBrush(WpfColor.FromRgb(21, 30, 40))
                        : new SolidColorBrush(WpfColor.FromRgb(18, 26, 35))
                };
                WpfCanvas.SetLeft(tile, x * CellSize);
                WpfCanvas.SetTop(tile, y * CellSize);
                GameCanvas.Children.Add(tile);
            }
        }

        DrawCell(_food, WpfBrushes.White, 7);

        var index = 0;
        foreach (var segment in _snake)
        {
            DrawCell(segment, index == 0 ? WpfBrushes.DeepSkyBlue : WpfBrushes.LawnGreen, 6);
            index++;
        }

        if (_gameOver)
        {
            var text = new System.Windows.Controls.TextBlock
            {
                Text = "GAME OVER",
                FontSize = 44,
                FontWeight = FontWeights.Bold,
                Foreground = WpfBrushes.White,
                Background = new SolidColorBrush(WpfColor.FromArgb(190, 16, 22, 30)),
                Padding = new Thickness(18, 8, 18, 10)
            };
            WpfCanvas.SetLeft(text, 150);
            WpfCanvas.SetTop(text, 170);
            GameCanvas.Children.Add(text);
        }
    }

    private void DrawCell(WpfPoint point, WpfBrush brush, double radius)
    {
        var rect = new WpfRectangle
        {
            Width = CellSize - 3,
            Height = CellSize - 3,
            RadiusX = radius,
            RadiusY = radius,
            Fill = brush
        };
        WpfCanvas.SetLeft(rect, point.X * CellSize + 1.5);
        WpfCanvas.SetTop(rect, point.Y * CellSize + 1.5);
        GameCanvas.Children.Add(rect);
    }

    private void Window_KeyDown(object sender, WpfKeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up:
            case Key.W:
                QueueDirection(Direction.Up);
                break;
            case Key.Down:
            case Key.S:
                QueueDirection(Direction.Down);
                break;
            case Key.Left:
            case Key.A:
                QueueDirection(Direction.Left);
                break;
            case Key.Right:
            case Key.D:
                QueueDirection(Direction.Right);
                break;
            case Key.Space:
                TogglePause();
                break;
            case Key.Enter:
                if (_gameOver)
                    NewGame();
                break;
        }
    }

    private void QueueDirection(Direction next)
    {
        if (IsOpposite(_direction, next))
            return;

        _pendingDirection = next;
    }

    private static bool IsOpposite(Direction current, Direction next)
    {
        return current == Direction.Up && next == Direction.Down ||
               current == Direction.Down && next == Direction.Up ||
               current == Direction.Left && next == Direction.Right ||
               current == Direction.Right && next == Direction.Left;
    }

    private void Pause_Click(object sender, RoutedEventArgs e) => TogglePause();

    private void Restart_Click(object sender, RoutedEventArgs e) => NewGame();

    private void TogglePause()
    {
        if (_gameOver)
            return;

        _paused = !_paused;
        StatusText = _paused ? "Paused. Press Space to resume." : "Arrow keys or WASD to move. Space pauses.";
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }
}
