using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace seabattle1
{
    public enum CellState { Empty, Ship, Hit, Miss }
    public enum ShipOrientation { Horizontal, Vertical }
    public enum GamePhase
    {
        StartScreen,
        ShipPlacement,
        PlayerTurn,
        BotTurn,
        GameOver,
        AutoPlacementPreview
    }

    public class Ship
    {
        public int Size { get; set; }
        public bool[] Hits { get; set; }
        public List<Point> Positions { get; set; }
        public bool IsCounted { get; set; } 

        public bool IsSunk
        {
            get { return Hits.All(h => h); }
        }

        public Ship(int size)
        {
            Size = size;
            Hits = new bool[size];
            Positions = new List<Point>();
            IsCounted = false;
        }
    }

    public class GameBoard
    {
        public CellState[,] CellStates { get; private set; }
        public List<Ship> Ships { get; private set; }
        public int Size { get; private set; }

        public GameBoard(int size = 10)
        {
            Size = size;
            CellStates = new CellState[size, size];
            Ships = new List<Ship>();
            InitializeBoard();
        }

        private void InitializeBoard()
        {
            for (int i = 0; i < Size; i++)
            {
                for (int j = 0; j < Size; j++)
                {
                    CellStates[i, j] = CellState.Empty;
                }
            }
        }

        public bool PlaceShip(int startX, int startY, int size, ShipOrientation orientation)
        {
            // Проверка границ
            if (startX < 0 || startY < 0 ||
                (orientation == ShipOrientation.Horizontal && startX + size > Size) ||
                (orientation == ShipOrientation.Vertical && startY + size > Size))
            {
                return false;
            }

            // Проверка на пересечение и соприкосновение с другими кораблями
            for (int i = 0; i < size; i++)
            {
                int x = orientation == ShipOrientation.Horizontal ? startX + i : startX;
                int y = orientation == ShipOrientation.Vertical ? startY + i : startY;

                if (CellStates[x, y] != CellState.Empty)
                    return false;

                // Проверка соседних клеток (включая диагонали)
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int nx = x + dx;
                        int ny = y + dy;

                        if (nx >= 0 && nx < Size && ny >= 0 && ny < Size)
                        {
                            if (CellStates[nx, ny] == CellState.Ship)
                                return false;
                        }
                    }
                }
            }

            // Размещение корабля
            Ship ship = new Ship(size);
            for (int i = 0; i < size; i++)
            {
                int x = orientation == ShipOrientation.Horizontal ? startX + i : startX;
                int y = orientation == ShipOrientation.Vertical ? startY + i : startY;

                CellStates[x, y] = CellState.Ship;
                ship.Positions.Add(new Point(x, y));
            }

            Ships.Add(ship);
            return true;
        }

        public void RemoveShip(int startX, int startY, int size, ShipOrientation orientation)
        {
            for (int i = 0; i < size; i++)
            {
                int x = orientation == ShipOrientation.Horizontal ? startX + i : startX;
                int y = orientation == ShipOrientation.Vertical ? startY + i : startY;

                if (x >= 0 && x < Size && y >= 0 && y < Size)
                {
                    CellStates[x, y] = CellState.Empty;
                }
            }

            // Удаляем корабль из списка
            Ships.RemoveAll(ship => ship.Positions.Any(p => p.X == startX && p.Y == startY));
        }

        public CellState MakeShot(int x, int y)
        {
            if (x < 0 || x >= Size || y < 0 || y >= Size)
                return CellState.Miss;

            if (CellStates[x, y] == CellState.Ship)
            {
                CellStates[x, y] = CellState.Hit;

                // Находим корабль и обновляем попадания
                Ship hitShip = null;
                foreach (var ship in Ships)
                {
                    for (int i = 0; i < ship.Positions.Count; i++)
                    {
                        if (ship.Positions[i].X == x && ship.Positions[i].Y == y)
                        {
                            ship.Hits[i] = true;
                            hitShip = ship;
                            break;
                        }
                    }
                }

                // Если корабль потоплен, отмечаем промахи вокруг него
                if (hitShip != null && hitShip.IsSunk)
                {
                    MarkMissesAroundShip(hitShip);
                }

                return CellState.Hit;
            }
            else if (CellStates[x, y] == CellState.Empty)
            {
                CellStates[x, y] = CellState.Miss;
                return CellState.Miss;
            }

            return CellStates[x, y]; // Уже стреляли сюда
        }

        private void MarkMissesAroundShip(Ship ship)
        {
            foreach (var position in ship.Positions)
            {
                // Отмечаем промахи вокруг каждой клетки корабля
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int nx = position.X + dx;
                        int ny = position.Y + dy;

                        // Проверяем границы и что клетка пустая
                        if (nx >= 0 && nx < Size && ny >= 0 && ny < Size &&
                            CellStates[nx, ny] == CellState.Empty)
                        {
                            CellStates[nx, ny] = CellState.Miss;
                        }
                    }
                }
            }
        }

        public bool IsBoardDead()
        {
            return Ships.All(s => s.IsSunk);
        }

        public void AutoPlaceShips()
        {
            Ships.Clear();
            InitializeBoard();

            int[] shipSizes = { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };
            Random random = new Random();

            foreach (int size in shipSizes)
            {
                bool placed = false;
                int attempts = 0;

                while (!placed && attempts < 100)
                {
                    int x = random.Next(0, Size);
                    int y = random.Next(0, Size);
                    ShipOrientation orientation = (ShipOrientation)random.Next(0, 2);

                    placed = PlaceShip(x, y, size, orientation);
                    attempts++;
                }

                // Если не удалось разместить корабль после 100 попыток
                if (!placed)
                {
                    // Перезапускаем расстановку
                    AutoPlaceShips();
                    return;
                }
            }
        }

        public int GetShipCountBySize(int size)
        {
            return Ships.Count(s => s.Size == size);
        }

        public int GetMaxShipCountBySize(int size)
        {
            switch (size)
            {
                case 4: return 1;
                case 3: return 2;
                case 2: return 3;
                case 1: return 4;
                default: return 0;
            }
        }
    }

    public partial class Form1 : Form
    {
        private GameBoard playerBoard;
        private GameBoard botBoard;
        private GamePhase currentPhase;
        private Random random;
        private GameBoard tempAutoBoard;
        private Panel draggedShipPanel = null;
        private Point dragOffset;
        private bool isDragging = false;
        private Panel shipsPanel; // Панель с кораблями для расстановки
        private Dictionary<Panel, Point> shipOriginalPositions = new Dictionary<Panel, Point>();
        // Статистика
        private int playerShipsSunk;
        private int botShipsSunk;

        // Ссылки на панели для обновления
        private Panel playerBoardPanel;
        private Panel botBoardPanel;

        // Для ручной расстановки
        private int currentShipSize = 4;
        private ShipOrientation currentOrientation = ShipOrientation.Horizontal;
        private int[] availableShips = { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };
        private int currentShipIndex = 0;

        // Флаг для дополнительного хода при попадании
        private bool playerExtraTurn = false;
        private bool botExtraTurn = false;

        // Для умного ИИ бота
        private List<Point> botAvailableCells;
        private List<Point> botHitCells;
        private Point lastHit;
        private bool botIsHunting;

        public Form1()
        {
            InitializeComponent();
            random = new Random();
            InitializeGame();
        }

        private void InitializeGame()
        {   // Очищаем словарь позиций
            shipOriginalPositions.Clear();
            playerBoard = new GameBoard();
            botBoard = new GameBoard();
            tempAutoBoard = new GameBoard();
            currentPhase = GamePhase.StartScreen;

            playerShipsSunk = 0;
            botShipsSunk = 0;

            // Сброс состояния ручной расстановки
            currentShipSize = 4;
            currentOrientation = ShipOrientation.Horizontal;
            currentShipIndex = 0;
            availableShips = new int[] { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };

            // Сброс флагов дополнительных ходов
            playerExtraTurn = false;
            botExtraTurn = false;

            // Инициализация ИИ бота
            botAvailableCells = new List<Point>();
            botHitCells = new List<Point>();
            lastHit = Point.Empty;
            botIsHunting = false;

            // Заполняем список доступных клеток для бота
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 10; y++)
                {
                    botAvailableCells.Add(new Point(x, y));
                }
            }

            botBoard.AutoPlaceShips();

            SetupUI();
        }

        // Новый экран предпросмотра авторасстановки
        private void ShowAutoPlacementPreviewScreen()
        {
            this.Size = new Size(800, 710);
            this.Text = "Морской Бой - Авторасстановка";

            // Создаем временную расстановку если ее нет
            if (tempAutoBoard == null)
            {
                tempAutoBoard = new GameBoard();
                tempAutoBoard.AutoPlaceShips();
            }

            Label titleLabel = new Label();
            titleLabel.Text = "ПРЕДПРОСМОТР";
            titleLabel.Font = new Font("Arial", 16, FontStyle.Bold);
            titleLabel.Size = new Size(350, 30);
            titleLabel.Location = new Point(300, 20);
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;

            // Информация о кораблях
            Label shipsInfoLabel = new Label();
            shipsInfoLabel.Text = GetShipsInfo(tempAutoBoard);
            shipsInfoLabel.Font = new Font("Arial", 10);
            shipsInfoLabel.Size = new Size(400, 60);
            shipsInfoLabel.Location = new Point(280, 60);
            shipsInfoLabel.TextAlign = ContentAlignment.MiddleCenter;

            // Поле с авторасстановкой
            Panel previewPanel = CreateBoardPanel(tempAutoBoard, "Авторасстановка", 300, 140, false, true);

            // Кнопка подтверждения
            Button confirmButton = new Button();
            confirmButton.Text = "В БОЙ";
            confirmButton.Size = new Size(150, 40);
            confirmButton.Location = new Point(500, 530);
            confirmButton.Font = new Font("Arial", 10);

            // Проверяем, что все корабли расставлены перед активацией кнопки
            bool allShipsPlaced = tempAutoBoard.Ships.Count == 10;
            confirmButton.Enabled = allShipsPlaced;

            confirmButton.Click += (s, e) =>
            {
                if (tempAutoBoard.Ships.Count == 10)
                {
                    // Копируем временную расстановку в основную
                    playerBoard = tempAutoBoard;
                    tempAutoBoard = null;
                    currentPhase = GamePhase.PlayerTurn;
                    SetupUI();
                }
                else
                {
                    MessageBox.Show("Не все корабли расставлены! Нажмите 'ПЕРЕРАССТАВИТЬ' для новой расстановки.",
                                  "Невозможно начать игру", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            // Кнопка перерасстановки
            Button regenerateButton = new Button();
            regenerateButton.Text = "ПЕРЕРАССТАВИТЬ";
            regenerateButton.Size = new Size(150, 40);
            regenerateButton.Location = new Point(300, 530);
            regenerateButton.Font = new Font("Arial", 10);
            regenerateButton.Click += (s, e) =>
            {
                tempAutoBoard.AutoPlaceShips();
                UpdateAutoPlacementPreview();
                shipsInfoLabel.Text = GetShipsInfo(tempAutoBoard);

                // Проверяем, что все корабли расставлены и активируем кнопку подтверждения
                bool allShipsPlacedSuccess = tempAutoBoard.Ships.Count == 10;
                confirmButton.Enabled = allShipsPlacedSuccess;

                if (!allShipsPlacedSuccess)
                {
                    MessageBox.Show("Не все корабли удалось расставить! Попробуйте еще раз.", "Внимание",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            this.Controls.AddRange(new Control[] {
        titleLabel, shipsInfoLabel, regenerateButton,
        confirmButton });
            AddBackButtonToGameScreen();
        }

        // Подтверждение выхода
        private bool ConfirmExit(string message)
        {
            DialogResult result = MessageBox.Show(
                message,
                "Подтверждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );
            return result == DialogResult.Yes;
        }

        // Обновление экрана предпросмотра
        private void UpdateAutoPlacementPreview()
        {
            foreach (Control control in this.Controls)
            {
                if (control is Panel panel && panel.Controls.Count > 0)
                {
                    // Проверяем, что это панель с доской
                    var firstControl = panel.Controls[0];
                    if (firstControl is Label label && label.Text.Contains("Авторасстановка"))
                    {
                        UpdateBoardPanel(panel, tempAutoBoard, true);
                        break;
                    }
                }
            }
        }

        // Обработчик кнопки "Назад" для игрового экрана
        private void AddBackButtonToGameScreen()
        {
            Button backButton = new Button();
            backButton.Text = "В ГЛАВНОЕ МЕНЮ";
            backButton.Size = new Size(150, 30);
            backButton.Location = new Point(10, 10);
            backButton.Font = new Font("Arial", 9);
            backButton.Click += (s, e) =>
            {
                if (ConfirmExit("Вы уверены, что хотите выйти в главное меню? Текущая игра будет потеряна."))
                {
                    InitializeGame();
                }
            };
            this.Controls.Add(backButton);
        }

        // Вспомогательный метод для получения информации о кораблях (ДОБАВИТЬ ЭТОТ МЕТОД ТОЖЕ)
        private string GetShipsInfo(GameBoard board)
        {
            return $"4-палубные: {board.GetShipCountBySize(4)}/1 | " +
                   $"3-палубные: {board.GetShipCountBySize(3)}/2 | " +
                   $"2-палубные: {board.GetShipCountBySize(2)}/3 | " +
                   $"1-палубные: {board.GetShipCountBySize(1)}/4";
        }

        private void SetupUI()
        {
            // Очистка контролов
            this.Controls.Clear();
            playerBoardPanel = null;
            botBoardPanel = null;

            switch (currentPhase)
            {
                case GamePhase.StartScreen:
                    ShowStartScreen();
                    break;
                case GamePhase.ShipPlacement:
                    ShowShipPlacementScreen();
                    break;
                case GamePhase.AutoPlacementPreview:
                    ShowAutoPlacementPreviewScreen();
                    break;
                case GamePhase.PlayerTurn:
                case GamePhase.BotTurn:
                    ShowGameScreen();
                    break;
                case GamePhase.GameOver:
                    ShowGameOverScreen();
                    break;
            }
        }

        private void ShowStartScreen()
        {
            this.Size = new Size(400, 300);
            this.Text = "Морской Бой - Стартовый экран";

            Label titleLabel = new Label();
            titleLabel.Text = "МОРСКОЙ БОЙ";
            titleLabel.Font = new Font("Arial", 20, FontStyle.Bold);
            titleLabel.Size = new Size(300, 40);
            titleLabel.Location = new Point(50, 50);
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;

            Button manualPlaceButton = new Button();
            manualPlaceButton.Text = "РАССТАВИТЬ КОРАБЛИ САМОМУ";
            manualPlaceButton.Size = new Size(200, 40);
            manualPlaceButton.Location = new Point(100, 120);
            manualPlaceButton.Font = new Font("Arial", 10);
            manualPlaceButton.Click += (s, e) =>
            {
                currentPhase = GamePhase.ShipPlacement;
                SetupUI();
            };

            Button autoPlaceButton = new Button();
            autoPlaceButton.Text = "АВТОРАССТАНОВКА";
            autoPlaceButton.Size = new Size(200, 40);
            autoPlaceButton.Location = new Point(100, 180);
            autoPlaceButton.Font = new Font("Arial", 10);
            autoPlaceButton.Click += (s, e) =>
            {
                currentPhase = GamePhase.AutoPlacementPreview;
                SetupUI();
            };

            this.Controls.AddRange(new Control[] { titleLabel, manualPlaceButton, autoPlaceButton });
        }

        private void ShowShipPlacementScreen()
        {
            this.Size = new Size(1300, 710);
            this.Text = "Морской Бой - Расстановка кораблей";

            Label titleLabel = new Label();
            titleLabel.Text = "РАССТАВЬТЕ ВАШИ КОРАБЛИ";
            titleLabel.Font = new Font("Arial", 16, FontStyle.Bold);
            titleLabel.Size = new Size(300, 30);
            titleLabel.Location = new Point(500, 20); // Центрируем заголовок
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;

            // Информация о текущем корабле
            Label shipInfoLabel = new Label();
            shipInfoLabel.Text = GetShipPlacementInfo();
            shipInfoLabel.Font = new Font("Arial", 12, FontStyle.Regular);
            shipInfoLabel.Size = new Size(400, 30);
            shipInfoLabel.Location = new Point(450, 60); // Центрируем
            shipInfoLabel.TextAlign = ContentAlignment.MiddleCenter;

            // Панель информации о расставленных кораблях
            Label shipsCountLabel = new Label();
            shipsCountLabel.Text = GetShipsCountInfo();
            shipsCountLabel.Font = new Font("Arial", 10);
            shipsCountLabel.Size = new Size(400, 60);
            shipsCountLabel.Location = new Point(450, 90); // Центрируем
            shipsCountLabel.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(shipsCountLabel);

            // Кнопка начала игры
            Button startGameButton = new Button();
            startGameButton.Text = "В БОЙ";
            startGameButton.Size = new Size(150, 40);
            startGameButton.Location = new Point(575, 620); // Центрируем
            startGameButton.Font = new Font("Arial", 12);
            startGameButton.Enabled = currentShipIndex >= availableShips.Length;
            startGameButton.Click += (s, e) =>
            {
                if (currentShipIndex >= availableShips.Length)
                {
                    currentPhase = GamePhase.PlayerTurn;
                    SetupUI();
                }
            };

            // Создание поля для расстановки - смещаем левее
            playerBoardPanel = CreateBoardPanel(playerBoard, "Ваше поле", 300, 150, false, true, false);

            // Создаем основную панель для кораблей справа - правильное расположение
            shipsPanel = new Panel();
            shipsPanel.Size = new Size(250, 400);
            shipsPanel.Location = new Point(800, 150); // Правая часть формы
            shipsPanel.BorderStyle = BorderStyle.FixedSingle;
            shipsPanel.BackColor = Color.LightGray;

            Label shipsTitleLabel = new Label();
            shipsTitleLabel.Text = "КОРАБЛИ ДЛЯ РАССТАНОВКИ";
            shipsTitleLabel.Font = new Font("Arial", 10, FontStyle.Bold);
            shipsTitleLabel.Size = new Size(230, 20);
            shipsTitleLabel.Location = new Point(10, 10);
            shipsTitleLabel.TextAlign = ContentAlignment.MiddleCenter;
            shipsPanel.Controls.Add(shipsTitleLabel);

            this.Controls.Add(shipsPanel);

            // Создаем корабли для перетаскивания
            CreateDraggableShips();

            this.Controls.AddRange(new Control[] { titleLabel, shipInfoLabel, startGameButton });

            // Обновляем информацию о кораблях
            UpdateShipInfoLabel(shipInfoLabel, startGameButton);
            AddBackButtonToGameScreen();
        }
        private void CreateDraggableShips()
        {
            int[] shipSizes = { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };
            int yPos = 40;

            foreach (int size in shipSizes)
            {
                Panel shipPanel = new Panel();
                shipPanel.Size = new Size(size * 32, 32);
                Point originalLocation = new Point(shipsPanel.Left + 10, shipsPanel.Top + yPos);
                shipPanel.Location = originalLocation;
                shipPanel.BackColor = Color.Gray;
                shipPanel.BorderStyle = BorderStyle.FixedSingle;
                shipPanel.Tag = size;
                shipPanel.Cursor = Cursors.Hand;

                // Сохраняем исходную позицию
                shipOriginalPositions[shipPanel] = originalLocation;

                // Добавляем обработчики для перетаскивания
                shipPanel.MouseDown += ShipPanel_MouseDown;
                shipPanel.MouseMove += ShipPanel_MouseMove;
                shipPanel.MouseUp += ShipPanel_MouseUp;

                this.Controls.Add(shipPanel);
                shipPanel.BringToFront();

                yPos += 40;
            }
        }

        private void ShipPanel_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging || draggedShipPanel == null) return;

            // Перемещаем корабль относительно позиции курсора на всей форме
            Point newLocation = this.PointToClient(Cursor.Position);
            newLocation.Offset(-dragOffset.X, -dragOffset.Y);
            draggedShipPanel.Location = newLocation;

            // Визуальная подсветка - показываем куда разместится корабль
            HighlightShipDropPosition();
        }
        /*private void HighlightShipDropPosition()
        {
            if (draggedShipPanel == null) return;

            // Сбрасываем подсветку всех клеток
            foreach (Control control in playerBoardPanel.Controls)
            {
                if (control is Panel cell && cell.Tag is Point p)
                {
                    cell.BackColor = GetCellColor(playerBoard.CellStates[p.X, p.Y], true);
                }
            }

            // Используем ЦЕНТР корабля для определения позиции
            Point shipCenter = new Point(
                draggedShipPanel.Left + draggedShipPanel.Width / 2,
                draggedShipPanel.Top + draggedShipPanel.Height / 2
            );

            // Проверяем, находится ли центр корабля над игровым полем
            if (playerBoardPanel.Bounds.Contains(shipCenter))
            {
                Point boardLocation = playerBoardPanel.PointToClient(shipCenter);

                // УНИВЕРСАЛЬНЫЙ расчет координат клетки
                int cellX = CalculateCellCoordinate(boardLocation.X, playerBoardPanel, true);
                int cellY = CalculateCellCoordinate(boardLocation.Y, playerBoardPanel, false);

                int shipSize = (int)draggedShipPanel.Tag;
                ShipOrientation orientation = draggedShipPanel.Width > draggedShipPanel.Height ?
                    ShipOrientation.Horizontal : ShipOrientation.Vertical;

                // Проверяем валидность координат
                if (cellX >= 0 && cellX < 10 && cellY >= 0 && cellY < 10)
                {
                    bool canPlace = CanPlaceShip(cellX, cellY, shipSize, orientation);
                    Color highlightColor = canPlace ? Color.LightGreen : Color.Pink;

                    // Подсвечиваем клетки, куда разместится корабль
                    for (int i = 0; i < shipSize; i++)
                    {
                        int x = orientation == ShipOrientation.Horizontal ? cellX + i : cellX;
                        int y = orientation == ShipOrientation.Vertical ? cellY + i : cellY;

                        if (x < 10 && y < 10)
                        {
                            foreach (Control control in playerBoardPanel.Controls)
                            {
                                if (control is Panel cell && cell.Tag is Point p && p.X == x && p.Y == y)
                                {
                                    cell.BackColor = highlightColor;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }*/
        private int CalculateCellCoordinate(int coordinate, Panel boardPanel, bool isXCoordinate)
        {
            // Базовые смещения (настраиваемые)
            int baseOffsetX = 10; // Смещение от левого края панели до первой клетки
            int baseOffsetY = 25; // Смещение от верхнего края панели до первой клетки
            int cellSize = 32;    // Размер клетки с учетом отступов

            if (isXCoordinate)
            {
                return (coordinate - baseOffsetX) / cellSize;
            }
            else
            {
                return (coordinate - baseOffsetY) / cellSize;
            }
        }

        private void ShipPanel_MouseDown(object sender, MouseEventArgs e)
        {
            if (currentShipIndex >= availableShips.Length) return;

            draggedShipPanel = (Panel)sender;
            dragOffset = e.Location;
            isDragging = true;
            draggedShipPanel.BringToFront();

            // Сбрасываем подсветку при начале перетаскивания
            foreach (Control control in playerBoardPanel.Controls)
            {
                if (control is Panel cell && cell.Tag is Point p)
                {
                    cell.BackColor = GetCellColor(playerBoard.CellStates[p.X, p.Y], true);
                }
            }
        }
        private void ReturnShipToPanel(Panel shipPanel)
        {
            // Возвращаем корабль на его исходную позицию
            if (shipOriginalPositions.ContainsKey(shipPanel))
            {
                shipPanel.Location = shipOriginalPositions[shipPanel];
            }

            // Сбрасываем подсветку
            foreach (Control control in playerBoardPanel.Controls)
            {
                if (control is Panel cell && cell.Tag is Point p)
                {
                    cell.BackColor = GetCellColor(playerBoard.CellStates[p.X, p.Y], true);
                }
            }
        }

        private void UpdateShipPlacementInfo()
        {
            foreach (Control control in this.Controls)
            {
                if (control is Label label && label.Text.Contains("Разместите корабль"))
                {
                    Button startButton = null;
                    foreach (Control c in this.Controls)
                    {
                        if (c is Button btn && btn.Text == "В БОЙ")
                        {
                            startButton = (Button)c;
                            break;
                        }
                    }
                    if (startButton != null)
                    {
                        UpdateShipInfoLabel(label, startButton);
                    }
                    break;
                }
            }
        }

        private void ShipPanel_MouseUp(object sender, MouseEventArgs e)
        {
            if (!isDragging || draggedShipPanel == null) return;

            isDragging = false;

            // Используем преобразованные координаты с учетом DPI
            Point shipCenter = GetScaledPoint(
                draggedShipPanel.Left + draggedShipPanel.Width / 2,
                draggedShipPanel.Top + draggedShipPanel.Height / 2
            );

            // Проверяем, находится ли центр корабля над игровым полем
            if (playerBoardPanel.Bounds.Contains(shipCenter))
            {
                // Преобразуем координаты с учетом DPI
                Point boardLocation = playerBoardPanel.PointToClient(shipCenter);

                // УНИВЕРСАЛЬНЫЙ расчет координат клетки с учетом DPI
                int cellX = CalculateCellCoordinate(boardLocation.X, playerBoardPanel, true);
                int cellY = CalculateCellCoordinate(boardLocation.Y, playerBoardPanel, false);

                // Проверяем, что координаты в пределах поля
                if (cellX < 0 || cellX >= 10 || cellY < 0 || cellY >= 10)
                {
                    ReturnShipToPanel(draggedShipPanel);
                    draggedShipPanel = null;
                    return;
                }

                int shipSize = (int)draggedShipPanel.Tag;

                // Определяем ориентацию по форме корабля
                ShipOrientation orientation = draggedShipPanel.Width > draggedShipPanel.Height ?
                    ShipOrientation.Horizontal : ShipOrientation.Vertical;

                // Пытаемся разместить корабль
                if (CanPlaceShip(cellX, cellY, shipSize, orientation))
                {
                    playerBoard.PlaceShip(cellX, cellY, shipSize, orientation);
                    currentShipIndex++;
                    UpdateBoardPanel(playerBoardPanel, playerBoard, true);

                    // Удаляем корабль с формы и из словаря позиций
                    shipOriginalPositions.Remove(draggedShipPanel);
                    this.Controls.Remove(draggedShipPanel);
                    draggedShipPanel.Dispose();

                    // Обновляем информацию
                    UpdateShipPlacementInfo();

                    draggedShipPanel = null;
                    return;
                }
                else
                {
                    MessageBox.Show("Невозможно разместить корабль здесь! Проверьте правила размещения.",
                                  "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            ReturnShipToPanel(draggedShipPanel);
            draggedShipPanel = null;
        }
        private Point GetScaledPoint(int x, int y)
        {
            // Получаем Graphics object для правильного расчета DPI
            using (Graphics g = this.CreateGraphics())
            {
                float dpiScaleX = g.DpiX / 96f;
                float dpiScaleY = g.DpiY / 96f;

                return new Point((int)(x / dpiScaleX), (int)(y / dpiScaleY));
            }
        }
        private void HighlightShipDropPosition()
        {
            if (draggedShipPanel == null) return;

            // Сбрасываем подсветку всех клеток
            foreach (Control control in playerBoardPanel.Controls)
            {
                if (control is Panel cell && cell.Tag is Point p)
                {
                    cell.BackColor = GetCellColor(playerBoard.CellStates[p.X, p.Y], true);
                }
            }

            // Используем преобразованные координаты с учетом DPI
            Point shipCenter = GetScaledPoint(
                draggedShipPanel.Left + draggedShipPanel.Width / 2,
                draggedShipPanel.Top + draggedShipPanel.Height / 2
            );

            // Проверяем, находится ли центр корабля над игровым полем
            if (playerBoardPanel.Bounds.Contains(shipCenter))
            {
                Point boardLocation = playerBoardPanel.PointToClient(shipCenter);

                // УНИВЕРСАЛЬНЫЙ расчет координат клетки с учетом DPI
                int cellX = CalculateCellCoordinate(boardLocation.X, playerBoardPanel, true);
                int cellY = CalculateCellCoordinate(boardLocation.Y, playerBoardPanel, false);

                int shipSize = (int)draggedShipPanel.Tag;
                ShipOrientation orientation = draggedShipPanel.Width > draggedShipPanel.Height ?
                    ShipOrientation.Horizontal : ShipOrientation.Vertical;

                // Проверяем валидность координат
                if (cellX >= 0 && cellX < 10 && cellY >= 0 && cellY < 10)
                {
                    bool canPlace = CanPlaceShip(cellX, cellY, shipSize, orientation);
                    Color highlightColor = canPlace ? Color.LightGreen : Color.Pink;

                    // Подсвечиваем клетки, куда разместится корабль
                    for (int i = 0; i < shipSize; i++)
                    {
                        int x = orientation == ShipOrientation.Horizontal ? cellX + i : cellX;
                        int y = orientation == ShipOrientation.Vertical ? cellY + i : cellY;

                        if (x < 10 && y < 10)
                        {
                            foreach (Control control in playerBoardPanel.Controls)
                            {
                                if (control is Panel cell && cell.Tag is Point p && p.X == x && p.Y == y)
                                {
                                    cell.BackColor = highlightColor;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        private string GetShipsCountInfo()
        {
            return $"4-палубные: {playerBoard.GetShipCountBySize(4)}/{playerBoard.GetMaxShipCountBySize(4)} | " +
                   $"3-палубные: {playerBoard.GetShipCountBySize(3)}/{playerBoard.GetMaxShipCountBySize(3)} | " +
                   $"2-палубные: {playerBoard.GetShipCountBySize(2)}/{playerBoard.GetMaxShipCountBySize(2)} | " +
                   $"1-палубные: {playerBoard.GetShipCountBySize(1)}/{playerBoard.GetMaxShipCountBySize(1)}";
        }

        private string GetShipPlacementInfo()
        {
            if (currentShipIndex >= availableShips.Length)
                return "Все корабли расставлены! Можете начать игру.";

            int currentSize = availableShips[currentShipIndex];
            return $"Разместите корабль размером {currentSize} палубы. Осталось кораблей: {availableShips.Length - currentShipIndex}/10";
        }

        private void UpdateShipInfoLabel(Label infoLabel, Button startButton)
        {
            infoLabel.Text = GetShipPlacementInfo();
            startButton.Enabled = currentShipIndex >= availableShips.Length;

            // Обновляем статистику кораблей
            foreach (Control control in this.Controls)
            {
                if (control is Label label && label.Text.Contains("4-палубные"))
                {
                    label.Text = GetShipsCountInfo();
                    break;
                }
            }
        }

        private Panel CreateBoardPanel(GameBoard board, string title, int x, int y, bool clickable, bool showShips, bool isPlacement = false)
        {
            Panel boardPanel = new Panel();
            boardPanel.Size = new Size(350, 365);
            boardPanel.Location = new Point(x, y);
            boardPanel.BorderStyle = BorderStyle.FixedSingle;

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Size = new Size(200, 20);
            titleLabel.Location = new Point(75, 10);
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;
            titleLabel.Font = new Font("Arial", 12, FontStyle.Bold);

            boardPanel.Controls.Add(titleLabel);

            // Создание клеток поля
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < 10; j++)
                {
                    Panel cell = new Panel();
                    cell.Size = new Size(30, 30);
                    cell.Location = new Point(15 + i * 32, 40 + j * 32);
                    cell.BorderStyle = BorderStyle.FixedSingle;
                    cell.BackColor = GetCellColor(board.CellStates[i, j], showShips);
                    cell.Tag = new Point(i, j);

                    if (clickable)
                    {
                        if (!isPlacement && board == botBoard && currentPhase == GamePhase.PlayerTurn)
                        {
                            cell.MouseEnter += (s, e) => HighlightAim(cell, true);
                            cell.MouseLeave += (s, e) => HighlightAim(cell, false);
                            cell.Click += BotBoardCell_Click;
                        }
                    }

                    boardPanel.Controls.Add(cell);
                }
            }

            this.Controls.Add(boardPanel);
            return boardPanel;
        }

        private void HighlightShipPlacement(Panel cell, GameBoard board, bool highlight)
    {
        if (currentShipIndex >= availableShips.Length) return;

        Point position = (Point)cell.Tag;
        int size = availableShips[currentShipIndex];

        // Сбрасываем подсветку всех клеток
        foreach (Control control in playerBoardPanel.Controls)
        {
            if (control is Panel c && c.Tag is Point p)
            {
                c.BackColor = GetCellColor(board.CellStates[p.X, p.Y], true);
            }
        }

        if (highlight)
        {
            // Подсвечиваем возможное размещение
            bool canPlace = CanPlaceShip(position.X, position.Y, size, currentOrientation);
            Color highlightColor = canPlace ? Color.LightGreen : Color.Pink;

            for (int i = 0; i < size; i++)
            {
                int x = currentOrientation == ShipOrientation.Horizontal ? position.X + i : position.X;
                int y = currentOrientation == ShipOrientation.Vertical ? position.Y + i : position.Y;

                if (x < 10 && y < 10)
                {
                    foreach (Control control in playerBoardPanel.Controls)
                    {
                        if (control is Panel c && c.Tag is Point p && p.X == x && p.Y == y)
                        {
                            c.BackColor = highlightColor;
                            break;
                        }
                    }
                }
            }
        }
    }

        private void HighlightAim(Panel hoveredCell, bool highlight)
        {
            if (currentPhase != GamePhase.PlayerTurn) return;

            Point position = (Point)hoveredCell.Tag;

            // Сбрасываем подсветку всех клеток на поле бота
            foreach (Control control in botBoardPanel.Controls)
            {
                if (control is Panel cell && cell.Tag is Point p)
                {
                    cell.BackColor = GetCellColor(botBoard.CellStates[p.X, p.Y], false);
                }
            }

            if (highlight)
            {
                // Подсвечиваем строку и столбец
                for (int i = 0; i < 10; i++)
                {
                    // Подсвечиваем всю строку
                    foreach (Control control in botBoardPanel.Controls)
                    {
                        if (control is Panel cell && cell.Tag is Point p && p.Y == position.Y)
                        {
                            if (botBoard.CellStates[p.X, p.Y] == CellState.Empty ||
                                botBoard.CellStates[p.X, p.Y] == CellState.Ship)
                            {
                                cell.BackColor = Color.Pink;
                            }
                        }
                    }
                    // Подсвечиваем весь столбец
                    foreach (Control control in botBoardPanel.Controls)
                    {
                        if (control is Panel cell && cell.Tag is Point p && p.X == position.X)
                        {
                            if (botBoard.CellStates[p.X, p.Y] == CellState.Empty ||
                                botBoard.CellStates[p.X, p.Y] == CellState.Ship)
                            {
                                cell.BackColor = Color.Pink;
                            }
                        }
                    }
                }
                // Ярче подсвечиваем целевую клетку
                hoveredCell.BackColor = Color.HotPink;
            }
        }

        private bool CanPlaceShip(int x, int y, int size, ShipOrientation orientation)
        {
            // Временная проверка без фактического размещения
            if (x < 0 || y < 0 ||
                (orientation == ShipOrientation.Horizontal && x + size > 10) ||
                (orientation == ShipOrientation.Vertical && y + size > 10))
            {
                return false;
            }

            for (int i = 0; i < size; i++)
            {
                int cellX = orientation == ShipOrientation.Horizontal ? x + i : x;
                int cellY = orientation == ShipOrientation.Vertical ? y + i : y;

                if (playerBoard.CellStates[cellX, cellY] != CellState.Empty)
                    return false;

                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int nx = cellX + dx;
                        int ny = cellY + dy;

                        if (nx >= 0 && nx < 10 && ny >= 0 && ny < 10)
                        {
                            if (playerBoard.CellStates[nx, ny] == CellState.Ship)
                                return false;
                        }
                    }
                }
            }

            return true;
        }

        private void PlacementCell_Click(object sender, EventArgs e)
        {
            if (currentShipIndex >= availableShips.Length) return;

            Panel cell = (Panel)sender;
            Point position = (Point)cell.Tag;
            int size = availableShips[currentShipIndex];

            if (CanPlaceShip(position.X, position.Y, size, currentOrientation))
            {
                playerBoard.PlaceShip(position.X, position.Y, size, currentOrientation);
                currentShipIndex++;
                UpdateBoardPanel(playerBoardPanel, playerBoard, true);

                // Обновляем информацию о кораблях
                // Обновляем информацию о кораблях
                foreach (Control control in this.Controls)
                {
                    if (control is Label label && label.Text.Contains("Разместите корабль"))
                    {
                        Button startButton = null;
                        foreach (Control c in this.Controls)
                        {
                            // ИЩЕМ КНОПКУ "В БОЙ" ВМЕСТО "НАЧАТЬ ИГРУ"
                            if (c is Button btn && btn.Text == "В БОЙ")
                            {
                                startButton = (Button)c;
                                break;
                            }
                        }
                        if (startButton != null)
                        {
                            UpdateShipInfoLabel(label, startButton);
                        }
                        break;
                    }
                }
            }
            else
            {
                MessageBox.Show("Невозможно разместить корабль здесь! Проверьте правила размещения.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private Color GetCellColor(CellState state, bool showShips)
        {
            switch (state)
            {
                case CellState.Empty:
                    return Color.LightBlue;
                case CellState.Ship:
                    // Показываем корабли только на своем поле
                    return showShips ? Color.Gray : Color.LightBlue;
                case CellState.Hit:
                    return Color.Red;
                case CellState.Miss:
                    return Color.White;
                default:
                    return Color.LightBlue;
            }
        }

        private void UpdateBoardPanel(Panel boardPanel, GameBoard board, bool showShips)
        {
            foreach (Control control in boardPanel.Controls)
            {
                if (control is Panel cell && cell.Tag is Point position)
                {
                    cell.BackColor = GetCellColor(board.CellStates[position.X, position.Y], showShips);
                }
            }
        }

        private void ShowGameScreen()
        {
            this.Size = new Size(1000, 700);
            this.Text = "Морской Бой - Игра";

            // Создание игровых полей
            playerBoardPanel = CreateBoardPanel(playerBoard, "Ваше поле", 50, 50, false, true);
            botBoardPanel = CreateBoardPanel(botBoard, "Поле противника", 550, 50, true, false);

            // Панель статистики
            Panel statsPanel = new Panel();
            statsPanel.Size = new Size(200, 60);
            statsPanel.Location = new Point(350, 430);
            statsPanel.BorderStyle = BorderStyle.FixedSingle;

            Label statsLabel = new Label();
            statsLabel.Text = $"Потоплено кораблей: {botShipsSunk}/10\n" +
                            $"Ваши потери: {playerShipsSunk}/10";
            statsLabel.Size = new Size(380, 80);
            statsLabel.Location = new Point(10, 10);
            statsLabel.Font = new Font("Arial", 10);

            statsPanel.Controls.Add(statsLabel);
            this.Controls.Add(statsPanel);

            AddBackButtonToGameScreen();
        }

        private void BotBoardCell_Click(object sender, EventArgs e)
        {
            if (currentPhase != GamePhase.PlayerTurn) return;

            Panel cell = (Panel)sender;
            Point position = (Point)cell.Tag;

            // Проверяем, не стреляли ли уже в эту клетку
            if (botBoard.CellStates[position.X, position.Y] == CellState.Hit ||
                botBoard.CellStates[position.X, position.Y] == CellState.Miss)
            {
                return; // Уже стреляли сюда
            }

            // Ход игрока
            CellState result = botBoard.MakeShot(position.X, position.Y);
            if (result == CellState.Hit)
            {
                cell.BackColor = Color.Red;

                // Проверка на потопление корабля
                foreach (var ship in botBoard.Ships)
                {
                    if (ship.IsSunk && !ship.IsCounted) // Добавляем проверку, что корабль еще не считался
                    {
                        botShipsSunk++;
                        ship.IsCounted = true; // Помечаем, что корабль уже учтен
                    }
                }

                // Игрок попадает - даем ему дополнительный ход
                playerExtraTurn = true;
            }
            else if (result == CellState.Miss)
            {
                cell.BackColor = Color.White;
                // Игрок промахнулся - сбрасываем флаг дополнительного хода
                playerExtraTurn = false;
            }

            // Обновляем отображение поля бота
            UpdateBoardPanel(botBoardPanel, botBoard, false);

            // Проверка победы игрока
            if (botBoard.IsBoardDead())
            {
                currentPhase = GamePhase.GameOver;
                SetupUI();
                return;
            }

            // Если игрок попал, он ходит снова, иначе ход переходит боту
            if (playerExtraTurn)
            {
                currentPhase = GamePhase.PlayerTurn;
            }
            else
            {
                currentPhase = GamePhase.BotTurn;
                Application.DoEvents(); // Обновляем интерфейс
                System.Threading.Thread.Sleep(1000); // Пауза для видимости хода бота
                BotMakeMove();
            }
        }

        private void BotMakeMove()
        {
            Point target;

            if (botIsHunting && lastHit != Point.Empty)
            {
                // Режим охоты - стреляем рядом с последним попаданием
                target = GetSmartTarget();
                if (target == Point.Empty)
                {
                    // Если не нашли подходящую цель рядом, переходим в случайный режим
                    botIsHunting = false;
                    lastHit = Point.Empty;
                    target = GetRandomTarget();
                }
            }
            else
            {
                // Случайный режим
                target = GetRandomTarget();
            }

            // Ход бота
            CellState result = playerBoard.MakeShot(target.X, target.Y);

            // Обновляем список доступных клеток
            botAvailableCells.Remove(target);

            if (result == CellState.Hit)
            {
                botHitCells.Add(target);

                // Проверка на потопление корабля
                // Проверка на потопление корабля
                foreach (var ship in playerBoard.Ships)
                {
                    if (ship.IsSunk && !ship.IsCounted) // Добавляем проверку, что корабль еще не считался
                    {
                        playerShipsSunk++;
                        ship.IsCounted = true; // Помечаем, что корабль уже учтен
                                               // Удаляем все клетки потопленного корабля из hitCells
                        foreach (var pos in ship.Positions)
                        {
                            botHitCells.Remove(pos);
                        }
                        // Если потопили корабль, сбрасываем режим охоты
                        if (botHitCells.Count == 0)
                        {
                            botIsHunting = false;
                            lastHit = Point.Empty;
                        }
                    }
                }

                // Если попали и корабль не потоплен, переходим в режим охоты
                if (!playerBoard.IsBoardDead() && botHitCells.Count > 0)
                {
                    botIsHunting = true;
                    lastHit = target;
                }

                // Бот попал - даем ему дополнительный ход
                botExtraTurn = true;
            }
            else
            {
                // Бот промахнулся - сбрасываем флаг дополнительного хода
                botExtraTurn = false;
            }

            // Обновляем отображение поля игрока
            UpdateBoardPanel(playerBoardPanel, playerBoard, true);

            // Проверка победы бота
            if (playerBoard.IsBoardDead())
            {
                currentPhase = GamePhase.GameOver;
                SetupUI();
                return;
            }

            // Если бот попал, он ходит снова, иначе ход переходит игроку
            if (botExtraTurn)
            {
                currentPhase = GamePhase.BotTurn;
                Application.DoEvents(); // Обновляем интерфейс
                System.Threading.Thread.Sleep(1000); // Пауза для видимости хода бота
                BotMakeMove(); // Рекурсивный вызов для дополнительного хода
            }
            else
            {
                currentPhase = GamePhase.PlayerTurn;
                SetupUI();
            }
        }

        private Point GetRandomTarget()
        {
            if (botAvailableCells.Count == 0)
                return Point.Empty;

            int randomIndex = random.Next(0, botAvailableCells.Count);
            return botAvailableCells[randomIndex];
        }

        private Point GetSmartTarget()
        {
            // Получаем список возможных направлений для стрельбы
            List<Point> directions = new List<Point>
            {
                new Point(1, 0),  // вправо
                new Point(-1, 0), // влево
                new Point(0, 1),  // вниз
                new Point(0, -1)  // вверх
            };

            // Перемешиваем направления для случайности
            directions = directions.OrderBy(x => random.Next()).ToList();

            foreach (var direction in directions)
            {
                Point testPoint = new Point(lastHit.X + direction.X, lastHit.Y + direction.Y);

                // Проверяем, что точка в пределах поля и доступна для стрельбы
                if (testPoint.X >= 0 && testPoint.X < 10 && testPoint.Y >= 0 && testPoint.Y < 10 &&
                    botAvailableCells.Contains(testPoint))
                {
                    return testPoint;
                }
            }

            // Если не нашли подходящую цель в соседних клетках, ищем среди всех hitCells
            foreach (var hitCell in botHitCells)
            {
                foreach (var direction in directions)
                {
                    Point testPoint = new Point(hitCell.X + direction.X, hitCell.Y + direction.Y);

                    if (testPoint.X >= 0 && testPoint.X < 10 && testPoint.Y >= 0 && testPoint.Y < 10 &&
                        botAvailableCells.Contains(testPoint))
                    {
                        return testPoint;
                    }
                }
            }

            return Point.Empty;
        }

        private void ShowGameOverScreen()
        {
            this.Size = new Size(400, 300);
            this.Text = "Морской Бой - Игра окончена";

            bool playerWon = !playerBoard.IsBoardDead() && botBoard.IsBoardDead();

            Label resultLabel = new Label();
            resultLabel.Text = playerWon ? "ВЫ ПОБЕДИЛИ!" : "ВЫ ПРОИГРАЛИ!";
            resultLabel.Font = new Font("Arial", 20, FontStyle.Bold);
            resultLabel.Size = new Size(300, 40);
            resultLabel.Location = new Point(50, 50);
            resultLabel.TextAlign = ContentAlignment.MiddleCenter;
            resultLabel.ForeColor = playerWon ? Color.Green : Color.Red;

            Label statsLabel = new Label();
            statsLabel.Text = $"Потоплено кораблей противника: {botShipsSunk}/10\n" +
                            $"Ваши потери: {playerShipsSunk}/10";
            statsLabel.Size = new Size(300, 100);
            statsLabel.Location = new Point(50, 100);
            statsLabel.TextAlign = ContentAlignment.MiddleCenter;
            statsLabel.Font = new Font("Arial", 10);

            Button restartButton = new Button();
            restartButton.Text = "НОВАЯ ИГРА";
            restartButton.Size = new Size(150, 40);
            restartButton.Location = new Point(125, 220);
            restartButton.Font = new Font("Arial", 12);
            restartButton.Click += (s, e) =>
            {
                InitializeGame();
            };

            this.Controls.AddRange(new Control[] { resultLabel, statsLabel, restartButton });
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            InitializeGame();
        }

    }

}