#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OOP_Lab4.Data;
using OOP_Lab4.Models;
using OOP_Lab4.Repositories;
using OOP_Lab4.Services;
using OOP_Lab4.UI;

// ===========================================================================
//  РІВЕНЬ 1. МОДЕЛІ (дані, які "зберігаються в базі даних")
// ===========================================================================
namespace OOP_Lab4.Models
{
    // ----- Ігри (успадкування з Lab 2 без змін) -----

    public abstract class Game
    {
        private static int _nextId = 0;     // статичний лічильник для унікальних id

        public int Id { get; }
        public int BaseRating { get; }
        public abstract string TypeName { get; }

        protected Game(int baseRating)
        {
            if (baseRating < 0)
            {
                throw new ArgumentException(
                    "Рейтинг, на який грають, не може бути від'ємним", nameof(baseRating));
            }
            Id = ++_nextId;
            BaseRating = baseRating;
        }

        public abstract int CalculateRating(string playerName);
    }

    public class StandardGame : Game
    {
        public StandardGame(int rating) : base(rating) { }

        public override string TypeName => "Стандартна";

        public override int CalculateRating(string playerName)
        {
            return BaseRating;
        }
    }

    public class TrainingGame : Game
    {
        public TrainingGame() : base(0) { }

        public override string TypeName => "Тренувальна";

        public override int CalculateRating(string playerName)
        {
            return 0;
        }
    }

    public class SingleRatedGame : Game
    {
        public string RatedPlayerName { get; }

        public SingleRatedGame(int rating, string ratedPlayerName) : base(rating)
        {
            if (string.IsNullOrWhiteSpace(ratedPlayerName))
            {
                throw new ArgumentException(
                    "Ім'я гравця не може бути порожнім", nameof(ratedPlayerName));
            }
            RatedPlayerName = ratedPlayerName;
        }

        public override string TypeName => "Лише 1 гравець";

        public override int CalculateRating(string playerName)
        {
            return playerName == RatedPlayerName ? BaseRating : 0;
        }
    }

    public static class GameFactory
    {
        public static Game CreateStandardGame(int rating)
        {
            return (Game)new StandardGame(rating);
        }

        public static Game CreateTrainingGame()
        {
            return (Game)new TrainingGame();
        }

        public static Game CreateSingleRatedGame(int rating, string ratedPlayerName)
        {
            return (Game)new SingleRatedGame(rating, ratedPlayerName);
        }
    }

    // ----- Результат гри для конкретного гравця (запис в "таблиці" результатів) -----

    public class GameResult
    {
        private static int _nextId = 0;

        public int Id { get; }
        public int Index { get; }               // порядковий номер у історії гравця
        public int GameId { get; }              // посилання на гру
        public int PlayerId { get; }            // посилання на гравця
        public string OpponentName { get; }
        public bool IsWin { get; }
        public int GameRating { get; }          // на який рейтинг грав цей гравець
        public int RatingChange { get; }        // на скільки реально змінився рейтинг

        public GameResult(int index, int gameId, int playerId, string opponentName,
                          bool isWin, int gameRating, int ratingChange)
        {
            Id = ++_nextId;
            Index = index;
            GameId = gameId;
            PlayerId = playerId;
            OpponentName = opponentName;
            IsWin = isWin;
            GameRating = gameRating;
            RatingChange = ratingChange;
        }
    }

    // ----- Гравці (успадкування з Lab 2, історія тепер зберігається в БД) -----

    public abstract class GameAccount
    {
        protected const int MinRating = 1;
        private static int _nextId = 0;

        public int Id { get; }
        public string UserName { get; }
        public int CurrentRating { get; private set; }
        public int GamesCount { get; private set; }
        public abstract string AccountType { get; }

        protected GameAccount(string userName, int startRating = MinRating)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new ArgumentException(
                    "Ім'я користувача не може бути порожнім", nameof(userName));
            }
            if (startRating < MinRating)
            {
                throw new ArgumentException(
                    "Початковий рейтинг не може бути меншим за 1", nameof(startRating));
            }
            Id = ++_nextId;
            UserName = userName;
            CurrentRating = startRating;
        }

        protected abstract int CalculateWinPoints(int gameRating);

        protected virtual int CalculateLosePoints(int gameRating)
        {
            return gameRating;
        }

        protected virtual void OnGameFinished(bool isWin) { }

        // Тепер методи повертають запис про результат; зберігає його сервіс
        public GameResult WinGame(string opponentName, Game game)
        {
            return PlayGame(opponentName, game, true);
        }

        public GameResult LoseGame(string opponentName, Game game)
        {
            return PlayGame(opponentName, game, false);
        }

        private GameResult PlayGame(string opponentName, Game game, bool isWin)
        {
            if (string.IsNullOrWhiteSpace(opponentName))
            {
                throw new ArgumentException(
                    "Ім'я опонента не може бути порожнім", nameof(opponentName));
            }
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game), "Гра не може бути null");
            }

            int gameRating = game.CalculateRating(UserName);
            int points = isWin ? CalculateWinPoints(gameRating)
                               : CalculateLosePoints(gameRating);

            int oldRating = CurrentRating;
            CurrentRating = isWin
                ? CurrentRating + points
                : Math.Max(MinRating, CurrentRating - points);
            GamesCount++;

            if (gameRating > 0)
            {
                OnGameFinished(isWin);
            }

            return new GameResult(GamesCount, game.Id, Id, opponentName,
                                  isWin, gameRating, CurrentRating - oldRating);
        }
    }

    public class StandardAccount : GameAccount
    {
        public StandardAccount(string userName, int startRating = 1)
            : base(userName, startRating) { }

        public override string AccountType => "Стандартний";

        protected override int CalculateWinPoints(int gameRating)
        {
            return gameRating;
        }
    }

    public class HalfLossAccount : GameAccount
    {
        public HalfLossAccount(string userName, int startRating = 1)
            : base(userName, startRating) { }

        public override string AccountType => "Півпрограш";

        protected override int CalculateWinPoints(int gameRating)
        {
            return gameRating;
        }

        protected override int CalculateLosePoints(int gameRating)
        {
            return gameRating / 2;
        }
    }

    public class WinStreakAccount : GameAccount
    {
        private const int MaxBonus = 5;
        private int _winStreak = 0;

        public int CurrentWinStreak => _winStreak;

        public WinStreakAccount(string userName, int startRating = 1)
            : base(userName, startRating) { }

        public override string AccountType => "Серія перемог";

        protected override int CalculateWinPoints(int gameRating)
        {
            int bonus = gameRating > 0 ? Math.Min(_winStreak, MaxBonus) : 0;
            return gameRating + bonus;
        }

        protected override void OnGameFinished(bool isWin)
        {
            _winStreak = isWin ? _winStreak + 1 : 0;
        }
    }
}

// ===========================================================================
//  РІВЕНЬ 2. DbContext (імітація бази даних)
// ===========================================================================
namespace OOP_Lab4.Data
{
    // Зберігає "таблиці" у вигляді списків і наповнює їх початковими даними
    public class DbContext
    {
        public List<GameAccount> Accounts { get; } = new List<GameAccount>();
        public List<Game> Games { get; } = new List<Game>();
        public List<GameResult> GameResults { get; } = new List<GameResult>();

        public DbContext()
        {
            Seed();
        }

        // Початкові дані: 2 гравці і одна зіграна гра між ними
        private void Seed()
        {
            GameAccount stas = new StandardAccount("Stas", 10);
            GameAccount andrii = new HalfLossAccount("Andrii", 5);
            Accounts.Add(stas);
            Accounts.Add(andrii);

            Game game = GameFactory.CreateStandardGame(10);
            Games.Add(game);
            GameResults.Add(stas.WinGame(andrii.UserName, game));
            GameResults.Add(andrii.LoseGame(stas.UserName, game));
        }
    }
}

// ===========================================================================
//  РІВЕНЬ 3. REPOSITORY (доступ до даних, CRUD)
// ===========================================================================
namespace OOP_Lab4.Repositories
{
    public interface IAccountRepository
    {
        void Create(GameAccount account);
        IEnumerable<GameAccount> ReadAll();
        GameAccount ReadById(int id);
        void Update(GameAccount account);
        bool Delete(int id);
    }

    public interface IGameRepository
    {
        void Create(Game game);
        IEnumerable<Game> ReadAll();
        Game ReadById(int id);
        void Update(Game game);
        bool Delete(int id);
    }

    public interface IGameResultRepository
    {
        void Create(GameResult result);
        IEnumerable<GameResult> ReadAll();
        GameResult ReadById(int id);
        void Update(GameResult result);
        bool Delete(int id);
    }

    public class AccountRepository : IAccountRepository
    {
        private readonly DbContext _db;

        public AccountRepository(DbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Create(GameAccount account)
        {
            if (account == null) throw new ArgumentNullException(nameof(account));
            _db.Accounts.Add(account);
        }

        public IEnumerable<GameAccount> ReadAll()
        {
            return _db.Accounts.ToList();
        }

        public GameAccount ReadById(int id)
        {
            return _db.Accounts.FirstOrDefault(a => a.Id == id);
        }

        public void Update(GameAccount account)
        {
            if (account == null) throw new ArgumentNullException(nameof(account));
            int index = _db.Accounts.FindIndex(a => a.Id == account.Id);
            if (index < 0) throw new KeyNotFoundException($"Гравця з id {account.Id} не знайдено");
            _db.Accounts[index] = account;
        }

        public bool Delete(int id)
        {
            return _db.Accounts.RemoveAll(a => a.Id == id) > 0;
        }
    }

    public class GameRepository : IGameRepository
    {
        private readonly DbContext _db;

        public GameRepository(DbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Create(Game game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            _db.Games.Add(game);
        }

        public IEnumerable<Game> ReadAll()
        {
            return _db.Games.ToList();
        }

        public Game ReadById(int id)
        {
            return _db.Games.FirstOrDefault(g => g.Id == id);
        }

        public void Update(Game game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            int index = _db.Games.FindIndex(g => g.Id == game.Id);
            if (index < 0) throw new KeyNotFoundException($"Гру з id {game.Id} не знайдено");
            _db.Games[index] = game;
        }

        public bool Delete(int id)
        {
            return _db.Games.RemoveAll(g => g.Id == id) > 0;
        }
    }

    public class GameResultRepository : IGameResultRepository
    {
        private readonly DbContext _db;

        public GameResultRepository(DbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Create(GameResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            _db.GameResults.Add(result);
        }

        public IEnumerable<GameResult> ReadAll()
        {
            return _db.GameResults.ToList();
        }

        public GameResult ReadById(int id)
        {
            return _db.GameResults.FirstOrDefault(r => r.Id == id);
        }

        public void Update(GameResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            int index = _db.GameResults.FindIndex(r => r.Id == result.Id);
            if (index < 0) throw new KeyNotFoundException($"Результат з id {result.Id} не знайдено");
            _db.GameResults[index] = result;
        }

        public bool Delete(int id)
        {
            return _db.GameResults.RemoveAll(r => r.Id == id) > 0;
        }
    }
}

// ===========================================================================
//  РІВЕНЬ 4. SERVICE (бізнес-логіка поверх репозиторіїв)
// ===========================================================================
namespace OOP_Lab4.Services
{
    public interface IAccountService
    {
        GameAccount CreateAccount(GameAccount account);
        IEnumerable<GameAccount> ReadAccounts();
        GameAccount ReadAccountById(int id);
        bool DeleteAccount(int id);
    }

    public interface IGameService
    {
        Game CreateGame(Game game);
        IEnumerable<Game> ReadGames();
        Game ReadGameById(int id);
        IEnumerable<Game> ReadPlayerGamesByPlayerId(int playerId);
        IEnumerable<GameResult> ReadPlayerResultsByPlayerId(int playerId);
        void PlayGame(int winnerId, int loserId, Game game);
    }

    // Сервіс отримує репозиторій через ІНТЕРФЕЙС, а не конкретний клас
    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _accounts;

        public AccountService(IAccountRepository accounts)
        {
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public GameAccount CreateAccount(GameAccount account)
        {
            if (account == null)
            {
                throw new ArgumentNullException(nameof(account), "Гравець не може бути null");
            }
            if (_accounts.ReadAll().Any(a =>
                    string.Equals(a.UserName, account.UserName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException($"Гравець з ім'ям {account.UserName} вже існує");
            }
            _accounts.Create(account);
            return account;
        }

        public IEnumerable<GameAccount> ReadAccounts()
        {
            return _accounts.ReadAll();
        }

        public GameAccount ReadAccountById(int id)
        {
            return _accounts.ReadById(id);
        }

        public bool DeleteAccount(int id)
        {
            return _accounts.Delete(id);
        }
    }

    public class GameService : IGameService
    {
        private readonly IGameRepository _games;
        private readonly IGameResultRepository _results;
        private readonly IAccountRepository _accounts;

        public GameService(IGameRepository games, IGameResultRepository results,
                           IAccountRepository accounts)
        {
            _games = games ?? throw new ArgumentNullException(nameof(games));
            _results = results ?? throw new ArgumentNullException(nameof(results));
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
        }

        public Game CreateGame(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game), "Гра не може бути null");
            }
            _games.Create(game);
            return game;
        }

        public IEnumerable<Game> ReadGames()
        {
            return _games.ReadAll();
        }

        public Game ReadGameById(int id)
        {
            return _games.ReadById(id);
        }

        public IEnumerable<GameResult> ReadPlayerResultsByPlayerId(int playerId)
        {
            if (_accounts.ReadById(playerId) == null)
            {
                throw new KeyNotFoundException($"Гравця з id {playerId} не знайдено");
            }
            return _results.ReadAll().Where(r => r.PlayerId == playerId).OrderBy(r => r.Index);
        }

        public IEnumerable<Game> ReadPlayerGamesByPlayerId(int playerId)
        {
            List<int> gameIds = ReadPlayerResultsByPlayerId(playerId)
                .Select(r => r.GameId).Distinct().ToList();
            return _games.ReadAll().Where(g => gameIds.Contains(g.Id));
        }

        // Зіграти гру: перевірки -> зберегти гру -> оновити гравців -> зберегти результати
        public void PlayGame(int winnerId, int loserId, Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game), "Гра не може бути null");
            }
            if (winnerId == loserId)
            {
                throw new ArgumentException("Гравець не може грати сам з собою");
            }
            GameAccount winner = _accounts.ReadById(winnerId)
                ?? throw new KeyNotFoundException($"Гравця з id {winnerId} не знайдено");
            GameAccount loser = _accounts.ReadById(loserId)
                ?? throw new KeyNotFoundException($"Гравця з id {loserId} не знайдено");

            // Гру, вже створену через CreateGame, вдруге не додаємо
            if (_games.ReadById(game.Id) == null)
            {
                _games.Create(game);
            }

            GameResult winnerResult = winner.WinGame(loser.UserName, game);
            GameResult loserResult = loser.LoseGame(winner.UserName, game);

            _accounts.Update(winner);
            _accounts.Update(loser);
            _results.Create(winnerResult);
            _results.Create(loserResult);
        }
    }
}

// ===========================================================================
//  РІВЕНЬ 5. UI (команди користувача, працюють лише через Service)
// ===========================================================================
namespace OOP_Lab4.UI
{
    // Контракт команди: опис можливості та її виконання
    public interface IUserInterface
    {
        string GetInfo();
        void Action();
    }

    // Допоміжний клас для читання введення
    public static class Input
    {
        public static string ReadText(string prompt)
        {
            Console.Write(prompt + ": ");
            string text = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                throw new ArgumentException("Значення не може бути порожнім");
            }
            return text;
        }

        public static int ReadNumber(string prompt, int min, int max)
        {
            string text = ReadText($"{prompt} ({min}-{max})");
            if (!int.TryParse(text, out int number) || number < min || number > max)
            {
                throw new ArgumentException($"Потрібно ввести число від {min} до {max}");
            }
            return number;
        }

        // Пошук гравця за іменем або ID
        public static GameAccount ReadPlayer(IAccountService accounts, string prompt)
        {
            string text = ReadText(prompt + " (ім'я або ID)");
            GameAccount player = accounts.ReadAccounts().FirstOrDefault(a =>
                string.Equals(a.UserName, text, StringComparison.OrdinalIgnoreCase));
            if (player == null && int.TryParse(text, out int id))
            {
                player = accounts.ReadAccountById(id);
            }
            return player ?? throw new KeyNotFoundException($"Гравця \"{text}\" не знайдено");
        }
    }

    public class ViewAllPlayers : IUserInterface
    {
        private readonly IAccountService _accounts;

        public ViewAllPlayers(IAccountService accounts)
        {
            _accounts = accounts;
        }

        public string GetInfo() => "Показати всіх гравців";

        public void Action()
        {
            Console.WriteLine(
                "ID".PadRight(5) + "Ім'я".PadRight(12) + "Тип".PadRight(16) +
                "Рейтинг".PadRight(10) + "Ігор");
            Console.WriteLine(new string('-', 50));
            foreach (GameAccount a in _accounts.ReadAccounts())
            {
                Console.WriteLine(
                    a.Id.ToString().PadRight(5) + a.UserName.PadRight(12) +
                    a.AccountType.PadRight(16) + a.CurrentRating.ToString().PadRight(10) +
                    a.GamesCount);
            }
        }
    }

    public class AddPlayer : IUserInterface
    {
        private readonly IAccountService _accounts;

        public AddPlayer(IAccountService accounts)
        {
            _accounts = accounts;
        }

        public string GetInfo() => "Додати гравця";

        public void Action()
        {
            string name = Input.ReadText("Ім'я гравця");
            Console.WriteLine("Тип акаунта: 1 - Стандартний, 2 - Півпрограш, 3 - Серія перемог");
            int type = Input.ReadNumber("Тип", 1, 3);
            int rating = Input.ReadNumber("Початковий рейтинг", 1, 10000);

            GameAccount account = type switch
            {
                1 => new StandardAccount(name, rating),
                2 => new HalfLossAccount(name, rating),
                _ => new WinStreakAccount(name, rating)
            };
            _accounts.CreateAccount(account);
            Console.WriteLine($"Створено гравця {account.UserName}, ID {account.Id}");
        }
    }

    public class ViewPlayerStats : IUserInterface
    {
        private readonly IAccountService _accounts;
        private readonly IGameService _games;

        public ViewPlayerStats(IAccountService accounts, IGameService games)
        {
            _accounts = accounts;
            _games = games;
        }

        public string GetInfo() => "Статистика гравця";

        public void Action()
        {
            GameAccount player = Input.ReadPlayer(_accounts, "Гравець");
            List<GameResult> results = _games.ReadPlayerResultsByPlayerId(player.Id).ToList();
            int wins = results.Count(r => r.IsWin);

            Console.WriteLine($"Гравець: {player.UserName} ({player.AccountType})");
            Console.WriteLine($"Поточний рейтинг: {player.CurrentRating}");
            Console.WriteLine($"Зіграно: {player.GamesCount} | Перемог: {wins} | Поразок: {results.Count - wins}");
        }
    }

    public class ViewPlayerGames : IUserInterface
    {
        private readonly IAccountService _accounts;
        private readonly IGameService _games;

        public ViewPlayerGames(IAccountService accounts, IGameService games)
        {
            _accounts = accounts;
            _games = games;
        }

        public string GetInfo() => "Ігри гравця";

        public void Action()
        {
            GameAccount player = Input.ReadPlayer(_accounts, "Гравець");
            List<GameResult> results = _games.ReadPlayerResultsByPlayerId(player.Id).ToList();
            if (results.Count == 0)
            {
                Console.WriteLine("Гравець ще не зіграв жодної гри.");
                return;
            }
            Dictionary<int, Game> games = _games.ReadPlayerGamesByPlayerId(player.Id)
                .ToDictionary(g => g.Id);

            Console.WriteLine(
                "Індекс".PadRight(8) + "ID гри".PadRight(8) + "Тип гри".PadRight(17) +
                "Опонент".PadRight(12) + "Результат".PadRight(11) +
                "Рейтинг гри".PadRight(13) + "Зміна");
            Console.WriteLine(new string('-', 75));
            foreach (GameResult r in results)
            {
                Console.WriteLine(
                    r.Index.ToString().PadRight(8) +
                    r.GameId.ToString().PadRight(8) +
                    games[r.GameId].TypeName.PadRight(17) +
                    r.OpponentName.PadRight(12) +
                    (r.IsWin ? "Перемога" : "Поразка").PadRight(11) +
                    r.GameRating.ToString().PadRight(13) +
                    r.RatingChange.ToString("+#;-#;0"));
            }
        }
    }

    public class PlayNewGame : IUserInterface
    {
        private readonly IAccountService _accounts;
        private readonly IGameService _games;

        public PlayNewGame(IAccountService accounts, IGameService games)
        {
            _accounts = accounts;
            _games = games;
        }

        public string GetInfo() => "Зіграти гру";

        public void Action()
        {
            GameAccount winner = Input.ReadPlayer(_accounts, "Переможець");
            GameAccount loser = Input.ReadPlayer(_accounts, "Переможений");
            if (winner.Id == loser.Id)
            {
                throw new ArgumentException("Гравець не може грати сам з собою");
            }

            Console.WriteLine("Тип гри: 1 - Стандартна, 2 - Тренувальна, 3 - На рейтинг грає 1 гравець");
            int type = Input.ReadNumber("Тип", 1, 3);

            Game game;
            if (type == 2)
            {
                game = GameFactory.CreateTrainingGame();
            }
            else
            {
                int rating = Input.ReadNumber("Рейтинг гри", 0, 10000);
                if (type == 1)
                {
                    game = GameFactory.CreateStandardGame(rating);
                }
                else
                {
                    GameAccount rated = Input.ReadPlayer(_accounts, "Хто грає на рейтинг");
                    if (rated.Id != winner.Id && rated.Id != loser.Id)
                    {
                        throw new ArgumentException("Цей гравець не бере участі у грі");
                    }
                    game = GameFactory.CreateSingleRatedGame(rating, rated.UserName);
                }
            }

            _games.PlayGame(winner.Id, loser.Id, game);
            Console.WriteLine($"Гру {game.Id} записано. {winner.UserName}: {winner.CurrentRating}, " +
                              $"{loser.UserName}: {loser.CurrentRating}");
        }
    }

    public class ViewAllGames : IUserInterface
    {
        private readonly IGameService _games;

        public ViewAllGames(IGameService games)
        {
            _games = games;
        }

        public string GetInfo() => "Показати всі ігри";

        public void Action()
        {
            Console.WriteLine("ID".PadRight(5) + "Тип гри".PadRight(17) + "Рейтинг гри");
            Console.WriteLine(new string('-', 35));
            foreach (Game g in _games.ReadGames())
            {
                Console.WriteLine(
                    g.Id.ToString().PadRight(5) + g.TypeName.PadRight(17) + g.BaseRating);
            }
        }
    }

    public class ExitProgram : IUserInterface
    {
        public string GetInfo() => "Вихід";

        public void Action() => Environment.Exit(0);
    }
}

// ===========================================================================
//  ЗАПУСК
// ===========================================================================
namespace OOP_Lab4
{
    public class Program
    {
        public static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (OperatingSystem.IsWindows() && !Console.IsInputRedirected)
            {
                Console.InputEncoding = Encoding.Unicode;   // щоб читалась кирилиця
            }

            // Збираємо шари: DbContext -> Repository -> Service -> UI
            DbContext db = new DbContext();

            IAccountRepository accountRepository = new AccountRepository(db);
            IGameRepository gameRepository = new GameRepository(db);
            IGameResultRepository resultRepository = new GameResultRepository(db);

            IAccountService accountService = new AccountService(accountRepository);
            IGameService gameService =
                new GameService(gameRepository, resultRepository, accountRepository);

            List<IUserInterface> commands = new List<IUserInterface>
            {
                new ViewAllPlayers(accountService),
                new AddPlayer(accountService),
                new ViewPlayerStats(accountService, gameService),
                new PlayNewGame(accountService, gameService),
                new ViewPlayerGames(accountService, gameService),
                new ViewAllGames(gameService),
                new ExitProgram()
            };

            while (true)
            {
                Console.WriteLine("\n===== МЕНЮ =====");
                for (int i = 0; i < commands.Count; i++)
                {
                    Console.WriteLine($"{i + 1}. {commands[i].GetInfo()}");
                }
                Console.Write("Ваш вибір: ");

                string line = Console.ReadLine();
                if (line == null)
                {
                    break;      // введення закінчилось
                }

                if (!int.TryParse(line, out int choice) || choice < 1 || choice > commands.Count)
                {
                    Console.WriteLine("Немає такої команди.");
                    continue;
                }

                try
                {
                    commands[choice - 1].Action();
                }
                catch (Exception e)
                {
                    Console.WriteLine("Помилка: " + e.Message);
                }
            }
        }
    }
}