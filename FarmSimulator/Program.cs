using System;
using System.Text;

namespace FarmSimulator
{
    internal class Program
    {
        // Размер поля задаётся один раз. Все обходы используют GetLength().
        private const int InitialMapWidth = 6;
        private const int InitialMapHeight = 6;
        private const int LogCapacity = 6;

        // Условия победы и поражения не изменяются относительно v0.2.
        private const int MinLoseMoney = 10;
        private const int TargetWinMoney = 300;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            // Двумерные массивы хранят игровое поле и количество ходов роста культуры.
            char[,] field = new char[InitialMapHeight, InitialMapWidth];
            int[,] growthTurns = new int[field.GetLength(0), field.GetLength(1)];

            // Инициализируем массивы, используя их фактические размеры.
            for (int y = 0; y < field.GetLength(0); y++)
            {
                for (int x = 0; x < field.GetLength(1); x++)
                {
                    field[y, x] = '.';
                    growthTurns[y, x] = 0;
                }
            }

            // Одномерный массив хранит последние события игровой партии.
            string[] gameLog = new string[LogCapacity];
            Array.Fill(gameLog, string.Empty);
            int logCount = 0;

            // Стартовое состояние игрока.
            int playerX = 0;
            int playerY = 0;
            int money = 100;
            int seeds = 2;
            int harvestedCrops = 0;
            int animalsCount = 0;
            int turnCount = 0;

            // Система торга и прогрессии цен.
            int haggleStreak = 0;
            int marketBonus = 0;
            bool animalsUnlocked = false;

            // Флаги завершения игры.
            bool isVictory = false;
            bool isDefeat = false;
            bool isExitRequested = false;
            string statusMessage = "Добро пожаловать в Симулятор Фермы! Используйте WASD для движения.";
            AddLog(gameLog, ref logCount, statusMessage);

            // Основной игровой цикл сохранён таким же, как в v0.2.
            while (!isVictory && !isDefeat && !isExitRequested)
            {
                ClearScreen();
                Console.WriteLine("=================================================================");
                Console.WriteLine($" СИМУЛЯТОР ФЕРМЫ v0.3 | Ход: {turnCount} | Монеты: {money} (Цель: {TargetWinMoney}, Порог проигрыша: <{MinLoseMoney})");
                Console.WriteLine($" Семена: {seeds} | Урожай: {harvestedCrops} | Животные: {animalsCount} {(animalsUnlocked ? "[ОТКРЫТО]" : "[Закрыто: нужно 150 монет]")}");
                Console.WriteLine($" Серия верного торга: {haggleStreak}/4 | Бонус к цене продажи: +{marketBonus} мон.");
                Console.WriteLine("=================================================================");

                // Отрисовка поля по размерам массива, а не по числовым литералам.
                for (int y = 0; y < field.GetLength(0); y++)
                {
                    Console.Write("  ");
                    for (int x = 0; x < field.GetLength(1); x++)
                    {
                        if (x == playerX && y == playerY)
                        {
                            Console.Write("[@] ");
                        }
                        else
                        {
                            Console.Write($"[{field[y, x]}] ");
                        }
                    }
                    Console.WriteLine();
                }

                Console.WriteLine("-----------------------------------------------------------------");
                Console.WriteLine(" Обозначения: [@] Фермер | [.] Земля | [p] Росток | [P] Урожай | [A] Животное");
                Console.WriteLine(" Команды: W/A/S/D - шаг | P - посадить | H - собрать | B - купить семена (торг)");
                Console.WriteLine("          V - продать урожай | K - развести животное | Q или EXIT - выход");
                Console.WriteLine("          ATTACK <цель> - проверка разбора команды с аргументом");
                Console.WriteLine("-----------------------------------------------------------------");
                Console.WriteLine($" Событие: {statusMessage}");

                Console.WriteLine(" Последние события:");
                for (int i = 0; i < gameLog.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(gameLog[i]))
                    {
                        Console.WriteLine($"  - {gameLog[i]}");
                    }
                }

                Console.Write(" Ваш выбор: ");
                string? rawInput = Console.ReadLine();

                // Если ввод завершился (EOF), игра штатно показывает итоговый экран.
                if (rawInput == null)
                {
                    isExitRequested = true;
                    statusMessage = "Ввод завершён. Игра закрыта штатно.";
                    AddLog(gameLog, ref logCount, statusMessage);
                    break;
                }

                // Trim убирает пробелы по краям, ToLower приводит регистр,
                // Split разбивает команду и аргументы по пробелам.
                string[] inputParts = ParseCommand(rawInput);

                // Доступ к первому элементу массива выполняется только после проверки Length.
                if (inputParts.Length == 0)
                {
                    statusMessage = "Пустой ввод. Введите команду из списка.";
                    AddLog(gameLog, ref logCount, statusMessage);
                    continue;
                }

                string command = inputParts[0];
                string argument = inputParts.Length > 1
                    ? string.Join(" ", inputParts, 1, inputParts.Length - 1)
                    : string.Empty;

                int nextX = playerX;
                int nextY = playerY;
                bool turnSpent = false;

                // Команды игрока обрабатываются через switch.
                switch (command)
                {
                    case "w":
                        nextY = playerY - 1;
                        turnSpent = true;
                        break;
                    case "s":
                        nextY = playerY + 1;
                        turnSpent = true;
                        break;
                    case "a":
                        nextX = playerX - 1;
                        turnSpent = true;
                        break;
                    case "d":
                        nextX = playerX + 1;
                        turnSpent = true;
                        break;

                    // Посадка культуры на текущей клетке.
                    case "p":
                        if (!IsInsideField(field, playerX, playerY))
                        {
                            statusMessage = "Ошибка координат: текущая клетка находится за пределами поля.";
                        }
                        else if (seeds <= 0)
                        {
                            statusMessage = "Нет семян для посадки! Купите их командой B.";
                        }
                        else if (field[playerY, playerX] != '.')
                        {
                            statusMessage = "Эта клетка уже занята! Перейдите на пустую землю [.].";
                        }
                        else
                        {
                            seeds--;
                            field[playerY, playerX] = 'p';
                            growthTurns[playerY, playerX] = 0;
                            turnSpent = true;
                            statusMessage = $"Вы посадили семена в точке ({playerX}, {playerY}). Урожай созреет через 2 хода.";
                        }
                        break;

                    // Сбор созревшего урожая.
                    case "h":
                        if (!IsInsideField(field, playerX, playerY))
                        {
                            statusMessage = "Ошибка координат: текущая клетка находится за пределами поля.";
                        }
                        else if (field[playerY, playerX] == 'P')
                        {
                            field[playerY, playerX] = '.';
                            growthTurns[playerY, playerX] = 0;
                            harvestedCrops++;
                            turnSpent = true;
                            statusMessage = "Урожай собран! Теперь его можно выгодно продать командой V.";
                        }
                        else if (field[playerY, playerX] == 'p')
                        {
                            statusMessage = "Культура ещё растёт! Подождите созревания [P].";
                        }
                        else
                        {
                            statusMessage = "На этой клетке нечего собирать.";
                        }
                        break;

                    // Покупка семян с прежней механикой торга.
                    case "b":
                        int baseSeedPrice = 25;
                        int currentSeedPrice = haggleStreak >= 4 ? 15 : baseSeedPrice;

                        Console.WriteLine($"\n[ТОРГ НА РЫНКЕ] Текущая цена семян: {currentSeedPrice} мон. (серия: {haggleStreak}/4).");
                        Console.Write("Ответьте на вопрос торговца: сколько будет 7 + 8? (введите 15 или 0 для пропуска торга): ");
                        string? haggleAnswer = Console.ReadLine();
                        string normalizedHaggleAnswer = (haggleAnswer ?? string.Empty).Trim();

                        if (normalizedHaggleAnswer == "15")
                        {
                            haggleStreak++;
                            if (haggleStreak >= 4)
                            {
                                currentSeedPrice = 15;
                                statusMessage = "Отлично! 4 верных ответа подряд — цена семян снижена до 15 монет!";
                            }
                            else
                            {
                                statusMessage = $"Верный ответ! Серия торга: {haggleStreak}/4.";
                            }
                        }
                        else if (normalizedHaggleAnswer != "0")
                        {
                            haggleStreak = 0;
                            currentSeedPrice = baseSeedPrice;
                            statusMessage = "Неверный ответ в торге — серия сброшена, цена осталась 25 монет.";
                        }

                        if (money >= currentSeedPrice)
                        {
                            money -= currentSeedPrice;
                            seeds++;
                            turnSpent = true;
                            statusMessage += $" Куплено 1 семя за {currentSeedPrice} мон.";
                        }
                        else
                        {
                            statusMessage = $"Недостаточно монет для покупки семян (нужно {currentSeedPrice} мон., у вас {money}).";
                        }
                        break;

                    // Продажа всего собранного урожая.
                    case "v":
                        if (harvestedCrops <= 0)
                        {
                            statusMessage = "В инвентаре нет собранного урожая для продажи.";
                        }
                        else
                        {
                            int sellPricePerUnit = 45 + marketBonus + (animalsCount * 10);
                            int income = harvestedCrops * sellPricePerUnit;
                            int soldAmount = harvestedCrops;
                            harvestedCrops = 0;
                            money += income;
                            marketBonus += 5;
                            turnSpent = true;
                            statusMessage = $"Продано {soldAmount} ед. урожая по {sellPricePerUnit} мон. Получено +{income} мон.!";
                        }
                        break;

                    // Разведение животных — открывается при достижении 150 монет.
                    case "k":
                        if (!animalsUnlocked)
                        {
                            statusMessage = "Разведение животных закрыто! Накопите 150 монет, чтобы открыть.";
                        }
                        else if (!IsInsideField(field, playerX, playerY))
                        {
                            statusMessage = "Ошибка координат: текущая клетка находится за пределами поля.";
                        }
                        else if (field[playerY, playerX] != '.')
                        {
                            statusMessage = "Для загона нужна пустая клетка [.].";
                        }
                        else if (money < 60)
                        {
                            statusMessage = "Недостаточно монет для покупки животного (нужно 60 мон.).";
                        }
                        else
                        {
                            money -= 60;
                            field[playerY, playerX] = 'A';
                            animalsCount++;
                            turnSpent = true;
                            statusMessage = "Вы завели животное [A]! Теперь цена продажи урожая выше на +10 мон.";
                        }
                        break;

                    // Команда для демонстрации корректного разбора строки с аргументом.
                    // " ATTACK Скелет " и "attack скелет" нормализуются одинаково.
                    case "attack":
                        if (argument.Length == 0)
                        {
                            statusMessage = "Укажите цель после команды ATTACK.";
                        }
                        else
                        {
                            statusMessage = $"Команда распознана. Цель: {argument}. В ферме нет боевых противников.";
                        }
                        break;

                    case "q":
                    case "exit":
                        isExitRequested = true;
                        statusMessage = "Выход из игры по команде игрока.";
                        break;

                    default:
                        statusMessage = $"Неизвестная команда '{command}'. Используйте W/A/S/D, P, H, B, V, K или Q/EXIT.";
                        break;
                }

                // Перед изменением координат проверяем фактические границы двумерного массива.
                if (command == "w" || command == "a" || command == "s" || command == "d")
                {
                    if (!IsInsideField(field, nextX, nextY))
                    {
                        if (nextX < 0)
                        {
                            statusMessage = "Достигнута левая граница фермы (X = 0)!";
                        }
                        else if (nextX >= field.GetLength(1))
                        {
                            statusMessage = $"Достигнута правая граница фермы (X = {field.GetLength(1) - 1})!";
                        }
                        else if (nextY < 0)
                        {
                            statusMessage = "Достигнута верхняя граница фермы (Y = 0)!";
                        }
                        else
                        {
                            statusMessage = $"Достигнута нижняя граница фермы (Y = {field.GetLength(0) - 1})!";
                        }
                    }
                    else if (nextX != playerX || nextY != playerY)
                    {
                        playerX = nextX;
                        playerY = nextY;
                        statusMessage = $"Фермер перешёл на клетку ({playerX}, {playerY}).";
                    }
                }

                // Защита: деньги и количество семян не становятся отрицательными.
                if (money < 0)
                {
                    money = 0;
                }
                if (seeds < 0)
                {
                    seeds = 0;
                }

                // Обновление роста культур. Обход выполняется по размеру массива.
                int activeCropsOnField = 0;
                for (int y = 0; y < field.GetLength(0); y++)
                {
                    for (int x = 0; x < field.GetLength(1); x++)
                    {
                        if (field[y, x] == 'p')
                        {
                            if (turnSpent)
                            {
                                growthTurns[y, x]++;
                                if (growthTurns[y, x] >= 2)
                                {
                                    field[y, x] = 'P';
                                }
                            }
                            activeCropsOnField++;
                        }
                        else if (field[y, x] == 'P')
                        {
                            activeCropsOnField++;
                        }
                    }
                }

                if (turnSpent)
                {
                    turnCount++;
                }

                // Открытие разведения животных при прежнем пороге.
                if (!animalsUnlocked && money >= 150)
                {
                    animalsUnlocked = true;
                    statusMessage += " [НОВОЕ] Открыто разведение животных (команда K)!";
                }

                // Условия победы и поражения оставлены такими же, как в v0.2.
                if (money >= TargetWinMoney && activeCropsOnField == 0 && harvestedCrops == 0)
                {
                    isVictory = true;
                    statusMessage = "ПОБЕДА! Все культуры проданы, а капитал фермы достиг цели!";
                }
                else if (money < MinLoseMoney && seeds == 0 && harvestedCrops == 0 && activeCropsOnField == 0)
                {
                    isDefeat = true;
                    statusMessage = "ПОРАЖЕНИЕ! На счету меньше 10 монет, а семян и урожая больше нет.";
                }
                else if (money < 30)
                {
                    statusMessage += " [ВНИМАНИЕ] Низкий баланс монет (< 30)! Следите за расходами.";
                }

                AddLog(gameLog, ref logCount, statusMessage);
            }

            // Итоговый экран.
            ClearScreen();
            Console.WriteLine("=================================================================");
            if (isVictory)
            {
                Console.WriteLine(" ИТОГ ПАРТИИ: ПОБЕДА!");
            }
            else if (isDefeat)
            {
                Console.WriteLine(" ИТОГ ПАРТИИ: ПОРАЖЕНИЕ!");
            }
            else
            {
                Console.WriteLine(" ИТОГ ПАРТИИ: ДОСРОЧНЫЙ ВЫХОД ИЗ ИГРЫ");
            }
            Console.WriteLine("=================================================================");
            Console.WriteLine($" Причина завершения: {statusMessage}");
            Console.WriteLine($" Сыграно ходов: {turnCount}");
            Console.WriteLine($" Итоговый баланс: {money} монет");
            Console.WriteLine($" Разведено животных: {animalsCount}");
            Console.WriteLine(" Последние события:");
            for (int i = 0; i < gameLog.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(gameLog[i]))
                {
                    Console.WriteLine($"  - {gameLog[i]}");
                }
            }
            Console.WriteLine(" Спасибо за игру в Симулятор Фермы v0.3!");
            Console.WriteLine("=================================================================");
        }

        // Разбор команды: Trim(), ToLower() и Split() используются вместе.
        private static string[] ParseCommand(string rawInput)
        {
            string normalizedInput = (rawInput ?? string.Empty).Trim().ToLower();
            return normalizedInput.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }

        // Проверка координат перед любым обращением к клетке по координатам.
        private static bool IsInsideField(char[,] field, int x, int y)
        {
            return x >= 0 && x < field.GetLength(1)
                && y >= 0 && y < field.GetLength(0);
        }

        // Добавляем событие в массив; при заполнении сохраняем последние записи.
        private static void AddLog(string[] logs, ref int logCount, string message)
        {
            if (logs.Length == 0)
            {
                return;
            }

            if (logCount < logs.Length)
            {
                logs[logCount] = message;
                logCount++;
                return;
            }

            for (int i = 1; i < logs.Length; i++)
            {
                logs[i - 1] = logs[i];
            }

            logs[logs.Length - 1] = message;
        }

        // Не вызываем Console.Clear(), когда вывод перенаправлен в файл или тестовую оболочку.
        private static void ClearScreen()
        {
            if (!Console.IsOutputRedirected)
            {
                Console.Clear();
            }
            else
            {
                Console.WriteLine();
            }
        }
    }
}
