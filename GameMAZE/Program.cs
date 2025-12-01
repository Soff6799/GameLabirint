using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
class Program
{
    const char WALL = '█', PATH = '.', FLOOR = ' ', PLAYER = '@', START = 'S', FINISH = 'F';
    static int rows, cols;  // размеры логической сетки (с учётом стен)
    const int offsetY = 1;        

    static void Main()
    {
        Console.CursorVisible = false; // скрываем курсор

        int cw = ReadInt("Ширина (клетки) 5..60: ", 5, 60);
        int ch = ReadInt("Высота (клетки) 5..40: ", 5, 40);

        // Размеры массива: используем схему, где между проходными клетками есть стенка
        rows = ch * 2 + 1;
        cols = cw * 2 + 1;
        // Генерация лабиринта 
        var grid = Gen(rows, cols);
      
        var start = (r: 1, c: 1);
        var finish = (r: rows - 2, c: cols - 2);
        grid[start.r, start.c] = START;
        grid[finish.r, finish.c] = FINISH;
     
        int pr = start.r, pc = start.c;

        bool showPath = false; //как флаг переключатель
        HashSet<(int r, int c)> pathSet = null; // множество для быстрого contains

        Console.Clear();
        Console.WriteLine("WASD/стрелки — ход, P — показать/скрыть путь, Q — выход. Нажмите любую клавишу...");
        Console.ReadKey(true);

        FullRender(grid, pr, pc, pathSet);// Первичная полная отрисовка 

        while (true)
        {
            var key = Console.ReadKey(true).Key;
            if (key == ConsoleKey.Q) break;
            if (key == ConsoleKey.P)
            {
                if (!showPath)
                {
                    //алгоритм BFS
                    var path = BFS(grid, start, finish);
                    pathSet = (path == null) ? null : new HashSet<(int r, int c)>(path);//сомниительно
                    if (path == null)
                    {
                        Console.SetCursorPosition(0, 0);
                        Console.WriteLine("Путь не найден.            ");
                        System.Threading.Thread.Sleep(600);
                    }
                    else showPath = true;
                }
                else
                {
                    showPath = false;
                    pathSet = null;
                }
                FullRender(grid, pr, pc, pathSet);
                continue;
            }
            int nr = pr, nc = pc;
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) nr--;
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) nr++;
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) nc--;
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) nc++;

            if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && grid[nr, nc] != WALL)//если можно идти — обновляем только две клетки
            {
                UpdateCell(grid, pr, pc, pathSet);
                DrawCell(nr, nc, PLAYER);
                pr = nr; pc = nc;
            }
            // Проверка достижения ф
            if (pr == finish.r && pc == finish.c)
            {
                Console.SetCursorPosition(0, 0);
                Console.WriteLine("Вы достигли финиша! Нажмите любую клавишу для выхода!");
                Console.ReadKey(true);
                break;
            }
        }
        Console.CursorVisible = true; //видимость курсора 
    }
    // Читает целое число в заданном диапазоне
    static int ReadInt(string prompt, int min, int max)
    {
        int v;
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out v) && v >= min && v <= max) return v;
            Console.WriteLine($"Введите число от {min} до {max}.");
        }
    }
    // Генератор лабиринта DFS 
    static char[,] Gen(int rN, int cN)
    {
        var g = new char[rN, cN];
        //всё стенами
        for (int r = 0; r < rN; r++)
            for (int c = 0; c < cN; c++)
                g[r, c] = WALL;

        var rnd = new Random(); //генерации случайных чисел.направление движения
        var st = new Stack<(int r, int c)>();//хранит путь по которому идём
        g[1, 1] = FLOOR;// Начинаем с (1,1) — делаем её проходной
        st.Push((1, 1)); //кладём в стек
        var dirs = new (int dr, int dc)[] { (-2, 0), (2, 0), (0, -2), (0, 2) };//текущая-целевая ячейка Смещения по 2 клетки
        while (st.Count > 0) //пока есть активные
        {
            var cur = st.Peek(); //берём текущую кл
            var nb = new List<(int r, int c, int wr, int wc)>();//пустой список кондидатов-соседей/первые две целевые, вторые две стены
            foreach (var d in dirs) //перебирает все элементы массива направлений dirs (смещение +-2)
            {
                int nr = cur.r + d.dr, nc = cur.c + d.dc;//находим целевую коодринаты
                if (nr > 0 && nr < rN - 1 && nc > 0 && nc < cN - 1 && g[nr, nc] == WALL)//находится не за границами, строка столбец, и пока она стена
                {
                    nb.Add((nr, nc, cur.r + d.dr / 2, cur.c + d.dc / 2));//целевая и позиция стены
                }
            }
            if (nb.Count == 0) //нет непосещённых
            {
                st.Pop(); //откат
            }
            else
            {
                var p = nb[rnd.Next(nb.Count)];// выбираем случайного соседа, разбиваем стенку и двигаемся туда
                g[p.wr, p.wc] = FLOOR;
                g[p.r, p.c] = FLOOR;
                st.Push((p.r, p.c));//добавление в стэк 
            }
        }
        return g;//переменная которая хранит двумерный массив
    }
    // BFS для поиска кратчайшего пути 
    static List<(int r, int c)> BFS(char[,] g, (int r, int c) s, (int r, int c) f) //принимает сетку g, старт и финиш
    {
        int R = g.GetLength(0), C = g.GetLength(1);//получает разм. сетки для проверки границ
        var q = new Queue<(int r, int c)>();//созд очередь
        var prev = new (int r, int c)?[R, C]; //массив для хранения предыдущей ячейки - восстановление пути
        var seen = new bool[R, C];//массив логических значений, была ли ячейка уже посещена

        q.Enqueue(s);//add стартовую точку в очередь/начало обхода/поиск в ширину
        seen[s.r, s.c] = true; //отмеч.посещ.
        int[] dr = { -1, 1, 0, 0 }, dc = { 0, 0, -1, 1 };
        while (q.Count > 0)
        {
            var cur = q.Dequeue();//извлечение из очер.
            if (cur == f) break;
            for (int k = 0; k < 4; k++)//проверка 4 стороны
            {
                int nr = cur.r + dr[k], nc = cur.c + dc[k];
                if (nr >= 0 && nr < R && nc >= 0 && nc < C && !seen[nr, nc] && g[nr, nc] != WALL)
                {
                    seen[nr, nc] = true;
                    prev[nr, nc] = cur;
                    q.Enqueue((nr, nc));
                }
            }
        }
        if (!prev[f.r, f.c].HasValue && !(s == f)) return null;
        // Восстанавливаем путь обрат. обходом
        var path = new List<(int r, int c)>();//список координат пути
        var cur2 = f;
        path.Add(cur2);
        while (!(cur2 == s))
        {
            var p = prev[cur2.r, cur2.c].Value;
            cur2 = p;//переход назад
            path.Add(cur2);
        }
        path.Reverse();
        return path;//возвращает координаты пути вызывающему коду
    }
    static void FullRender(char[,] g, int pr, int pc, HashSet<(int r, int c)> path)
    {
        try { Console.SetCursorPosition(0, offsetY); } catch { }  
        for (int r = 0; r < rows; r++)
        {
            var sb = new StringBuilder();//строковый буф.
            for (int c = 0; c < cols; c++)
            {
                char ch;
                if (r == pr && c == pc) ch = PLAYER;
                else if (g[r, c] == START) ch = START;
                else if (g[r, c] == FINISH) ch = FINISH;
                else if (path != null && path.Contains((r, c)) && g[r, c] == FLOOR) ch = PATH;
                else ch = g[r, c];
                sb.Append(ch);
            }
            Console.WriteLine(sb.ToString());
        }
        SafeSetCursor(0, rows + offsetY);//курсор ниже поля
    }
    // Восстанав. старую клетку
    static void UpdateCell(char[,] g, int oldR, int oldC, HashSet<(int r, int c)> path)
    {
        char baseCh = g[oldR, oldC];
        char draw = baseCh == START ? START
                  : baseCh == FINISH ? FINISH
                  : (path != null && path.Contains((oldR, oldC)) && baseCh == FLOOR) ? PATH
                  : baseCh;
        DrawCell(oldR, oldC, draw);
    }
    //Рисует один символ в логич. кл.
    static void DrawCell(int r, int c, char sym)
    {
        int vR = offsetY + r; //визуальная строка
        int vC = c;           //визуальная колонка
        try
        {
            Console.SetCursorPosition(vC, vR);
            Console.Write(sym);
        }
        catch
        { }
        SafeSetCursor(0, rows + offsetY); //курсор вне игрового поля
    }
    static void SafeSetCursor(int l, int t) 
    {
        try
        {
            Console.SetCursorPosition(l, Math.Max(0, Math.Min(t, Console.BufferHeight - 1)));
        }
        catch { }
    }
}